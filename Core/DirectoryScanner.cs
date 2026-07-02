using System.Security.Cryptography;

namespace FileWrangler.Core;

/// <summary>
/// Scans directories recursively and computes file checksums.
/// </summary>
public class DirectoryScanner
{
    /// <summary>
    /// Scans a directory and computes checksums for all files.
    /// </summary>
    /// <param name="rootPath">The root directory to scan.</param>
    /// <param name="progress">Optional progress callback.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Scan result with all file entries.</returns>
    public static async Task<ScanResult> ScanDirectoryAsync(
        string rootPath,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = new ScanResult
        {
            RootDirectory = Path.GetFullPath(rootPath),
            ScanDate = DateTime.UtcNow
        };

        if (!Directory.Exists(rootPath))
        {
            result.Errors.Add($"Directory not found: {rootPath}");
            return result;
        }

        // Get all files first to estimate progress
        var files = Directory.EnumerateFiles(rootPath, "*", new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.System
        }).ToList();

        var scanProgress = new ScanProgress
        {
            TotalFilesEstimate = files.Count
        };

        foreach (var filePath in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var fileInfo = new FileInfo(filePath);
                var checksum = await ComputeChecksumAsync(filePath, cancellationToken);

                result.Files.Add(new FileChecksumEntry
                {
                    FilePath = filePath,
                    Checksum = checksum,
                    FileSizeBytes = fileInfo.Length,
                    LastModified = fileInfo.LastWriteTimeUtc
                });

                scanProgress.FilesProcessed++;
                scanProgress.CurrentFile = filePath;
                progress?.Report(new ScanProgress
                {
                    FilesProcessed = scanProgress.FilesProcessed,
                    TotalFilesEstimate = scanProgress.TotalFilesEstimate,
                    CurrentFile = filePath
                });
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Error processing {filePath}: {ex.Message}");
            }
        }

        result.TotalFiles = result.Files.Count;
        return result;
    }

    private static async Task<string> ComputeChecksumAsync(string filePath, CancellationToken cancellationToken)
    {
        using var sha256 = SHA256.Create();
        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        var hash = await sha256.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToHexString(hash);
    }
}
