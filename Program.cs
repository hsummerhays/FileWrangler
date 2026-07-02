using System.Text.Json;
using FileWrangler.Core;

class Program
{
    private static ScanResult? _currentResult;
    private static string _outputFile = "checksums.json";

    static async Task<int> Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("FileWrangler - Duplicate File Scanner");
            Console.WriteLine();
            Console.WriteLine("Usage: FileWrangler <directory> [output.json]");
            Console.WriteLine();
            Console.WriteLine("Arguments:");
            Console.WriteLine("  <directory>    The directory to scan recursively");
            Console.WriteLine("  [output.json]  Optional output file path (default: checksums.json)");
            return 1;
        }

        var directoryToScan = args[0];
        _outputFile = args.Length > 1 ? args[1] : "checksums.json";

        Console.WriteLine($"Scanning directory: {directoryToScan}");
        Console.WriteLine($"Output file: {_outputFile}");
        Console.WriteLine("Press Ctrl+C to cancel (partial results will be saved)");
        Console.WriteLine();

        // Handle Ctrl+C to save partial results
        Console.CancelKeyPress += OnCancelKeyPress;

        var cts = new CancellationTokenSource();

        try
        {
            var progress = new Progress<ScanProgress>(p =>
            {
                Console.Write($"\rProcessed: {p.FilesProcessed} / {p.TotalFilesEstimate} files ({p.ProgressPercentage:F1}%)   ");
            });

            _currentResult = await DirectoryScanner.ScanDirectoryAsync(directoryToScan, progress, cts.Token);
            Console.WriteLine();

            await SaveAndReportResults(_currentResult);
            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine();
            Console.WriteLine("Scan cancelled by user.");
            if (_currentResult != null && _currentResult.Files.Count > 0)
            {
                await SaveAndReportResults(_currentResult);
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.WriteLine($"Error: {ex.Message}");

            // Still try to save partial results if we have any
            if (_currentResult != null && _currentResult.Files.Count > 0)
            {
                Console.WriteLine("Saving partial results...");
                await SaveAndReportResults(_currentResult);
            }
            return 1;
        }
    }

    private static void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs e)
    {
        e.Cancel = true; // Prevent immediate termination
        Console.WriteLine("\nCancelling... saving partial results.");
    }

    private static async Task SaveAndReportResults(ScanResult result)
    {
        // Find duplicates
        var duplicates = DuplicateFinder.FindDuplicates(result);

        var jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var json = JsonSerializer.Serialize(result, jsonOptions);
        await File.WriteAllTextAsync(_outputFile, json);

        Console.WriteLine();
        Console.WriteLine("Results saved!");
        Console.WriteLine($"  Total files processed: {result.TotalFiles}");
        Console.WriteLine($"  Duplicate groups found: {duplicates.DuplicateGroups.Count}");
        Console.WriteLine($"  Potential space savings: {FormatBytes(duplicates.TotalWastedBytes)}");
        Console.WriteLine($"  Errors: {result.Errors.Count}");
        Console.WriteLine($"  Output saved to: {Path.GetFullPath(_outputFile)}");

        // Print duplicate summary
        if (duplicates.DuplicateGroups.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("Top Duplicate Groups:");
            foreach (var group in duplicates.DuplicateGroups.Take(10))
            {
                Console.WriteLine($"  [{group.Files.Count} files, {FormatBytes(group.FileSizeBytes)} each]");
                foreach (var file in group.Files)
                {
                    Console.WriteLine($"    - {file.FilePath}");
                }
            }
            if (duplicates.DuplicateGroups.Count > 10)
            {
                Console.WriteLine($"  ... and {duplicates.DuplicateGroups.Count - 10} more groups");
            }
        }
    }

    private static string FormatBytes(long bytes)
    {
        string[] suffixes = ["B", "KB", "MB", "GB", "TB"];
        int suffixIndex = 0;
        double size = bytes;

        while (size >= 1024 && suffixIndex < suffixes.Length - 1)
        {
            size /= 1024;
            suffixIndex++;
        }

        return $"{size:F1} {suffixes[suffixIndex]}";
    }
}
