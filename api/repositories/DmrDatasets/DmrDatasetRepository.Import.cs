using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Serialization;
using api.Repositories.DmrDatasets.Dtos.Xml;
using Microsoft.Data.Sqlite;
using static api.Repositories.DmrDatasets.DmrDatasetSchema;

namespace api.Repositories.DmrDatasets;

/// <summary>Streaming the export's XML out of the zip into a dataset file. See Documents/DmrDatasets.md "Ydelse".</summary>
public partial class DmrDatasetRepository
{
    /// <summary>The one file in the export zip that is imported.</summary>
    private const string SourceXmlFileName = "ESStatistikListeModtag.xml";

    /// <summary>Vehicles per transaction. Large, because every commit writes each primary-key page touched since the
    /// last one, and with KoeretoejIdent in random order that is most of them.</summary>
    private const int BatchSize = 500_000;

    /// <summary>Bound on the parse→write handoff queue, so a slow writer applies backpressure to the parser instead of
    /// the file being buffered in memory.</summary>
    private const int ParseQueueCapacity = 2_000;

    private const int ProgressLogInterval = 500_000;

    /// <summary>Skipped records logged with details; the rest are only counted, so a field that breaks on every vehicle
    /// can't flood the log with millions of stack traces.</summary>
    private const int MaxLoggedSkips = 100;

    /// <summary>SQLite page cache while building, in KiB. Holds Koeretoej's primary key (~550 MB at 13 million vehicles)
    /// in memory while keys arrive in random order.</summary>
    private const int BuildCacheSizeKiB = 1024 * 1024;

    private static readonly XmlSerializer StatistikSerializer = new(typeof(StatistikXml));

    /// <summary>The dataset's file name, from the XML entry's last-write time (when Motorstyrelsen produced the data),
    /// not today, so the name says which data vintage it holds even if a conversion runs late.</summary>
    private static string GetDatabaseFileName(string zipPath)
    {
        using var archive = ZipFile.OpenRead(zipPath);
        var entry = GetSourceEntry(archive, zipPath);
        return $"dmr_{entry.LastWriteTime.ToString(DatabaseFileNameDateFormat, CultureInfo.InvariantCulture)}.db";
    }

    private static ZipArchiveEntry GetSourceEntry(ZipArchive archive, string zipPath) =>
        archive.GetEntry(SourceXmlFileName)
        ?? throw new InvalidOperationException($"'{Path.GetFileName(zipPath)}' does not contain {SourceXmlFileName}.");

    /// <summary>
    /// Builds a dataset file at <paramref name="databasePath"/> from the export zip. The XML is streamed straight out of
    /// the zip (never unpacked to disk), parsed on this thread and written on a second one. Throws if anything is wrong
    /// with the file or the write; only records with a value that doesn't fit are skipped.
    /// </summary>
    private (int Vehicles, int DuplicateRecords, int RecordsSkipped) ImportToSqlite(
        string zipPath, string databasePath, int? maxRecords, CancellationToken cancellationToken)
    {
        // Left behind by a run that crashed.
        DeleteDatabaseFiles(databasePath);

        // Pooling=False: one long-lived connection, and a pooled native handle would keep the file locked after
        // Dispose(), so it couldn't be moved into place.
        using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        connection.Open();

        using (var pragma = connection.CreateCommand())
        {
            // The file is built from scratch and deleted if anything fails (the dataset row is only added after
            // success), so it needs no crash safety: no journal, no fsyncs, one exclusive lock for the whole build.
            // threads lets SQLite sort in parallel when CreateIndexes builds the indexes.
            pragma.CommandText =
                "PRAGMA journal_mode=OFF; " +
                "PRAGMA synchronous=OFF; " +
                "PRAGMA locking_mode=EXCLUSIVE; " +
                $"PRAGMA cache_size=-{BuildCacheSizeKiB}; " +
                "PRAGMA threads=4;";
            pragma.ExecuteNonQuery();
        }

        CreateTables(connection);

        using var archive = ZipFile.OpenRead(zipPath);
        var entry = GetSourceEntry(archive, zipPath);
        using var source = new Crc32VerifyingStream(entry.Open(), entry.Crc32, entry.Length);
        // CheckCharacters=false: a control character escaped in a free-text field (&#x1A;) is kept as text instead of
        // being a fatal XML error.
        using var reader = XmlReader.Create(source, new XmlReaderSettings { IgnoreWhitespace = true, CheckCharacters = false });

        using var writer = new VehicleBatchWriter(connection, BatchSize);
        (bool ReadToEnd, int Seen, int Skipped) parsed;
        using (var queue = new BlockingCollection<StatistikXml>(ParseQueueCapacity))
        {
            // Parsing (XmlSerializer, CPU-bound) and writing (SQLite) overlap on two threads. Only the writer thread
            // touches `connection` and `writer`; it has no catch of its own, so any write error ends the import.
            var writerTask = Task.Run(() =>
            {
                foreach (var vehicle in queue.GetConsumingEnumerable(cancellationToken))
                {
                    writer.Add(vehicle);
                    var records = writer.Vehicles + writer.DuplicateRecords;
                    if (records % ProgressLogInterval == 0)
                    {
                        logger.LogInformation("DMR conversion progress: {Records} records written ({Vehicles} vehicles, {DuplicateRecords} duplicates).",
                            records, writer.Vehicles, writer.DuplicateRecords);
                    }
                }
            }, cancellationToken);

            try
            {
                parsed = ParseVehicles(reader, queue, writerTask, maxRecords, cancellationToken);
            }
            finally
            {
                queue.CompleteAdding();
                // The writer must have stopped before `writer` and `connection` are disposed. WaitAny never throws, so a
                // parse failure that is already on its way out isn't replaced by the writer's outcome.
                Task.WaitAny(writerTask);
            }

            // A write error, which is also why parsing stopped early if it did.
            writerTask.GetAwaiter().GetResult();
        }

        if (parsed.ReadToEnd)
            source.ReadToEndAndVerify();

        writer.Finish();

        logger.LogInformation("DMR conversion: building indexes.");
        var stopwatch = Stopwatch.StartNew();
        CreateIndexes(connection);
        logger.LogInformation("DMR conversion: indexes built in {Duration}.", stopwatch.Elapsed);

        stopwatch.Restart();
        CreateSummaries(connection);
        logger.LogInformation("DMR conversion: brand summary ({Table}) built in {Duration}.", MaerkeOversigtTable, stopwatch.Elapsed);

        if (parsed.Skipped > 0)
        {
            logger.LogWarning("DMR conversion finished with {SkippedCount} unparseable/incomplete records skipped out of {SeenCount} seen.",
                parsed.Skipped, parsed.Seen);
        }

        return (writer.Vehicles, writer.DuplicateRecords, parsed.Skipped);
    }

