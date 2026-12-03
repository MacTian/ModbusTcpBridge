using ModbusTcpBridge.Service;

namespace ModbusTcpBridge.Service.Tests;

public sealed class ServiceCommandLineTests
{
    [Fact]
    public void Parse_WithoutConfig_UsesImplicitDefaultConfiguration()
    {
        var options = ServiceCommandLine.Parse([]);

        Assert.False(options.ConfigWasExplicit);
        Assert.Null(options.ConfigPath);
        Assert.False(options.ValidateOnly);
        Assert.False(options.RunOnce);
    }

    [Fact]
    public void Parse_ExplicitConfigAndFlags_AreCaptured()
    {
        var options = ServiceCommandLine.Parse(
            ["--config", "settings.json", "--validate", "--once"]);

        Assert.True(options.ConfigWasExplicit);
        Assert.Equal("settings.json", options.ConfigPath);
        Assert.True(options.ValidateOnly);
        Assert.True(options.RunOnce);
    }

    [Fact]
    public void Parse_ConfigWithoutValue_ThrowsCommandLineException()
    {
        var exception = Assert.Throws<ServiceCommandLineException>(
            () => ServiceCommandLine.Parse(["--config"]));

        Assert.Contains("--config", exception.Message);
    }

    [Fact]
    public void Parse_FlagsAfterConfig_DoNotBecomeConfigPath()
    {
        var exception = Assert.Throws<ServiceCommandLineException>(
            () => ServiceCommandLine.Parse(["--config", "--validate"]));

        Assert.Contains("--config", exception.Message);
    }

    [Theory]
    [InlineData("--vaildate")]
    [InlineData("--oncee")]
    [InlineData("unexpected-positional")]
    public void Parse_UnknownArguments_FailInsteadOfStartingContinuousMode(string argument)
    {
        var exception = Assert.Throws<ServiceCommandLineException>(
            () => ServiceCommandLine.Parse([argument]));

        Assert.Contains(argument, exception.Message);
    }
}
