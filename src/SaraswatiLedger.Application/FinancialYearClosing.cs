namespace SaraswatiLedger.Application;

public interface IFinancialYearClosing
{
    Task<bool> CloseAsync(Guid companyId, DateOnly yearStart, CancellationToken cancellationToken = default);
}
