# ModbusTcpBridge v2.0.0

This is a full production-oriented relaunch of the original WinForms
proof-of-concept.

## Highlights

- MIT-licensed FluentModbus transport with no paid runtime dependency.
- .NET 10 LTS core, WinForms management app, headless worker, Windows Service
  support, and a local simulator.
- FC03 reads with FC16 batch writes capped at the protocol-safe 123 registers.
- Optional write-on-change, full-block reconnect recovery, periodic resync,
  request-level timeouts, retries, and status diagnostics.
- Validated JSON configuration, atomic saves, rotating logs, and live latency /
  failure counters.
- Real loopback protocol tests plus unit coverage for overflow, batching,
  partial failure, state transitions, and configuration.
- English and Chinese documentation, CI, release automation, issue templates,
  security policy, and contribution guide.

## Downloads

- `ModbusTcpBridge-v2.0.0-win-x64.zip` - Windows management app.
- `ModbusTcpBridge-Service-v2.0.0-win-x64.zip` - unattended Windows Service.
- `ModbusTcpBridge-Simulator-v2.0.0-win-x64.zip` - local two-unit simulator.

All packages are self-contained and do not require a separately installed .NET
runtime.

## Upgrade Notes

- Remove HSLCommunication authorization and license assumptions.
- Replace old start addresses with the 0-based protocol address.
- Review the target batch size against the real device limit.
- Use an absolute `--config` path when installing the Windows Service.

## Safety

Standard Modbus TCP is unauthenticated and unencrypted. Keep port 502 on a
trusted OT network and do not expose it directly to the Internet.
