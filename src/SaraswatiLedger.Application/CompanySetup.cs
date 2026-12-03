using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Application;

public interface ICompanySetup
{
    Task<Company> CreateAsync(string name, DateOnly yearStart, DateOnly yearEnd,
        CancellationToken cancellationToken = default);
}

public sealed record CompanyListItem(Guid Id, string Name);

public interface ICompanyDirectory
{
    Task<IReadOnlyList<CompanyListItem>> ReadAsync(CompanyListItem? after = null,
        CancellationToken cancellationToken = default);
}
