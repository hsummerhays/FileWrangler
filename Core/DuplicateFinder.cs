namespace FileWrangler.Core;

/// <summary>
/// Represents a group of duplicate files (files with the same checksum).
/// </summary>
public class DuplicateGroup
{
    public required string Checksum { get; set; }
    public long FileSizeBytes { get; set; }
    public List<FileChecksumEntry> Files { get; set; } = [];

    /// <summary>
    /// Total wasted space (all duplicates except one original).
    /// </summary>
    public long WastedBytes => FileSizeBytes * (Files.Count - 1);
}

/// <summary>
/// Result of duplicate detection analysis.
/// </summary>
public class DuplicateResult
{
    public List<DuplicateGroup> DuplicateGroups { get; set; } = [];
    public int TotalDuplicateFiles => DuplicateGroups.Sum(g => g.Files.Count - 1);
    public long TotalWastedBytes => DuplicateGroups.Sum(g => g.WastedBytes);
}

/// <summary>
/// Finds duplicate files based on checksum matching.
/// </summary>
public class DuplicateFinder
{
    /// <summary>
    /// Analyzes scan results to find duplicate files.
    /// </summary>
    /// <param name="scanResult">The scan result to analyze.</param>
    /// <returns>Duplicate detection result with grouped duplicates.</returns>
    public static DuplicateResult FindDuplicates(ScanResult scanResult)
    {
        var result = new DuplicateResult();

        // Group files by checksum
        var groups = scanResult.Files
            .GroupBy(f => f.Checksum)
            .Where(g => g.Count() > 1) // Only keep groups with duplicates
            .Select(g => new DuplicateGroup
            {
                Checksum = g.Key,
                FileSizeBytes = g.First().FileSizeBytes,
                Files = g.ToList()
            })
            .OrderByDescending(g => g.WastedBytes) // Show biggest space wasters first
            .ToList();

        result.DuplicateGroups = groups;
        return result;
    }
}
