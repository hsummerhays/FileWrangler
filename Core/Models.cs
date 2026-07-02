namespace FileWrangler.Core;

/// <summary>
/// Represents a single file entry with its checksum and metadata.
/// </summary>
public class FileChecksumEntry
{
    public required string FilePath { get; set; }
    public required string Checksum { get; set; }
    public long FileSizeBytes { get; set; }
    public DateTime LastModified { get; set; }
}

/// <summary>
/// Result of a directory scan operation.
/// </summary>
public class ScanResult
{
    public required string RootDirectory { get; set; }
    public DateTime ScanDate { get; set; }
    public int TotalFiles { get; set; }
    public List<FileChecksumEntry> Files { get; set; } = [];
    public List<string> Errors { get; set; } = [];
}

/// <summary>
/// Progress information for scan operations.
/// </summary>
public class ScanProgress
{
    public int FilesProcessed { get; set; }
    public int TotalFilesEstimate { get; set; }
    public string CurrentFile { get; set; } = string.Empty;
    public double ProgressPercentage => TotalFilesEstimate > 0
        ? (double)FilesProcessed / TotalFilesEstimate * 100
        : 0;
}
