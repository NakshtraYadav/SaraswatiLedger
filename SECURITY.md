# Security status

The isolated `tests/SqlCipherProbe` project tests keyed creation, reopening, and wrong-key rejection against a disposable database. Run it with `dotnet run --project tests/SqlCipherProbe -c Release`. Developers can also build the solution with `dotnet build -c Release -p:UseExperimentalSqlCipher=true` to exercise its unofficial provider. On Windows the opt-in desktop build opens or provisions a separate `encrypted-preview` workspace with a current-user DPAPI key. Use synthetic data in this preview. Production provider selection and Windows acceptance remain open.

## v0.0.1 is development-only for local data

The SQLite file in this release is intentionally unencrypted. It is suitable only for shell and persistence development. It is not approved for real financial, GST, customer, supplier, bank, or personal data.

## Mandatory encryption gate

Before real data is permitted, the project must implement and verify all of the following:

1. A maintained SQLCipher-compatible SQLite provider whose licensing and platform support are reviewed.
2. Unique encryption keys stored through the appropriate Windows credential protection mechanism, never embedded in source or configuration.
3. Encryption-at-rest tests that prove a database cannot be opened without its key.
4. Key rotation, backup, restore, corruption recovery, and wrong-key behavior tests.
5. Installer, upgrade, crash-recovery, and support procedures reviewed on clean Windows devices.
6. Threat-model and privacy review for future LAN, sync, update, and diagnostic features.

Until that gate is signed off, the UI and README must retain the development-database warning.
