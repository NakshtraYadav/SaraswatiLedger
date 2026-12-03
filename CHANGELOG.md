# Changelog

All notable changes are documented here. This project follows the spirit of Keep a Changelog and uses semantic versioning.

## [0.0.1] - 2026-12-03

### Added

- Windows-first Avalonia desktop shell, dashboard, planned-module navigation, and persistent performance preferences.
- Domain, application, infrastructure, modules, and desktop project boundaries.
- Offline SQLite initialization with WAL, foreign keys, EF Core schema setup, and Dapper dashboard read.
- Bounded local Serilog file logging.
- Unit/integration tests, BenchmarkDotNet harness, PowerShell release scripts, Inno Setup definition, and GitHub Actions workflow.
- Performance tracker and explicit pre-production encryption gate.

### Security

- Explicit in-product warning that the v0.0.1 database is not encrypted and must not receive real business data.
