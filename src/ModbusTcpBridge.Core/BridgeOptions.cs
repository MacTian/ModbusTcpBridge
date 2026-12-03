using System.Text.Json.Serialization;

namespace ModbusTcpBridge.Core;

public sealed class BridgeOptions
{
    public EndpointOptions Source { get; set; } = new()
    {
        Host = "127.0.0.1",
        Port = 502,
        UnitId = 1
    };

    public EndpointOptions Target { get; set; } = new()
    {
        Host = "127.0.0.1",
        Port = 502,
        UnitId = 2
    };

    public MappingOptions Mapping { get; set; } = new();
    public RuntimeOptions Runtime { get; set; } = new();

    public static BridgeOptions CreateDefault() => new();

    public BridgeOptions Clone() => new()
    {
        Source = Source.Clone(),
        Target = Target.Clone(),
        Mapping = Mapping.Clone(),
        Runtime = Runtime.Clone()
    };
}

public sealed class EndpointOptions
{
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 502;
    public int UnitId { get; set; } = 1;

    public EndpointOptions Clone() => new()
    {
        Host = Host,
        Port = Port,
        UnitId = UnitId
    };
}

public sealed class MappingOptions
{
    public ushort SourceStartAddress { get; set; }
    public ushort OffsetAddress { get; set; }
    public int RegisterCount { get; set; } = 100;
    public int WriteBatchSize { get; set; } = 123;
    public bool WriteOnChange { get; set; } = true;

    [JsonIgnore]
    public int TargetStartAddress => SourceStartAddress + OffsetAddress;

    public MappingOptions Clone() => new()
    {
        SourceStartAddress = SourceStartAddress,
        OffsetAddress = OffsetAddress,
        RegisterCount = RegisterCount,
        WriteBatchSize = WriteBatchSize,
        WriteOnChange = WriteOnChange
    };
}

public sealed class RuntimeOptions
{
    public int PollIntervalMs { get; set; } = 500;
    public int ConnectTimeoutMs { get; set; } = 2_000;
    public int RequestTimeoutMs { get; set; } = 3_000;
    public int RetryCount { get; set; } = 2;
    public int RetryBackoffMs { get; set; } = 500;
    public int LogRetentionDays { get; set; } = 14;
    public int FullResyncIntervalMs { get; set; } = 30_000;

    public RuntimeOptions Clone() => new()
    {
        PollIntervalMs = PollIntervalMs,
        ConnectTimeoutMs = ConnectTimeoutMs,
        RequestTimeoutMs = RequestTimeoutMs,
        RetryCount = RetryCount,
        RetryBackoffMs = RetryBackoffMs,
        LogRetentionDays = LogRetentionDays,
        FullResyncIntervalMs = FullResyncIntervalMs
    };
}
