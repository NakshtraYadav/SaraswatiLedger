# Performance tracker

## Release targets

| Metric | Target | Method | v0.0.1 result |
| --- | ---: | --- | --- |
| Idle RAM | 80–150 MB | Windows Task Manager after 60 seconds, no company data | Not yet measured |
| Idle CPU | 0–1% | Windows Task Manager average over 60 seconds | Not yet measured |
| SSD startup | 1–3 seconds | Cold process start to usable dashboard, 10-run median | Not yet measured |
| Cached navigation | ≤100 ms | Instrumented dashboard/settings transition, 50-run p95 | Not yet measured |
| Installer size | 100–180 MB | Final Inno Setup EXE file size | Not yet measured |
| Local dashboard query | Track median and allocations | `scripts/Benchmark.ps1 -Quick` | 10.92 μs mean; 1.7 KB/op — macOS baseline only |

The targets are performance budgets, not promises. Results must include machine specification, OS build, runtime version, database size, test procedure, and whether the result is median/p95.

## v0.0.1 benchmark scope

`benchmarks/SaraswatiLedger.Benchmarks` measures an empty local dashboard snapshot through the actual Dapper/SQLite path. This is intentionally a small baseline: it guards the storage path before accounting data and UI tables exist.

Run:

```powershell
./scripts/Benchmark.ps1 -Quick
```

Copy the generated BenchmarkDotNet summary into this file only after recording the machine and command. Do not compare macOS development measurements with Windows release acceptance metrics.

### First local baseline — 2026-12-03

| Environment | Command | Result |
| --- | --- | --- |
| macOS 27.2.1, Apple M1 (8 cores), .NET SDK 10.0.404 / runtime 10.0.15 | `dotnet run --project benchmarks/SaraswatiLedger.Benchmarks --configuration Release -- --filter '*' --job short` | Empty Dapper/SQLite dashboard snapshot: **10.92 μs mean**, 10.87 μs median, **1.7 KB allocation** per operation. |

This is a storage-query microbenchmark on a development Mac, not a desktop startup, RAM, CPU, Windows, installer, or real-data result. The benchmark process could not set high priority because macOS denied it; the result remains useful only as a preliminary regression baseline.

## Resource policy implemented now

- Balanced is the default preference; Eco and Performance modes are saved locally.
- The application starts no background service, poller, auto-start entry, or cloud synchronization task.
- Unvisited UI pages are not constructed at launch.
- SQLite uses pooled connections, foreign keys, and WAL; the read model uses a count query rather than a table load.
- File logs roll daily, retain seven files, and cap each file at 5 MB.
