namespace ModbusTcpBridge.Service;

public sealed record ServiceCommandLineOptions(
    bool ConfigWasExplicit,
    string? ConfigPath,
    bool ValidateOnly,
    bool RunOnce);

public sealed class ServiceCommandLineException : Exception
{
    public ServiceCommandLineException(string message)
        : base(message)
    {
    }
}

public static class ServiceCommandLine
{
    public static ServiceCommandLineOptions Parse(string[] arguments)
    {
        string? configPath = null;
        var configWasExplicit = false;
        var validateOnly = false;
        var runOnce = false;

        for (var index = 0; index < arguments.Length; index++)
        {
            var argument = arguments[index].ToLowerInvariant();
            switch (argument)
            {
                case "--config":
                    configWasExplicit = true;
                    if (index + 1 >= arguments.Length ||
                        arguments[index + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        throw new ServiceCommandLineException("--config requires a file path.");
                    }

                    configPath = arguments[++index];
                    break;

                case "--validate":
                    validateOnly = true;
                    break;

                case "--once":
                    runOnce = true;
                    break;

                default:
                    throw new ServiceCommandLineException($"Unrecognized argument: {argument}");
            }
        }

        return new ServiceCommandLineOptions(
            configWasExplicit,
            configPath,
            validateOnly,
            runOnce);
    }
}
