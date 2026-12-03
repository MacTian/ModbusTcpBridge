# ModbusTcpBridge Production Overhaul Design

## Goal

Turn the existing single-file WinForms proof of concept into a maintainable,
testable, MIT-licensed Modbus TCP register bridge that can run unattended on
Windows and be exercised from a browser-independent simulator.

## Scope

The bridge keeps its focused one-way data path:

```text
source holding registers -> target holding registers
target address = source address + configured offset
```

The first production release adds:

- .NET 10 LTS target framework.
- FluentModbus as the MIT-licensed Modbus TCP implementation.
- A transport abstraction so bridge behavior is unit-testable without sockets.
- Background polling with request timeouts, bounded retries, reconnect delay,
  and no overlapping cycles.
- FC16 batch writes with a configurable batch size capped at 123 registers.
- Optional write-on-change detection with an initial synchronization write.
- Persistent JSON configuration with validation and atomic saves.
- Structured runtime status and counters.
- File logging with daily rotation and retention.
- A WinForms management client that never performs network I/O on the UI thread.
- A headless worker that can run as a Windows Service or console process.
- An in-memory Modbus TCP simulator for local commissioning and integration tests.
- Unit and socket-level integration tests.
- GitHub Actions build/test and Windows release packaging.
- English and Chinese README files, contribution guidance, security policy,
  issue templates, and an MIT license.

## Non-Goals For This Release

- Multi-mapping tag tables and sparse register maps.
- Coils, discrete inputs, and input-register writes.
- Full Modbus/TCP Security (TLS on port 802).
- OPC UA or MQTT northbound publishing.
- Automatic discovery of devices or register layouts.

These are documented roadmap items rather than hidden assumptions.

## Architecture

### Core

`ModbusTcpBridge.Core` contains protocol-independent bridge behavior:

- `BridgeOptions`: validated configuration model.
- `IBridgeClient`: connect, read-holding-registers, write-holding-registers,
  disconnect.
- `FluentModbusBridgeClient`: adapter around FluentModbus.
- `BridgePoller`: executes one cycle, performs change detection, and splits
  writes into safe FC16 batches.
- `BridgeRunner`: owns the background loop, reconnect policy, status, counters,
  and lifecycle.
- `BridgeOptionsStore`: JSON load/save and validation.
- `FileBridgeLogger`: compact file logger used by both executables.

The core has no WinForms or Windows Service dependency and targets `net10.0`.

### Management App

`ModbusTcpBridge.App` is a `net10.0-windows` WinForms app. It edits
`BridgeOptions`, starts and stops `BridgeRunner`, displays live counters and
logs, and persists the active configuration. All network methods are awaited
off the UI thread.

### Worker

`ModbusTcpBridge.Service` is a `net10.0` generic host. It loads the JSON file
from `--config` or the default application-data location, logs to console and
file, and runs the same `BridgeRunner`. It uses Windows Service lifetime when
launched by the Windows Service Control Manager and also runs as a console
process on Linux for development.

### Simulator

`ModbusTcpBridge.Simulator` runs one FluentModbus TCP server with two unit IDs.
Source registers increment periodically; target registers are writable. This
lets developers validate mapping, batching, reconnects, and the UI without PLC
hardware.

## Data Flow

1. `BridgeRunner` connects the source and target clients.
2. `BridgePoller` reads `RegisterCount` holding registers from the source.
3. If write-on-change is enabled and the values equal the last fully written
   snapshot, the cycle completes without a write.
4. Otherwise the values are written to the target in batches of at most
   `min(WriteBatchSize, 123)` registers using FC16.
5. The last-written snapshot is updated only after every batch succeeds.
6. Counters, last-success time, latency, and state are published atomically.
7. On failure, the runner records the error, disconnects both clients, waits
   with capped exponential backoff, and retries until stopped.

## Validation Rules

- Poll interval: 50 to 3,600,000 ms.
- Register count: 1 to 125.
- Write batch size: 1 to 123.
- Connect timeout: 100 to 120,000 ms.
- Request timeout: 100 to 120,000 ms.
- Retry attempts: 1 to 10.
- Unit identifier: 0 to 255.
- TCP port: 1 to 65535.
- Host: non-empty.
- Source and target ranges must not overflow address 65,535.

## Failure Semantics

- A read failure never writes stale data.
- A failed batch stops the remaining batches for that cycle.
- A partially written target block is possible only across multiple FC16
  requests; the next successful cycle rewrites the complete block.
- The app exposes the failure count and last error instead of silently retaining
  a green "connected" indicator.

## Security Position

Standard Modbus/TCP has no authentication or encryption. This project documents
network segmentation and VPN/firewall controls as deployment requirements.
Modbus/TCP Security is a separate TLS profile and is not assumed to be available
on legacy devices.

## Testing Strategy

- Unit tests use fake `IBridgeClient` implementations with deterministic
  behavior.
- Configuration tests cover round-trip persistence and validation boundaries.
- Poller tests cover initial sync, no-change skip, changed writes, batch splitting,
  target addressing, partial failure, and cache behavior.
- Runner tests cover state transitions and counters.
- Integration tests start a local FluentModbus server and verify FC03/FC16
  behavior over TCP.
- CI builds the app on Windows and runs core tests on Ubuntu and Windows.

## Acceptance Criteria

- `dotnet test` passes on the core test project.
- `dotnet build` succeeds for the full solution on Windows.
- The simulator can run on Linux and a console worker can bridge its two units.
- The WinForms app can be debugged on Windows using the documented simulator.
- No HSLCommunication or Newtonsoft.Json dependency remains.
- README files describe the actual license, setup, operation, safety, and
  limitations in English and Chinese.
