using Avalonia.Controls;
using Avalonia.Interactivity;
using SaraswatiLedger.Desktop.ViewModels;

namespace SaraswatiLedger.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel? viewModel;

    // Avalonia XAML tooling requires a public parameterless constructor. Production creates the
    // window through dependency injection using the overload below.
    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(MainWindowViewModel viewModel)
    {
        this.viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        Opened += OnOpened;
    }

    private async void OnOpened(object? sender, EventArgs eventArgs)
    {
        if (viewModel is not null)
        {
            await viewModel.InitializeAsync();
        }
    }

    private async void OnWindowsUpdates(object? sender, RoutedEventArgs eventArgs)
    {
        const string updatesUrl = "https://github.com/NakshtraYadav/SaraswatiLedger/actions/workflows/ci.yml?query=branch%3Amain+event%3Apush+is%3Asuccess";
        if (Launcher is not null)
        {
            await Launcher.LaunchUriAsync(new Uri(updatesUrl));
        }
    }
}
