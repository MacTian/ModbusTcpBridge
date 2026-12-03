using ModbusTcpBridge.Core;

namespace ModbusTcpBridge.Service;

public sealed class BridgeWorker(
    BridgeOptions options,
    BridgeOptionsStore store,
    ILogger<BridgeWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var logDirectory = Path.Combine(
            Path.GetDirectoryName(store.FilePath) ?? AppContext.BaseDirectory,
            "logs");
        using var fileLogger = new FileBridgeLogger(
            logDirectory,
            retentionDays: options.Runtime.LogRetentionDays);
        var bridgeLogger = new HostBridgeLogger(logger, fileLogger);
        await using var runner = new BridgeRunner(
            options,
            endpoint => new FluentModbusBridgeClient(
                endpoint,
                options.Runtime.ConnectTimeoutMs,
                options.Runtime.RequestTimeoutMs),
            bridgeLogger);

        runner.StatusChanged += (_, status) =>
        {
            logger.LogInformation(
                "Bridge state={State} success={Success} failed={Failed} batches={Batches} error={Error}",
                status.State,
                status.SuccessfulPolls,
                status.FailedPolls,
                status.TotalBatchesWritten,
                status.LastError);
        };

        await runner.StartAsync(stoppingToken);
        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            await runner.StopAsync();
        }
    }

    private sealed class HostBridgeLogger(
        ILogger<BridgeWorker> logger,
        IBridgeLogger fileLogger) : IBridgeLogger
    {
        public void Info(string message)
        {
            logger.LogInformation("{Message}", message);
            fileLogger.Info(message);
        }

        public void Warning(string message)
        {
            logger.LogWarning("{Message}", message);
            fileLogger.Warning(message);
        }

        public void Error(string message, Exception? exception = null)
        {
            logger.LogError(exception, "{Message}", message);
            fileLogger.Error(message, exception);
        }
    }
}
