namespace api.Data.Models;

/// <summary>
/// One DMR export converted into its own SQLite file in <c>app_dbs/</c> (<see cref="DatabaseFileName"/>).
/// A row is only inserted after the conversion succeeded, so the newest row by <see cref="EntityBase.CreatedAt"/>
/// is "the current dataset". <see cref="SourceFileName"/>/<see cref="SourceFileModifiedAt"/> are what
/// <c>DmrIngestManager</c> compares the newest FTP file against to skip an unchanged export.
/// </summary>
public class DmrDataset : EntityBase
{
    /// <summary>The FTP export file the dataset was built from, e.g. "ESStatistikListeModtag-20260906-175613.zip".</summary>
    public string SourceFileName { get; set; } = string.Empty;

    /// <summary>Last-modified time (UTC) the FTP server reported for <see cref="SourceFileName"/>.</summary>
    public DateTime SourceFileModifiedAt { get; set; }

    /// <summary>File name of the dataset's SQLite database, relative to <c>app_dbs/</c>, e.g. "dmr_2026-09-06.db".</summary>
    public string DatabaseFileName { get; set; } = string.Empty;
}
