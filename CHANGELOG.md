# Changelog

All notable changes are documented here.

## 2.0.0 - 2026-12-04

### Added

- .NET 10 LTS WinForms management app.
- Headless worker and Windows Service support.
- FC16 batch writes and optional write-on-change.
- Status machine, retries, backoff, counters, and latency.
- Validated JSON configuration and atomic saves.
- Daily rotating file logs.
- Two-unit Modbus TCP simulator.
- Real socket integration tests and GitHub CI.
- English and Chinese documentation.
- MIT license.

### Changed

- Replaced HSLCommunication and Newtonsoft.Json with FluentModbus.
- Moved all Modbus network I/O off the UI thread.
- Replaced per-register FC06 writes with protocol-sized FC16 batches.

### Removed

- Legacy .NET Framework 4.6.1 WinForms project.
- Paid runtime dependency.
