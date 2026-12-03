using ModbusTcpBridge.Simulator;

namespace ModbusTcpBridge.Service.Tests;

public sealed class SimulatorOptionsTests
{
    [Fact]
    public void Parse_DefaultsAreExecutable()
    {
        var options = SimulatorOptions.Parse([]);

        Assert.Equal(1_502, options.Port);
        Assert.Equal((byte)1, options.SourceUnit);
        Assert.Equal((byte)2, options.TargetUnit);
        Assert.Equal(100, options.Count);
    }

    [Fact]
    public void Parse_RejectsZeroUnitIdentifier()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SimulatorOptions.Parse(["--source-unit", "0"]));
    }

    [Fact]
    public void Parse_RejectsSourceRangeOverflow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SimulatorOptions.Parse(
                ["--source-start", "65535", "--count", "2"]));
    }

    [Fact]
    public void Parse_RejectsTargetRangeOverflow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SimulatorOptions.Parse(
                ["--target-start", "65535", "--count", "2"]));
    }
}
