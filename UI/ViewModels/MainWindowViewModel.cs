using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FileWrangler.Core;

namespace FileWrangler.UI.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private string _folderPath = string.Empty;

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private double _progressValue;

    [ObservableProperty]
    private string _statusText = "Select a folder to scan for duplicates";

    [ObservableProperty]
    private string _currentFile = string.Empty;

    [ObservableProperty]
    private int _duplicateGroupCount;

    [ObservableProperty]
    private string _potentialSavings = string.Empty;

    [ObservableProperty]
    private ObservableCollection<DuplicateGroupViewModel> _duplicateGroups = [];

    private CancellationTokenSource? _cancellationTokenSource;
    private TopLevel? _topLevel;

    public void SetTopLevel(TopLevel topLevel)
    {
        _topLevel = topLevel;
    }

    [RelayCommand]
    private async Task BrowseFolder()
    {
        if (_topLevel == null) return;

        var folders = await _topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Folder to Scan",
            AllowMultiple = false
        });

        if (folders.Count > 0)
        {
            FolderPath = folders[0].Path.LocalPath;
        }
    }

    [RelayCommand]
    private async Task ScanForDuplicates()
    {
        if (string.IsNullOrWhiteSpace(FolderPath))
        {
            StatusText = "Please select a folder first";
            return;
        }

        if (!Directory.Exists(FolderPath))
        {
            StatusText = "Selected folder does not exist";
            return;
        }

        IsScanning = true;
        ProgressValue = 0;
        DuplicateGroups.Clear();
        DuplicateGroupCount = 0;
        PotentialSavings = string.Empty;
        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            StatusText = "Scanning files...";

            var progress = new Progress<ScanProgress>(p =>
            {
                ProgressValue = p.ProgressPercentage;
                CurrentFile = Path.GetFileName(p.CurrentFile);
                StatusText = $"Scanning: {p.FilesProcessed} / {p.TotalFilesEstimate} files";
            });

            var scanResult = await DirectoryScanner.ScanDirectoryAsync(
                FolderPath,
                progress,
                _cancellationTokenSource.Token);

            StatusText = "Analyzing for duplicates...";
            var duplicateResult = DuplicateFinder.FindDuplicates(scanResult);

            foreach (var group in duplicateResult.DuplicateGroups)
            {
                DuplicateGroups.Add(new DuplicateGroupViewModel(group));
            }

            DuplicateGroupCount = duplicateResult.DuplicateGroups.Count;
            PotentialSavings = FormatBytes(duplicateResult.TotalWastedBytes);

            if (DuplicateGroupCount > 0)
            {
                StatusText = $"Found {DuplicateGroupCount} duplicate groups ({duplicateResult.TotalDuplicateFiles} duplicate files)";
            }
            else
            {
                StatusText = $"No duplicates found in {scanResult.TotalFiles} files";
            }

            if (scanResult.Errors.Count > 0)
            {
                StatusText += $" ({scanResult.Errors.Count} errors)";
            }
        }
        catch (OperationCanceledException)
        {
            StatusText = "Scan cancelled";
            DuplicateGroups.Clear();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
            ProgressValue = 0;
            CurrentFile = string.Empty;
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }
    }

    [RelayCommand]
    private void CancelScan()
    {
        _cancellationTokenSource?.Cancel();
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

public partial class DuplicateGroupViewModel : ObservableObject
{
    public DuplicateGroup Group { get; }
    public ObservableCollection<DuplicateFileViewModel> Files { get; }

    public string Title => $"{Files.Count} files, {FormatBytes(Group.FileSizeBytes)} each";
    public string WastedSpace => $"Saving potential: {FormatBytes(Group.WastedBytes)}";
    public string Checksum => Group.Checksum[..16] + "...";

    public DuplicateGroupViewModel(DuplicateGroup group)
    {
        Group = group;
        Files = new ObservableCollection<DuplicateFileViewModel>(
            group.Files.Select(f => new DuplicateFileViewModel(f)));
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

public partial class DuplicateFileViewModel : ObservableObject
{
    public FileChecksumEntry File { get; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isDeleted;

    public string FileName => Path.GetFileName(File.FilePath);
    public string Directory => Path.GetDirectoryName(File.FilePath) ?? string.Empty;
    public string FullPath => File.FilePath;
    public string FileSize => FormatBytes(File.FileSizeBytes);
    public string LastModified => File.LastModified.ToLocalTime().ToString("g");

    public DuplicateFileViewModel(FileChecksumEntry file)
    {
        File = file;
    }

    [RelayCommand]
    private void OpenFolder()
    {
        var directory = Path.GetDirectoryName(File.FilePath);
        if (directory != null && System.IO.Directory.Exists(directory))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = directory,
                UseShellExecute = true
            });
        }
    }

    [RelayCommand]
    private void DeleteFile()
    {
        try
        {
            if (System.IO.File.Exists(File.FilePath))
            {
                System.IO.File.Delete(File.FilePath);
                IsDeleted = true;
            }
        }
        catch
        {
            // Handle permission errors gracefully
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
