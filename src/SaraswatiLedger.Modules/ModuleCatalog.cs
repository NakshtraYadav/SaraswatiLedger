namespace SaraswatiLedger.Modules;

/// <summary>
/// Declarative module metadata is intentionally inexpensive to load. Feature views and data are
/// constructed only after their navigation entry is selected.
/// </summary>
public static class ModuleCatalog
{
    public static IReadOnlyList<ModuleDescriptor> Available { get; } =
    [
        new("dashboard", "Dashboard", "Foundation overview", IsAvailable: true),
        new("settings", "Settings", "Performance and local preferences", IsAvailable: true),
        new("sales", "Sales", "Planned module", IsAvailable: false),
        new("inventory", "Inventory", "Planned module", IsAvailable: false),
        new("reports", "Reports", "Planned module", IsAvailable: false),
    ];
}

public sealed record ModuleDescriptor(string Id, string DisplayName, string Description, bool IsAvailable);
