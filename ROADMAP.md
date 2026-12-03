# Roadmap

## v0.0.1 — Project foundation (current)

- [x] .NET 10 clean-architecture solution and Windows-first Avalonia desktop shell.
- [x] Lazy navigation, persistent performance preferences, local log rotation, and offline SQLite initialization.
- [x] Dapper dashboard read path and EF Core schema ownership.
- [x] Test, benchmark, Windows publish, installer-definition, and CI foundations.
- [ ] Verify self-contained Windows x64 executable and Inno Setup output on a Windows runner or PC.

## v0.0.2 — Security and performance proof

- Verify a SQLCipher-compatible encrypted SQLite provider, encryption-at-rest, key storage, backup, restore, and corruption recovery before real data entry.
- Measure startup, idle CPU/RAM, navigation, and storage operations on the reference PC matrix.
- Add resource monitor, cancellable work queue, bounded cache policy, and release performance gates.

## v0.1.0 — Business setup and accounting core

- Company, financial-year, user/role, chart-of-accounts, opening balance, and double-entry journal workflows.
- Audit trail, validation rules, accounting reports, local backup/restore, and first-run setup.

## v0.2.0 — Billing, parties, and stock

- GST-ready sales, purchases, payments, parties, invoices, inventory, stock movements, and print/PDF workflows.
- Indexed/paginated transaction lists and desktop keyboard shortcuts.

## Later milestones

- Reporting, banking, GST workflows, multiple branches, LAN collaboration, optional sync, and controlled integrations.
- macOS packaging and platform integration only after Windows functional and performance acceptance.
