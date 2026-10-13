using System.Collections.Concurrent;
using System.IO.Compression;
using System.Xml;
using System.Xml.Serialization;
using api.Repositories.DmrDatasets.Dtos.Xml;
using Microsoft.Data.Sqlite;
using static api.Repositories.DmrDatasets.DmrDatasetSchema;

namespace api.Repositories.DmrDatasets;

/// <summary>Unpacking the export zip and streaming its XML into a dataset file. See Documents/DmrDatasets.md "Ydelse".</summary>
public partial class DmrDatasetRepository
{
    /// <summary>The one file the export zip contains that is imported.</summary>
    private const string SourceXmlFileName = "ESStatistikListeModtag.xml";

    /// <summary>How many vehicles to write per SQLite transaction — batching is what makes bulk inserts fast.</summary>
    private const int BatchSize = 20_000;

    /// <summary>Bound on the parse→write handoff queue in <see cref="ImportToSqlite"/>. Bounded so a slow
    /// writer applies backpressure to the parser instead of buffering the whole file in memory.</summary>
    private const int ParseQueueCapacity = 2_000;

    private const int ProgressLogInterval = 100_000;

    private static readonly XmlSerializer StatistikSerializer = new(typeof(StatistikXml));

    /// <summary>
    /// Unpacks <paramref name="zipPath"/> into <paramref name="targetDirectory"/> (streamed from disk, so
    /// multi-GB zips are fine) and returns the path of <see cref="SourceXmlFileName"/>.
    /// </summary>
    private static string Unpack(string zipPath, string targetDirectory)
    {
        targetDirectory = Path.GetFullPath(targetDirectory);
        Directory.CreateDirectory(targetDirectory);

        using (var archive = ZipFile.OpenRead(zipPath))
        {
            foreach (var entry in archive.Entries)
            {
                // Directory entries have an empty Name — nothing to extract.
                if (string.IsNullOrEmpty(entry.Name))
                {
                    continue;
                }

                // Guard against "zip slip": an entry like "../../evil.dll" must not escape targetDirectory.
                var destinationPath = Path.GetFullPath(Path.Combine(targetDirectory, entry.FullName));
                if (!destinationPath.StartsWith(targetDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    throw new IOException($"Zip entry '{entry.FullName}' would extract outside of '{targetDirectory}'.");
                }

                Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
                // Keeps the entry's last-write time, which names the dataset file (see ImportAsync).
                entry.ExtractToFile(destinationPath, overwrite: true);
            }
        }

        var sourceXmlPath = Path.Combine(targetDirectory, SourceXmlFileName);
        if (!File.Exists(sourceXmlPath))
        {
            throw new InvalidOperationException($"'{Path.GetFileName(zipPath)}' did not contain {SourceXmlFileName}.");
        }

        return sourceXmlPath;
    }

    private (int RecordsImported, int RecordsSkipped) ImportToSqlite(string sourcePath, string databasePath, int? maxRecords, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

        // Every run rebuilds that day's database from scratch so a same-day re-import can never mix with
        // stale data from an earlier run — a run on a different day gets its own dmr_<date>.db and leaves
        // prior days' databases untouched.
        File.Delete(databasePath);
        File.Delete(databasePath + "-wal");
        File.Delete(databasePath + "-shm");

        // Pooling=False: this connection is opened once for the whole (long) import and then closed —
        // pooling exists to speed up many short-lived connections, not this. Without it, Microsoft.Data.Sqlite
        // would keep the native handle alive in the pool past Dispose(), and a re-run's File.Delete(databasePath)
        // above would fail with the file still locked.
        using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        connection.Open();

        using (var pragma = connection.CreateCommand())
        {
            // WAL + synchronous=NORMAL is the standard SQLite bulk-load tuning: it skips most of the
            // durability fsyncs the default (rollback-journal, synchronous=FULL) mode pays for on every
            // transaction, which matters a lot across the many batched transactions a multi-GB import does.
            // cache_size/mmap_size are raised well past SQLite's small defaults (2 MB page cache by default)
            // so far more of the working set — index pages especially — stays in memory across the whole
            // import instead of being evicted and re-read from disk; temp_store=MEMORY keeps the temp
            // b-trees CreateLookupIndexes builds afterward off disk too. See Documents/DmrDatasets.md
            // "Ydelse" for the reasoning and the numbers behind each of these.
            pragma.CommandText =
                "PRAGMA journal_mode=WAL; " +
                "PRAGMA synchronous=NORMAL; " +
                "PRAGMA cache_size=-200000; " +
                "PRAGMA temp_store=MEMORY; " +
                "PRAGMA mmap_size=268435456;";
            pragma.ExecuteNonQuery();
        }

        // Only the tables plus the child-table KoeretoejIdent indexes are created up front — those indexes
        // are load-bearing during the import itself (VehicleBatchWriter.Add's duplicate-KoeretoejIdent path
        // deletes by KoeretoejIdent on every child table; without an index that's a full table scan, and
        // late in a multi-million-row import that's exactly the kind of blow-up this whole change is meant
        // to avoid — see Documents/DmrDatasets.md "Kendte huller"). Koeretoej's own two lookup indexes
        // (RegistreringNummer, StelNummer) are never touched during the import — nothing here reads by
        // either column — so they're deferred to CreateLookupIndexes, built once after every row is in,
        // which is far cheaper than incrementally maintaining their B-trees on every single insert.
        CreateTables(connection);

        var recordCount = 0;
        var writeSkippedCount = 0;
        var parseSkippedCount = 0;
        var seenCount = 0;

        using (var writer = new VehicleBatchWriter(connection, BatchSize))
        {
            // Parsing (XmlSerializer — reflection-based, CPU-bound) and writing (SQLite — a different mix
            // of CPU and disk I/O) are handed to two separate threads via this bounded queue instead of
            // strictly alternating on one thread, so they overlap instead of each waiting on the other —
            // see Documents/DmrDatasets.md "Ydelse" for why this is the single biggest lever here.
            // Only the writer thread ever touches `connection`/`writer` — SqliteConnection isn't safe for
            // concurrent use from multiple threads, so the parser thread never touches either.
            using var queue = new BlockingCollection<(int SeenNumber, StatistikXml Vehicle)>(ParseQueueCapacity);

            var writerTask = Task.Run(() =>
            {
                // recordCount/writeSkippedCount are only ever mutated here, on this one thread — plain
                // increments are safe because the only read of them (below, after writerTask is joined via
                // GetAwaiter().GetResult()) happens-after every write here, per Task's completion guarantees.
                foreach (var (seenNumber, vehicle) in queue.GetConsumingEnumerable(cancellationToken))
                {
                    try
                    {
                        writer.Add(vehicle);
                        recordCount++;
                        if (recordCount % ProgressLogInterval == 0)
                            logger.LogInformation("DMR conversion progress: {RecordCount} vehicles imported so far ({SkippedCount} skipped)",
                                recordCount, writeSkippedCount + parseSkippedCount);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        // Distinct from the parse-side catch below: this is a write that failed after the
                        // record parsed fine (e.g. a constraint violation VehicleBatchWriter.Add's own
                        // duplicate-KoeretoejIdent handling didn't already recover from). Same "skip and
                        // keep going" policy either way — see the parse-side catch for the full reasoning.
                        writeSkippedCount++;
                        logger.LogWarning(ex, "Skipped a <Statistik> record that failed to write (record #{RecordNumber}).", seenNumber);
                    }
                }
            }, cancellationToken);

            using var stream = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 1 << 20, FileOptions.SequentialScan);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { IgnoreWhitespace = true });

            var queuedCount = 0;
            try
            {
                while (reader.ReadToFollowing("Statistik", DmrXmlNamespace.Value))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    seenCount++;

                    try
                    {
                        using var subtree = reader.ReadSubtree();
                        subtree.Read(); // position on the <Statistik> start element for the serializer
                        var vehicle = (StatistikXml)StatistikSerializer.Deserialize(subtree)!;

                        if (string.IsNullOrEmpty(vehicle.KoeretoejIdent))
                        {
                            parseSkippedCount++;
                            logger.LogWarning("Skipped a <Statistik> record with no KoeretoejIdent (record #{RecordNumber}).", seenCount);
                        }
                        else
                        {
                            // Blocks here (backpressure) once the queue is full instead of growing it
                            // unboundedly — see ParseQueueCapacity.
                            queue.Add((seenCount, vehicle), cancellationToken);
                            queuedCount++;
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        // The export is ~120 GB and only ever spot-checked in samples (see Documents/DmrDatasets.md) — an
                        // unanticipated field shape elsewhere in the file (as happened with KoeretoejOplysningTraekkendeAksler,
                        // which turned out to hold a comma-separated axle list rather than a plain count) must not
                        // abort a run that may already be an hour deep. Skip just this one vehicle and keep going;
                        // disposing the subtree reader above still advances the outer reader past it correctly even
                        // though deserialization failed partway through.
                        parseSkippedCount++;
                        logger.LogWarning(ex, "Skipped an unparseable <Statistik> record (record #{RecordNumber}).", seenCount);
                    }

                    // Caps how many vehicles are handed to the writer, not how many end up persisted (a
                    // queued vehicle could still fail to write) — close enough to the old "stop scanning
                    // the file" behavior for MaxRecords's actual purpose, a quick smoke test on a subset.
                    if (maxRecords.HasValue && queuedCount >= maxRecords.Value)
                        break;
                }
            }
            finally
            {
                // Always signal completion, including on a thrown/cancelled exit above, so the writer
                // thread's GetConsumingEnumerable loop ends instead of blocking forever waiting for more.
                queue.CompleteAdding();
            }

            // Propagates a fault from the writer thread (anything outside its own per-record catch above —
            // should not normally happen) and otherwise just waits for every queued vehicle to be written.
            writerTask.GetAwaiter().GetResult();
            writer.Flush();
        }

        CreateLookupIndexes(connection);

        var skippedCount = parseSkippedCount + writeSkippedCount;
        if (skippedCount > 0)
            logger.LogWarning("DMR conversion finished with {SkippedCount} unparseable/incomplete records skipped out of {SeenCount} seen.", skippedCount, seenCount);

        return (recordCount, skippedCount);
    }
}
