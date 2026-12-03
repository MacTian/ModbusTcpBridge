using ModbusTcpBridge.Core;
using ModbusTcpBridge.Service;

var configPath = GetOption(args, "--config") ?? GetDefaultConfigPath();
var store = new BridgeOptionsStore(configPath);
var options = store.LoadOrCreate();

if (args.Contains("--validate", StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine($"Configuration is valid: {store.FilePath}");
    return;
}

if (args.Contains("--once", StringComparer.OrdinalIgnoreCase))
{
    try
    {
        using var fileLogger = new FileBridgeLogger(GetLogDirectory(store.FilePath));
        await using var runner = new BridgeRunner(
            options,
            endpoint => new FluentModbusBridgeClient(
                endpoint,
                options.Runtime.ConnectTimeoutMs,
                options.Runtime.RequestTimeoutMs),
            new CompositeBridgeLogger(Console.WriteLine, fileLogger));

        var result = await runner.ExecuteCycleAsync(CancellationToken.None);
        Console.WriteLine(
            $"Cycle complete: read={result.RegistersRead}, batches={result.BatchesWritten}, " +
            $"wrote={result.WroteTarget}, skipped={result.WriteSkipped}");
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"Bridge cycle failed: {exception.GetBaseException().Message}");
        Environment.ExitCode = 1;
    }

    return;
}

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(serviceOptions =>
{
    serviceOptions.ServiceName = "ModbusTcpBridge";
});
builder.Services.AddSingleton(options);
builder.Services.AddSingleton(store);
builder.Services.AddHostedService<BridgeWorker>();

var host = builder.Build();
await host.RunAsync();

static string? GetOption(string[] arguments, string name)
{
    var index = Array.FindIndex(arguments, value =>
        string.Equals(value, name, StringComparison.OrdinalIgnoreCase));
    return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
}

static string GetDefaultConfigPath()
{
    var baseDirectory = OperatingSystem.IsWindows()
        ? Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
        : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    return Path.Combine(baseDirectory, "ModbusTcpBridge", "bridge.settings.json");
}

static string GetLogDirectory(string configPath) =>
    Path.Combine(Path.GetDirectoryName(configPath) ?? AppContext.BaseDirectory, "logs");

internal sealed class CompositeBridgeLogger(Action<string> console, IBridgeLogger file) : IBridgeLogger
{
    public void Info(string message)
    {
        console($"[INFO] {message}");
        file.Info(message);
    }

    public void Warning(string message)
    {
        console($"[WARN] {message}");
        file.Warning(message);
    }

    public void Error(string message, Exception? exception = null)
    {
        console($"[ERROR] {message}{(exception is null ? string.Empty : $": {exception.Message}")}");
        file.Error(message, exception);
    }
}
