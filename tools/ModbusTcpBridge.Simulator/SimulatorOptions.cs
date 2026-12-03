namespace ModbusTcpBridge.Simulator;

public sealed record SimulatorOptions(
    string Host,
    int Port,
    byte SourceUnit,
    byte TargetUnit,
    int SourceStart,
    int TargetStart,
    int Count,
    int IntervalMs,
    int WrapValue)
{
    public static SimulatorOptions Parse(string[] arguments)
    {
        var options = new SimulatorOptions(
            GetOption(arguments, "--host") ?? "127.0.0.1",
            GetIntOption(arguments, "--port", 1_502, 1, 65_535),
            (byte)GetIntOption(arguments, "--source-unit", 1, 1, 255),
            (byte)GetIntOption(arguments, "--target-unit", 2, 1, 255),
            GetIntOption(arguments, "--source-start", 0, 0, 65_535),
            GetIntOption(arguments, "--target-start", 100, 0, 65_535),
            GetIntOption(arguments, "--count", 100, 1, 125),
            GetIntOption(arguments, "--interval", 1_000, 50, 3_600_000),
            GetIntOption(arguments, "--wrap", 10_000, 2, 32_767));

        if ((long)options.SourceStart + options.Count > 65_536)
        {
            throw new ArgumentOutOfRangeException(
                nameof(arguments),
                "Source range exceeds Modbus address 65535.");
        }

        if ((long)options.TargetStart + options.Count > 65_536)
        {
            throw new ArgumentOutOfRangeException(
                nameof(arguments),
                "Target range exceeds Modbus address 65535.");
        }

        return options;
    }

    private static string? GetOption(string[] arguments, string name)
    {
        var index = Array.FindIndex(arguments, value =>
            string.Equals(value, name, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
    }

    private static int GetIntOption(
        string[] arguments,
        string name,
        int defaultValue,
        int minimum,
        int maximum)
    {
        var text = GetOption(arguments, name);
        if (text is null)
        {
            return defaultValue;
        }

        if (!int.TryParse(text, out var value) || value < minimum || value > maximum)
        {
            throw new ArgumentOutOfRangeException(name, $"{name} must be between {minimum} and {maximum}.");
        }

        return value;
    }
}