    /// <summary>
    /// Hands every vehicle in the XML to the writer. ReadToEnd is false when it stopped early: at
    /// <paramref name="maxRecords"/>, or because the writer stopped (its error is rethrown by the caller).
    /// </summary>
    private (bool ReadToEnd, int Seen, int Skipped) ParseVehicles(
        XmlReader reader, BlockingCollection<StatistikXml> queue, Task writerTask, int? maxRecords, CancellationToken cancellationToken)
    {
        int seen = 0, skipped = 0, queued = 0;
        while (reader.ReadToFollowing("Statistik", DmrXmlNamespace.Value))
        {
            cancellationToken.ThrowIfCancellationRequested();
            seen++;

            StatistikXml vehicle;
            try
            {
                using var subtree = reader.ReadSubtree();
                subtree.Read(); // position on the <Statistik> start element for the serializer
                vehicle = (StatistikXml)StatistikSerializer.Deserialize(subtree)!;
            }
            catch (Exception ex) when (ex is not OperationCanceledException && reader.ReadState == ReadState.Interactive)
            {
                // A value that doesn't fit its property (as with TraekkendeAksler, which turned out to hold a list, not a
                // count). Only this vehicle is skipped; disposing the subtree reader moved past it. Malformed XML is not
                // caught here: it puts the reader in the Error state, and the import must fail rather than stop silently.
                if (++skipped <= MaxLoggedSkips)
                    logger.LogWarning(ex, "Skipped an unparseable <Statistik> record (record #{RecordNumber}).", seen);
                continue;
            }

            if (string.IsNullOrEmpty(vehicle.KoeretoejIdent))
            {
                if (++skipped <= MaxLoggedSkips)
                    logger.LogWarning("Skipped a <Statistik> record with no KoeretoejIdent (record #{RecordNumber}).", seen);
                continue;
            }

            // Blocks while the queue is full (backpressure), but keeps an eye on the writer: once it has stopped,
            // nothing will drain the queue again.
            while (!queue.TryAdd(vehicle, 1_000, cancellationToken))
            {
                if (writerTask.IsCompleted)
                    return (false, seen, skipped);
            }

            // Caps vehicles handed to the writer, for a quick smoke test on a subset.
            if (maxRecords.HasValue && ++queued >= maxRecords.Value)
                return (false, seen, skipped);
        }

        // ReadToFollowing also returns false when the reader has hit malformed XML (an invalid character, a broken tag)
        // and sits in the Error state. Taking that for the end would register a truncated dataset as a success.
        if (reader.ReadState != ReadState.EndOfFile)
        {
            throw new InvalidOperationException(
                $"The DMR export could not be read to the end: the XML reader stopped in state {reader.ReadState} after record #{seen}.");
        }

        return (true, seen, skipped);
    }
}
