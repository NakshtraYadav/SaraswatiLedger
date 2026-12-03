namespace SaraswatiLedger.Application;

public interface IFinancialYearClosing
{
    Task OpenAsync(Guid companyId, DateOnly yearStart, DateOnly yearEnd,
        CancellationToken cancellationToken = default);

    Task<bool> CloseAsync(Guid companyId, DateOnly yearStart, CancellationToken cancellationToken = default);
}
