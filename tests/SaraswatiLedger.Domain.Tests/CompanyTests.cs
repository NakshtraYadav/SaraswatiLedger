using SaraswatiLedger.Domain;
using Xunit;

namespace SaraswatiLedger.Domain.Tests;

public sealed class CompanyTests
{
    [Fact]
    public void ConstructorTrimsAValidName()
    {
        var company = new Company(Guid.NewGuid(), "  Saraswati Stores  ", DateTimeOffset.UtcNow);

        Assert.Equal("Saraswati Stores", company.Name);
    }

    [Fact]
    public void ConstructorRejectsAnEmptyName()
    {
        Assert.Throws<ArgumentException>(() => new Company(Guid.NewGuid(), " ", DateTimeOffset.UtcNow));
    }
}
