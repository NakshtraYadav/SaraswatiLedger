namespace SaraswatiLedger.Application;

public enum PerformanceMode
{
    Eco,
    Balanced,
    Performance,
}

/// <summary>
/// Local-only preferences. Balanced mode is deliberately the default for ordinary office PCs.
/// </summary>
public sealed record ApplicationSettings(
    PerformanceMode PerformanceMode,
    bool PauseNonEssentialWorkWhenBusy,
    bool DiagnosticsOptIn)
{
    public static ApplicationSettings Default { get; } = new(
        PerformanceMode.Balanced,
        PauseNonEssentialWorkWhenBusy: true,
        DiagnosticsOptIn: false);
}
