namespace ModbusTcpBridge.Core;

public interface IBridgeClient
{
    bool IsConnected { get; }

    Task ConnectAsync(CancellationToken cancellationToken);

    Task<ushort[]> ReadHoldingRegistersAsync(
        byte unitId,
        ushort startAddress,
        ushort count,
        CancellationToken cancellationToken);

    Task WriteHoldingRegistersAsync(
        byte unitId,
        ushort startAddress,
        IReadOnlyList<ushort> values,
        CancellationToken cancellationToken);

    void Disconnect();
}

public sealed record BridgeCycleResult(
    int RegistersRead,
    int BatchesWritten,
    bool WroteTarget,
    bool WriteSkipped,
    int TargetStartAddress);
