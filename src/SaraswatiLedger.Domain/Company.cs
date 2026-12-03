namespace SaraswatiLedger.Domain;

/// <summary>
/// The aggregate root for a local business. Accounting modules will attach their
/// ledgers, tax registrations, and branches to this stable identifier.
/// </summary>
public sealed class Company
{
    public Company(Guid id, string name, DateTimeOffset createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A company name is required.", nameof(name));
        }

        Id = id;
        Name = name.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; }

    public string Name { get; }

    public DateTimeOffset CreatedAtUtc { get; }
}
