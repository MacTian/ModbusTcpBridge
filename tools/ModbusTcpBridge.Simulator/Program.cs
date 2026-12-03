using System.Net;
using FluentModbus;
using ModbusTcpBridge.Simulator;

SimulatorOptions options;
try
{
    options = SimulatorOptions.Parse(args);
}
catch (Exception exception) when (exception is ArgumentException or FormatException)
{
    Console.Error.WriteLine(exception.Message);
    Environment.ExitCode = 2;
    return;
}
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
