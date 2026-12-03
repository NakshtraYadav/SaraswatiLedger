namespace SaraswatiLedger.Application;

public sealed record ChartAccount(Guid Id, string Code, string Name, bool IsPostingEnabled);

public interface IChartOfAccounts
{
    Task<Guid> CreateAsync(Guid companyId, string code, string name, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChartAccount>> ReadAsync(Guid companyId, string? afterCode = null,
        CancellationToken cancellationToken = default);
}
