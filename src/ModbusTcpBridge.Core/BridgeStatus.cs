namespace ModbusTcpBridge.Core;

public enum BridgeRunState
{
    Stopped,
    Starting,
    Running,
    Degraded,
    Stopping
}

public sealed record BridgeStatus(
    BridgeRunState State,
    int SuccessfulPolls,
    int FailedPolls,
    int ConsecutiveFailures,
    long TotalBatchesWritten,
    long TotalWritesSkipped,
    int LastRegistersRead,
    double LastLatencyMs,
    DateTimeOffset? LastSuccessUtc,
    DateTimeOffset? LastFailureUtc,
    string? LastError)
{
    public static BridgeStatus Stopped { get; } = new(
        BridgeRunState.Stopped,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        null,
        null,
        null);
}

public sealed class BridgeOperationException : Exception
{
    public BridgeOperationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
