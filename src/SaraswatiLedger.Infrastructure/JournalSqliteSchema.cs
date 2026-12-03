namespace SaraswatiLedger.Infrastructure;

public static class JournalSqliteSchema
{
    public const string CreateTables = """
        CREATE TABLE IF NOT EXISTS FinancialYears (
            CompanyId TEXT NOT NULL REFERENCES Companies(Id),
            StartsOn TEXT NOT NULL,
            EndsOn TEXT NOT NULL CHECK (EndsOn >= StartsOn),
            IsClosed INTEGER NOT NULL CHECK (IsClosed IN (0, 1)),
            PRIMARY KEY (CompanyId, StartsOn)
        );
        CREATE TRIGGER IF NOT EXISTS FinancialYears_NoOverlapInsert
        BEFORE INSERT ON FinancialYears
        WHEN EXISTS (
            SELECT 1 FROM FinancialYears
            WHERE CompanyId = NEW.CompanyId AND StartsOn <= NEW.EndsOn AND EndsOn >= NEW.StartsOn
        )
        BEGIN
            SELECT RAISE(ABORT, 'Financial years must not overlap');
        END;
        CREATE TRIGGER IF NOT EXISTS FinancialYears_NoOverlapUpdate
        BEFORE UPDATE OF CompanyId, StartsOn, EndsOn ON FinancialYears
        WHEN EXISTS (
            SELECT 1 FROM FinancialYears
            WHERE CompanyId = NEW.CompanyId AND StartsOn <= NEW.EndsOn AND EndsOn >= NEW.StartsOn
              AND (CompanyId <> OLD.CompanyId OR StartsOn <> OLD.StartsOn)
        )
        BEGIN
            SELECT RAISE(ABORT, 'Financial years must not overlap');
        END;
        CREATE TABLE IF NOT EXISTS PostingAccounts (
            CompanyId TEXT NOT NULL REFERENCES Companies(Id),
            Id TEXT NOT NULL,
            IsPostingEnabled INTEGER NOT NULL CHECK (IsPostingEnabled IN (0, 1)),
            PRIMARY KEY (CompanyId, Id)
        );
        CREATE TABLE IF NOT EXISTS AccountLabels (
            CompanyId TEXT NOT NULL,
            AccountId TEXT NOT NULL,
            Code TEXT NOT NULL COLLATE NOCASE,
            Name TEXT NOT NULL,
            PRIMARY KEY (CompanyId, AccountId),
            UNIQUE (CompanyId, Code),
            FOREIGN KEY (CompanyId, AccountId) REFERENCES PostingAccounts(CompanyId, Id)
        );
        CREATE TABLE IF NOT EXISTS Journals (
            CompanyId TEXT NOT NULL REFERENCES Companies(Id),
            Id TEXT NOT NULL,
            PostingDate TEXT NOT NULL,
            PRIMARY KEY (CompanyId, Id)
        );
        CREATE INDEX IF NOT EXISTS IX_Journals_Company_PostingDate ON Journals(CompanyId, PostingDate, Id);
        CREATE TABLE IF NOT EXISTS JournalLines (
            CompanyId TEXT NOT NULL,
            JournalId TEXT NOT NULL,
            LineNumber INTEGER NOT NULL CHECK (LineNumber > 0),
            AccountId TEXT NOT NULL,
            Side INTEGER NOT NULL CHECK (Side IN (0, 1)),
            AmountInPaise INTEGER NOT NULL CHECK (AmountInPaise > 0),
            PRIMARY KEY (CompanyId, JournalId, LineNumber),
            FOREIGN KEY (CompanyId, JournalId) REFERENCES Journals(CompanyId, Id),
            FOREIGN KEY (CompanyId, AccountId) REFERENCES PostingAccounts(CompanyId, Id)
        );
        """;
}
