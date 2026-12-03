using SaraswatiLedger.Domain;

namespace SaraswatiLedger.Application;

public interface IFinancialYearDirectory
{
    Task<IReadOnlyList<FinancialYear>> ReadAsync(Guid companyId, DateOnly? beforeStart = null,
        CancellationToken cancellationToken = default);
}

public interface IFinancialYearClosing
{
    Task OpenAsync(Guid companyId, DateOnly yearStart, DateOnly yearEnd,
        CancellationToken cancellationToken = default);

    Task<bool> CloseAsync(Guid companyId, DateOnly yearStart, CancellationToken cancellationToken = default);
}
