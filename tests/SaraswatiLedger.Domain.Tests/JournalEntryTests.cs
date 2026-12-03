using Xunit;

namespace SaraswatiLedger.Domain.Tests;

public sealed class JournalEntryTests
{
    [Fact]
    public void BalancedEntryKeepsAnIndependentSnapshot()
    {
        JournalLine[] lines =
        [
            new(Guid.NewGuid(), JournalSide.Debit, 1250),
            new(Guid.NewGuid(), JournalSide.Credit, 1000),
            new(Guid.NewGuid(), JournalSide.Credit, 250),
        ];
        var entry = new JournalEntry(Guid.NewGuid(), new DateOnly(2026, 12, 3), lines);
        lines[0] = lines[0] with { AmountInPaise = 1 };
        Assert.Equal(1250, entry.TotalInPaise);
        Assert.Equal(1250, entry.Lines[0].AmountInPaise);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 99)]
    [InlineData(-100, -100)]
    public void InvalidAmountsCannotBePosted(long debit, long credit)
    {
        Assert.Throws<ArgumentException>("lines", () => new JournalEntry(
            Guid.NewGuid(),
            new DateOnly(2026, 12, 3),
            [new(Guid.NewGuid(), JournalSide.Debit, debit), new(Guid.NewGuid(), JournalSide.Credit, credit)]));
    }
}
