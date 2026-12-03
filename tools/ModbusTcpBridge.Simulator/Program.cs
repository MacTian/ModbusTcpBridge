using System.Net;
using FluentModbus;

var options = SimulatorOptions.Parse(args);
using var server = new ModbusTcpServer();
server.AddUnit(options.SourceUnit);
if (options.TargetUnit != options.SourceUnit)
{
    server.AddUnit(options.TargetUnit);
}

server.Start(new IPEndPoint(IPAddress.Parse(options.Host), options.Port));
Console.WriteLine(
    $"Modbus simulator listening on {options.Host}:{options.Port}; " +
    $"source unit={options.SourceUnit}, target unit={options.TargetUnit}");
Console.WriteLine(
    $"Source registers {options.SourceStart}..{options.SourceStart + options.Count - 1}; " +
    $"target base={options.TargetStart}");
Console.WriteLine("Press Ctrl+C to stop.");

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

var cycle = 0;
try
{
    while (!cancellation.IsCancellationRequested)
    {
        var source = server.GetHoldingRegisters(options.SourceUnit);
        for (var index = 0; index < options.Count; index++)
        {
            source[options.SourceStart + index] =
                (short)((index + 1 + cycle) % options.WrapValue);
        }

        if (cycle % 5 == 0)
        {
            var target = server.GetHoldingRegisters(options.TargetUnit);
            var first = (ushort)target[options.TargetStart];
            var last = (ushort)target[options.TargetStart + options.Count - 1];
            Console.WriteLine(
                $"cycle={cycle,5} target[{options.TargetStart}]={first} " +
                $"target[{options.TargetStart + options.Count - 1}]={last}");
        }

        cycle++;
        await Task.Delay(options.IntervalMs, cancellation.Token);
    }
}
catch (OperationCanceledException)
{
}

internal sealed record SimulatorOptions(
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
    public static SimulatorOptions Parse(string[] arguments) => new(
        GetOption(arguments, "--host") ?? "127.0.0.1",
        GetIntOption(arguments, "--port", 1_502, 1, 65_535),
        (byte)GetIntOption(arguments, "--source-unit", 1, 0, 255),
        (byte)GetIntOption(arguments, "--target-unit", 2, 0, 255),
        GetIntOption(arguments, "--source-start", 0, 0, 65_535),
        GetIntOption(arguments, "--target-start", 100, 0, 65_535),
        GetIntOption(arguments, "--count", 100, 1, 125),
        GetIntOption(arguments, "--interval", 1_000, 50, 3_600_000),
        GetIntOption(arguments, "--wrap", 10_000, 2, 32_767));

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
