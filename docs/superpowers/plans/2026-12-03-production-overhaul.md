# ModbusTcpBridge Production Overhaul Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the HSL-based WinForms prototype with a tested, MIT-licensed,
unattended-capable Modbus TCP bridge.

**Architecture:** A reusable `net10.0` core owns options, transport, polling,
batching, retries, logging, and status. Thin WinForms and worker hosts consume
the core. A simulator and tests exercise the same protocol path.

**Tech Stack:** .NET 10, C#, WinForms, FluentModbus 5.3.2, xUnit, System.Text.Json,
Microsoft.Extensions.Hosting.WindowsServices, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-03-production-overhaul-design.md`

## Global Constraints

- Target framework: `net10.0`; WinForms app: `net10.0-windows`.
- Modbus library: FluentModbus 5.3.2 only.
- FC03 read count maximum: 125.
- FC16 write count maximum: 123.
- No HSLCommunication or Newtonsoft.Json references.
- All production behavior is introduced by a failing test first.
- Default UI copy remains Chinese; repository README is English with a Chinese mirror.

---

### Task 1: Solution Scaffold And License

**Files:**
- Create: `ModbusTcpBridge.sln`
- Create: `src/ModbusTcpBridge.Core/ModbusTcpBridge.Core.csproj`
- Create: `tests/ModbusTcpBridge.Core.Tests/ModbusTcpBridge.Core.Tests.csproj`
- Create: `LICENSE`

**Interfaces:**
- Produces: buildable solution and test project.

- [ ] Create the SDK-style solution and projects.
- [ ] Add FluentModbus and xUnit references.
- [ ] Replace the root project with the new solution.
- [ ] Run `dotnet restore` and `dotnet build`.
- [ ] Commit the scaffold.

### Task 2: Options And Validation

**Files:**
- Create: `src/ModbusTcpBridge.Core/BridgeOptions.cs`
- Create: `src/ModbusTcpBridge.Core/BridgeOptionsValidator.cs`
- Create: `tests/ModbusTcpBridge.Core.Tests/BridgeOptionsValidatorTests.cs`

**Interfaces:**
- Produces: `BridgeOptions`, `EndpointOptions`, `BridgeOptionsValidator.Validate`.

- [ ] Write failing tests for valid defaults, source/target overflow, count over
  125, batch over 123, and timeout bounds.
- [ ] Run tests and confirm expected failures.
- [ ] Implement the options model and validator.
- [ ] Re-run tests and commit.

### Task 3: Poller And Batch Writes

**Files:**
- Create: `src/ModbusTcpBridge.Core/IBridgeClient.cs`
- Create: `src/ModbusTcpBridge.Core/BridgePoller.cs`
- Create: `tests/ModbusTcpBridge.Core.Tests/BridgePollerTests.cs`

**Interfaces:**
- Produces:
  - `Task<IReadOnlyList<ushort>> ReadHoldingRegistersAsync(...)`
  - `Task WriteHoldingRegistersAsync(...)`
  - `Task<BridgeCycleResult> ExecuteCycleAsync(CancellationToken)`

- [ ] Write failing tests for initial write, unchanged skip, changed write,
  offset addressing, and 125-register 123+2 batching.
- [ ] Run tests and confirm expected failures.
- [ ] Implement the minimal poller and fake-client behavior in tests.
- [ ] Re-run tests and commit.

### Task 4: Runner, Status, And Retry

**Files:**
- Create: `src/ModbusTcpBridge.Core/BridgeRunner.cs`
- Create: `src/ModbusTcpBridge.Core/BridgeStatus.cs`
- Create: `src/ModbusTcpBridge.Core/IBridgeLogger.cs`
- Create: `tests/ModbusTcpBridge.Core.Tests/BridgeRunnerTests.cs`

**Interfaces:**
- Produces: `BridgeRunner.StartAsync`, `StopAsync`, `Status`, `LogMessage`.

- [ ] Write failing tests for running state, successful cycle counters,
  failed cycle state, and cache reset after failure.
- [ ] Run tests and confirm expected failures.
- [ ] Implement the runner and retry loop.
- [ ] Re-run tests and commit.

### Task 5: FluentModbus Adapter And Integration Test

**Files:**
- Create: `src/ModbusTcpBridge.Core/FluentModbusBridgeClient.cs`
- Create: `tests/ModbusTcpBridge.Core.Tests/FluentModbusIntegrationTests.cs`

**Interfaces:**
- Consumes: `IBridgeClient`.
- Produces: real TCP FC03/FC16 adapter.

- [ ] Write a failing socket-level test using a local FluentModbus server.
- [ ] Implement the adapter with explicit connect/read/write timeouts.
- [ ] Verify FC03 and FC16 across a real loopback connection.
- [ ] Commit.

### Task 6: Configuration And Logging

**Files:**
- Create: `src/ModbusTcpBridge.Core/BridgeOptionsStore.cs`
- Create: `src/ModbusTcpBridge.Core/FileBridgeLogger.cs`
- Create: `tests/ModbusTcpBridge.Core.Tests/BridgeOptionsStoreTests.cs`

**Interfaces:**
- Produces: `LoadOrCreate`, `Save`, and `FileBridgeLogger`.

- [ ] Write failing JSON round-trip and malformed-file tests.
- [ ] Implement atomic save and clear validation errors.
- [ ] Write a deterministic temporary-directory logger test.
- [ ] Commit.

### Task 7: WinForms Management App

**Files:**
- Create: `src/ModbusTcpBridge.App/ModbusTcpBridge.App.csproj`
- Create: `src/ModbusTcpBridge.App/Program.cs`
- Create: `src/ModbusTcpBridge.App/FormMain.cs`
- Create: `src/ModbusTcpBridge.App/FormMain.Designer.cs`
- Delete: legacy root project files.

**Interfaces:**
- Consumes: all core APIs.
- Produces: startable, stoppable, persistent configuration UI.

- [ ] Replace HSL connection controls with source/target/test/start/stop actions.
- [ ] Move runner startup off the UI thread.
- [ ] Display state, counters, last error, and rotating log.
- [ ] Save/load configuration and resolve target address preview.
- [ ] Build with `EnableWindowsTargeting`.

### Task 8: Worker And Simulator

**Files:**
- Create: `src/ModbusTcpBridge.Service/ModbusTcpBridge.Service.csproj`
- Create: `src/ModbusTcpBridge.Service/Program.cs`
- Create: `src/ModbusTcpBridge.Service/BridgeWorker.cs`
- Create: `tools/ModbusTcpBridge.Simulator/ModbusTcpBridge.Simulator.csproj`
- Create: `tools/ModbusTcpBridge.Simulator/Program.cs`

**Interfaces:**
- Produces: `dotnet run --project ... -- --config path` and simulator CLI.

- [ ] Implement generic-host worker with file logging.
- [ ] Implement two-unit simulator.
- [ ] Run the worker against the simulator on Linux.
- [ ] Commit.

### Task 9: CI, Documentation, And Community Files

**Files:**
- Create: `.github/workflows/ci.yml`
- Create: `.github/workflows/release.yml`
- Create: `.github/ISSUE_TEMPLATE/*`
- Create: `README.md`
- Create: `README.zh-CN.md`
- Create: `CONTRIBUTING.md`
- Create: `SECURITY.md`
- Create: `CHANGELOG.md`

**Interfaces:**
- Produces: public project presentation and automation.

- [ ] Add bilingual README with quick start, architecture, safety, simulator,
  screenshots/diagram, compatibility, and contribution prompts.
- [ ] Add issue templates and release notes.
- [ ] Add Ubuntu tests and Windows publish workflow.
- [ ] Commit.

### Task 10: Final Verification And Push

**Files:**
- Modify: version metadata and README status as needed.

- [ ] Run restore, tests, solution build, simulator smoke test, and worker.
- [ ] Check no HSL/Newtonsoft references remain.
- [ ] Review git diff and repository status.
- [ ] Commit final changes.
- [ ] Push `main` to origin.
- [ ] Restore desktop idle/lock settings.
