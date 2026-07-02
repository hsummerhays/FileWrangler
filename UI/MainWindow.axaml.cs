using Avalonia.Controls;
using FileWrangler.UI.ViewModels;

namespace FileWrangler.UI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var viewModel = new MainWindowViewModel();
        DataContext = viewModel;

        // Set the top level for folder picker
        Loaded += (_, _) => viewModel.SetTopLevel(this);
    }
}
