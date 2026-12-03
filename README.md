# ModbusTcpBridge

[![CI](https://github.com/MacTian/ModbusTcpBridge/actions/workflows/ci.yml/badge.svg)](https://github.com/MacTian/ModbusTcpBridge/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/MacTian/ModbusTcpBridge?label=release)](https://github.com/MacTian/ModbusTcpBridge/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10%20LTS-512BD4.svg)](https://dotnet.microsoft.com/)
[![Modbus TCP](https://img.shields.io/badge/Protocol-Modbus%20TCP-0B6E4F.svg)](https://modbus.org/)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](CONTRIBUTING.md)

**A focused, production-minded Modbus TCP holding-register bridge for Windows
and headless Linux workers.**

Read a contiguous block from one Modbus TCP server and write it to another
server with an address offset. Batch FC16 writes, skip unchanged data, survive
reconnects, and see what is actually happening from the management app or logs.

[中文说明](README.zh-CN.md)

## Download

Grab the latest self-contained Windows packages from
[GitHub Releases](https://github.com/MacTian/ModbusTcpBridge/releases/latest):

- **Desktop app** for commissioning and diagnostics.
- **Windows Service** for unattended operation.
- **Simulator** for testing without a PLC.

## Why This Project

Many Modbus bridge samples work only on a desk: they perform network I/O on the
UI thread, write one register per request, hide connection failures, and depend
on a paid component. This project takes the less glamorous but more useful path:

- **MIT licensed end to end** with FluentModbus.
- **Built for unattended operation** on .NET 10 LTS.
- **Protocol-correct batching** using FC03 reads and FC16 writes.
- **Change detection** to avoid rewriting the same block every poll.
- **Fast recovery** with bounded retries, reconnect backoff, periodic full-block
  resync, and explicit state.
- **No PLC required for development** thanks to the bundled simulator.

## Features

| Capability | What it does |
| --- | --- |
| One-way mapping | `target = source + offset` for holding registers |
| Batched writes | Splits up to 125 reads into FC16 batches of at most 123 registers |
| Change detection | Writes only after the source snapshot changes |
| Async runtime | No socket I/O on the WinForms UI thread |
| Health state | `Stopped`, `Starting`, `Running`, `Degraded`, `Stopping` |
| Reconnect policy | Configurable retries, timeout, and exponential bridge backoff |
| Diagnostics | Successful/failed polls, batches, skipped writes, latency, last error |
| Persistent config | Validated, atomically saved JSON |
| Rotating logs | Daily files with configurable retention |
| Two runtimes | Windows management app and headless worker / Windows Service |
| Local simulator | Two Modbus units, changing source values, writable target |

## Architecture

```mermaid
flowchart LR
    PLC[Source Modbus TCP Server] -->|FC03| Core[Bridge Core]
    Core -->|FC16 batches| Target[Target Modbus TCP Server]
    Simulator[Local Simulator] -. development .-> Core
    App[WinForms App] --> Core
    Service[Worker / Windows Service] --> Core
    Core --> Config[Validated JSON]
    Core --> Logs[Rotating Logs]
```

The reusable core has no dependency on WinForms or Windows Service hosting:

- `BridgePoller` owns one read / change-detect / batch-write cycle.
- `BridgeRunner` owns connection state, retries, backoff, and counters.
- `FluentModbusBridgeClient` is the only code that talks to sockets.
- `BridgeOptionsStore` validates and atomically persists configuration.

See [Architecture](docs/architecture.md) for component and failure details.

## Quick Start

### Requirements

- .NET 10 SDK.
- Windows 10/11 or Windows Server for the WinForms app.
- Linux or Windows for the worker and simulator.
- Network access to the source and target Modbus TCP ports.

### 1. Clone and test

```bash
git clone https://github.com/MacTian/ModbusTcpBridge.git
cd ModbusTcpBridge
dotnet restore
dotnet test
dotnet build
```

### 2. Start the simulator

```bash
dotnet run --project tools/ModbusTcpBridge.Simulator -- \
  --port 1502 --source-unit 1 --target-unit 2 \
  --count 100 --target-start 100
```

The simulator listens on `127.0.0.1:1502`. Unit `1` contains changing source
registers; unit `2` starts at holding register `100` and receives the bridge output.

### 3. Run one bridge cycle

```bash
dotnet run --project src/ModbusTcpBridge.Service -- \
  --config examples/bridge.settings.json --once
```

Expected output:

```text
Cycle complete: read=100, batches=1, wrote=True, skipped=False
```

### 4. Run the Windows app

```powershell
dotnet run --project src/ModbusTcpBridge.App
```

Use `127.0.0.1`, port `1502`, source Unit `1`, target Unit `2`, offset `100`.
The default configuration is written to:

```text
%LOCALAPPDATA%\ModbusTcpBridge\bridge.settings.json
```

## Configuration

See [examples/bridge.settings.json](examples/bridge.settings.json) for a complete
sample.

| Field | Range / meaning |
| --- | --- |
| `source.host` | IP address or hostname |
| `source.port` | 1-65535, commonly 502 |
| `source.unitId` | 0-255; 0 or 255 are common for direct TCP devices |
| `mapping.sourceStartAddress` | 0-based protocol address |
| `mapping.offsetAddress` | Added to the source address |
| `mapping.registerCount` | 1-125 |
| `mapping.writeBatchSize` | 1-123 |
| `mapping.writeOnChange` | Skip writes when source values are unchanged |
| `runtime.pollIntervalMs` | 50-3,600,000 |
| `runtime.connectTimeoutMs` | 100-120,000 |
| `runtime.requestTimeoutMs` | 100-120,000 |
| `runtime.retryCount` | 0-10 retries after the initial attempt |
| `runtime.retryBackoffMs` | 0-60,000 |
| `runtime.logRetentionDays` | 1-365 |
| `runtime.fullResyncIntervalMs` | 1000-3,600,000; periodic full-block resync |

## Run As A Worker

Run in the console:

```bash
dotnet run --project src/ModbusTcpBridge.Service -- \
  --config /path/to/bridge.settings.json
```

Validate without connecting:

```bash
dotnet run --project src/ModbusTcpBridge.Service -- \
  --config /path/to/bridge.settings.json --validate
```

Build a self-contained Windows service:

```powershell
dotnet publish src/ModbusTcpBridge.Service `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -o publish/service
```

Install it:

```powershell
sc.exe create ModbusTcpBridge binPath= "C:\ModbusTcpBridge\ModbusTcpBridge.Service.exe --config C:\ProgramData\ModbusTcpBridge\bridge.settings.json" start= auto
sc.exe failure ModbusTcpBridge reset= 86400 actions= restart/5000/restart/15000/restart/60000
sc.exe start ModbusTcpBridge
```

The same worker process also runs normally on Linux with `systemd`.

## Safety And Data Semantics

- A source read failure never writes stale values.
- A failed FC16 batch stops the remaining batches for that cycle.
- The write cache advances only after every batch succeeds.
- On reconnect, the complete block is written again.
- Change detection prevents unnecessary target writes but does not provide
  multi-master ownership arbitration.
- This bridge owns the configured target range. Do not let another controller
  write the same registers unless that conflict is intentional.

## Security

Standard Modbus TCP on port 502 has no authentication or encryption. Deploy it
inside an industrial network segment, restrict the bridge host with firewall
rules, and use a VPN or managed gateway for remote access. Do not expose port
502 directly to the Internet.

Modbus/TCP Security is a separate TLS profile on port 802 and is not assumed to
be supported by legacy devices. See [SECURITY.md](SECURITY.md).

## Compatibility And Limits

- Source and target areas are holding registers.
- Register values are transferred as raw 16-bit words.
- Device-specific byte order does not affect raw register transfer.
- Some devices impose a lower FC16 batch size than the protocol maximum.
- Address input is 0-based. A manual label such as `40001` usually maps to
  protocol address `0`; verify the device documentation.
- Multi-block maps, coils, input-register writes, TLS, OPC UA, and MQTT are not
  part of the current release.

See [Compatibility](docs/compatibility.md) before commissioning.

## Tests

```bash
dotnet test
```

The suite covers validation, address overflow, change detection, 123+2 batch
splitting, partial write failure, state transitions, configuration persistence,
rotating logs, and real loopback FC03/FC16 exchange.

## Roadmap

- [x] MIT transport and production runtime
- [x] FC16 batching, change detection, retries, and diagnostics
- [x] WinForms app, worker, simulator, CI, and release packaging
- [ ] Multi-block mapping table
- [ ] Input registers and coils
- [ ] Optional TLS gateway mode
- [ ] OPC UA / MQTT northbound telemetry
- [ ] Compatibility matrix contributed by device users

## Contributing

Issues, device compatibility reports, simulator improvements, and documentation
fixes are welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md).

If this project saves you a PLC commissioning session, give it a **star** and
**fork** it to keep the project visible to other automation engineers.

## License

MIT. See [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
