using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Application;

public interface ICompanySetup
{
    Task<Company> CreateAsync(string name, DateOnly yearStart, DateOnly yearEnd,
        CancellationToken cancellationToken = default);
}
