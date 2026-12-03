namespace SaraswatiLedger.Desktop.ViewModels;

public sealed class PlannedModuleViewModel(string title, string description) : PageViewModel(title, description)
{
    public string Message { get; } = "This module is intentionally not loaded until it is implemented. The foundation stays lightweight while future accounting features are added.";
}
