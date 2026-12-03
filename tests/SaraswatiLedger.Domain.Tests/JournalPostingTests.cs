using Xunit;

namespace SaraswatiLedger.Domain.Tests;

public sealed class JournalPostingTests
{
    [Theory]
    [InlineData(-1, false, true, false)]
    [InlineData(0, false, true, true)]
    [InlineData(364, false, true, true)]
    [InlineData(365, false, true, false)]
    [InlineData(0, true, true, false)]
    [InlineData(0, false, false, false)]
    public void ValidatesPostingYearAndAccountOwnership(int dayOffset, bool closed, bool sameCompany, bool allowed)
    {
        var companyId = Guid.NewGuid();
        var start = new DateOnly(2026, 4, 1);
        var year = new FinancialYear(companyId, start, start.AddDays(364), closed);
        var debit = new PostingAccount(Guid.NewGuid(), companyId, true);
        var credit = new PostingAccount(Guid.NewGuid(), sameCompany ? companyId : Guid.NewGuid(), true);
        var entry = new JournalEntry(companyId, start.AddDays(dayOffset),
            [new(debit.Id, JournalSide.Debit, 100), new(credit.Id, JournalSide.Credit, 100)]);

        if (allowed)
        {
            JournalPosting.Validate(entry, year, [debit, credit]);
        }
        else
        {
            Assert.Throws<InvalidOperationException>(() => JournalPosting.Validate(entry, year, [debit, credit]));
        }
    }
}
