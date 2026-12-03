# Contributing

Thanks for helping improve ModbusTcpBridge.

## Good Contributions

- Reproducible device compatibility reports.
- Simulator scenarios for timeouts, reconnect, and partial writes.
- Unit tests for address mapping, batching, retry, and configuration.
- Documentation corrections in English or Chinese.
- Small, focused fixes with a clear failure mode.

## Development

```bash
dotnet restore
dotnet test
dotnet build
```

Use .NET 10. Keep production behavior test-first. Do not add a paid or
copyleft-incompatible transport dependency without discussion.

## Pull Requests

1. Explain the real device or deployment problem.
2. Add or update tests.
3. Keep unrelated formatting changes out of the PR.
4. Update README or compatibility docs when behavior changes.
5. Confirm `dotnet test` and `dotnet build` pass.

## Device Reports

Include:

- Device vendor and model.
- Unit ID and port.
- FC03/FC16 support.
- Maximum accepted register count per request.
- Address convention and any exception code.
- Whether changing the batching value affects behavior.

Never include credentials, public IP addresses, customer names, or proprietary
network captures.

## Commit Style

Prefer concise conventional messages:

```text
feat: add configurable FC16 batch size
fix: reset write cache after reconnect
docs: add Delta PLC compatibility notes
test: cover target range overflow
```
