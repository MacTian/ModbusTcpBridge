using ModbusTcpBridge.Core;

namespace ModbusTcpBridge.Core.Tests;

public sealed class BridgeOptionsValidatorTests
{
    [Fact]
    public void DefaultOptions_AreValid()
    {
        var result = BridgeOptionsValidator.Validate(BridgeOptions.CreateDefault());

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void SourceRangeOverflow_IsRejected()
    {
        var options = BridgeOptions.CreateDefault();
        options.Mapping.SourceStartAddress = 65_500;
        options.Mapping.RegisterCount = 100;

        var result = BridgeOptionsValidator.Validate(options);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("source range", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void OffsetOverflow_IsRejected()
    {
        var options = BridgeOptions.CreateDefault();
        options.Mapping.SourceStartAddress = 60_000;
        options.Mapping.OffsetAddress = 10_000;

        var result = BridgeOptionsValidator.Validate(options);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("offset", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TargetRangeOverflow_IsRejected()
    {
        var options = BridgeOptions.CreateDefault();
        options.Mapping.SourceStartAddress = 0;
        options.Mapping.OffsetAddress = 65_500;
        options.Mapping.RegisterCount = 100;

        var result = BridgeOptionsValidator.Validate(options);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("target range", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(126)]
    public void RegisterCountOutsideModbusReadLimit_IsRejected(int count)
    {
        var options = BridgeOptions.CreateDefault();
        options.Mapping.RegisterCount = count;

        var result = BridgeOptionsValidator.Validate(options);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("register count", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void WriteBatchAboveFunction16Limit_IsRejected()
    {
        var options = BridgeOptions.CreateDefault();
        options.Mapping.WriteBatchSize = 124;

        var result = BridgeOptionsValidator.Validate(options);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("batch", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(49)]
    public void PollIntervalBelowSafetyFloor_IsRejected(int intervalMs)
    {
        var options = BridgeOptions.CreateDefault();
        options.Runtime.PollIntervalMs = intervalMs;

        var result = BridgeOptionsValidator.Validate(options);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("poll interval", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void InvalidEndpointValues_AreRejected()
    {
        var options = BridgeOptions.CreateDefault();
        options.Source.Host = " ";
        options.Source.Port = 0;
        options.Target.UnitId = 256;

        var result = BridgeOptionsValidator.Validate(options);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("source host", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.Contains("source port", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.Contains("target unit id", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void NullNestedSections_ReturnValidationErrorsInsteadOfThrowing()
    {
        var options = BridgeOptions.CreateDefault();
        options.Source = null!;
        options.Target = null!;
        options.Mapping = null!;
        options.Runtime = null!;

        var result = BridgeOptionsValidator.Validate(options);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("source", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.Contains("target", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.Contains("mapping", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.Contains("runtime", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public void LogRetentionOutsideSupportedRange_IsRejected(int days)
    {
        var options = BridgeOptions.CreateDefault();
        options.Runtime.LogRetentionDays = days;

        var result = BridgeOptionsValidator.Validate(options);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("log retention", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(999)]
    [InlineData(3_600_001)]
    public void FullResyncIntervalOutsideSupportedRange_IsRejected(int intervalMs)
    {
        var options = BridgeOptions.CreateDefault();
        options.Runtime.FullResyncIntervalMs = intervalMs;

        var result = BridgeOptionsValidator.Validate(options);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("resync", StringComparison.OrdinalIgnoreCase));
    }
}
