using Microsoft.EntityFrameworkCore;

namespace SaraswatiLedger.Infrastructure;

/// <summary>
/// EF Core is deliberately limited to schema ownership and future migrations. Read-heavy views
/// use Dapper queries to avoid materializing unnecessary entity graphs.
/// </summary>
public sealed class SaraswatiLedgerDbContext(DbContextOptions<SaraswatiLedgerDbContext> options) : DbContext(options)
{
    public DbSet<CompanyRecord> Companies => Set<CompanyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CompanyRecord>(entity =>
        {
            entity.ToTable("Companies");
            entity.HasKey(company => company.Id);
            entity.Property(company => company.Name).HasMaxLength(200).IsRequired();
            entity.Property(company => company.CreatedAtUtc).IsRequired();
            entity.HasIndex(company => company.Name);
        });
    }
}

public sealed class CompanyRecord
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; }
}
