# FileWrangler

FileWrangler is a fast, recursive duplicate file scanner for Windows. It computes SHA-256 hashes of files to identify duplicates, groups them by checksum, and helps you identify and reclaim wasted disk space.

The project is structured as a multi-project .NET 8 solution with three main parts:
- [FileWrangler.Core](./Core/): A class library containing the scanning, checksum, and duplicate finding logic.
- [FileWrangler CLI](./Program.cs): A console interface for scanning directories and exporting results.
- [FileWrangler UI](./UI/): A modern, cross-platform Desktop GUI powered by Avalonia UI.

---

## Repository Structure

- [FileWrangler.sln](./FileWrangler.sln): The main Visual Studio solution.
- [FileWrangler.csproj](./FileWrangler.csproj): Project file for the command-line interface.
- [Program.cs](./Program.cs): Entry point for the CLI.
- [Core/](./Core/): Core logic project folder.
  - [Core/DirectoryScanner.cs](./Core/DirectoryScanner.cs): Performs recursive directory scanning, progress reporting, and SHA-256 hash calculation.
  - [Core/DuplicateFinder.cs](./Core/DuplicateFinder.cs): Groups files by hash and calculates wasted disk space.
  - [Core/Models.cs](./Core/Models.cs): Defines models like `FileChecksumEntry`, `ScanResult`, and `ScanProgress`.
- [UI/](./UI/): Desktop GUI application project folder.
  - [UI/App.axaml](./UI/App.axaml): Avalonia application configuration.
  - [UI/MainWindow.axaml](./UI/MainWindow.axaml): Main window interface design.
  - [UI/ViewModels/MainWindowViewModel.cs](./UI/ViewModels/MainWindowViewModel.cs): Main window MVVM state and operations, including folder picking, scanning, list presentation, and file deletion.

---

## Getting Started

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Running the CLI

To scan a directory and output the checksum results to a JSON file:

```bash
# Build and run the CLI project
dotnet run --project FileWrangler.csproj <directory-path> [output.json]
```

- `<directory-path>`: The directory to scan recursively.
- `[output.json]`: Optional path for the JSON results (defaults to `./checksums.json`).

*Press `Ctrl+C` at any time to cancel the scan and save partial results.*

### Running the UI

To launch the desktop interface:

```bash
# Build and run the UI project
dotnet run --project UI/FileWrangler.UI.csproj
```

The UI allows you to:
1. Browse for and select a folder.
2. Click **Scan** to run a recursive scan with real-time progress.
3. View all duplicate groups sorted by the amount of space wasted.
4. Open the containing directory of a file.
5. Safely delete duplicate files directly from the UI.
