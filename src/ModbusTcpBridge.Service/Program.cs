using ModbusTcpBridge.Core;
using ModbusTcpBridge.Service;

ServiceCommandLineOptions commandLine;
try
{
    commandLine = ServiceCommandLine.Parse(args);
}
catch (ServiceCommandLineException exception)
{
    Console.Error.WriteLine(exception.Message);
    Environment.ExitCode = 2;
    return;
}

var configPath = commandLine.ConfigWasExplicit
    ? Path.GetFullPath(commandLine.ConfigPath!)
    : GetDefaultConfigPath();
var store = new BridgeOptionsStore(configPath);
BridgeOptions options;
try
{
    options = commandLine.ConfigWasExplicit ? store.Load() : store.LoadOrCreate();
}
catch (BridgeConfigurationException exception)
{
    Console.Error.WriteLine(exception.Message);
    Environment.ExitCode = 1;
    return;
}

if (commandLine.ValidateOnly)
{
    Console.WriteLine($"Configuration is valid: {store.FilePath}");
    return;
}

if (commandLine.RunOnce)
{
    try
    {
        using var fileLogger = new FileBridgeLogger(
            GetLogDirectory(store.FilePath),
            retentionDays: options.Runtime.LogRetentionDays);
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
