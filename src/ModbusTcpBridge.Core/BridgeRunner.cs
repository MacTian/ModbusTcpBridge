using System.Diagnostics;

namespace ModbusTcpBridge.Core;

public sealed class BridgeRunner : IAsyncDisposable
{
    private readonly BridgeOptions _options;
    private readonly IBridgeClient _source;
    private readonly IBridgeClient _target;
    private readonly BridgePoller _poller;
    private readonly IBridgeLogger _logger;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _cycleGate = new(1, 1);
    private readonly SemaphoreSlim _lifecycleGate = new(1, 1);
    private readonly object _statusLock = new();
    private BridgeStatus _status = BridgeStatus.Stopped;
    private CancellationTokenSource? _runCancellation;
    private Task? _runTask;
    private bool _disposed;
    private DateTimeOffset _nextFullResyncUtc = DateTimeOffset.MinValue;

    public BridgeRunner(
        BridgeOptions options,
        Func<EndpointOptions, IBridgeClient> clientFactory,
        IBridgeLogger? logger = null,
        TimeProvider? timeProvider = null)
    {
        var validation = BridgeOptionsValidator.Validate(options);
        if (!validation.IsValid)
        {
            throw new ArgumentException(string.Join(Environment.NewLine, validation.Errors), nameof(options));
        }

        _options = options.Clone();
        _source = clientFactory(_options.Source);
        _target = clientFactory(_options.Target);
        _poller = new BridgePoller(_source, _target, _options);
        _logger = logger ?? NullBridgeLogger.Instance;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public event EventHandler<BridgeStatus>? StatusChanged;

    public BridgeStatus Status
    {
        get
        {
            lock (_statusLock)
            {
                return _status;
            }
        }
    }

    public bool IsRunning => _runTask is { IsCompleted: false };

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (IsRunning)
            {
                return;
            }

            _runCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            PublishStatus(Status with
            {
                State = BridgeRunState.Starting,
                LastError = null
            });

            _logger.Info("Bridge runner starting.");
            _runTask = RunLoopAsync(_runCancellation.Token);
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    public async Task StopAsync()
    {
        ThrowIfDisposed();
        await _lifecycleGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_runCancellation is null)
            {
                return;
            }

            PublishStatus(Status with { State = BridgeRunState.Stopping });
            _runCancellation.Cancel();

            if (_runTask is not null)
            {
                try
                {
                    await _runTask.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
            }

            DisconnectClients();
            _runCancellation.Dispose();
            _runCancellation = null;
            _runTask = null;
            PublishStatus(Status with { State = BridgeRunState.Stopped });
            _logger.Info("Bridge runner stopped.");
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    public async Task<BridgeCycleResult> ExecuteCycleAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        await _cycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        var stopwatch = Stopwatch.StartNew();
        try
        {
            Exception? lastException = null;
            var maximumAttempts = _options.Runtime.RetryCount + 1;
            for (var attempt = 1; attempt <= maximumAttempts; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);
                    ResetWriteCacheIfResyncDue();
                    var result = await _poller.ExecuteCycleAsync(cancellationToken).ConfigureAwait(false);
                    stopwatch.Stop();
                    PublishSuccess(result, stopwatch.Elapsed.TotalMilliseconds);
                    return result;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    lastException = exception;
                    _logger.Warning(
                        $"Bridge attempt {attempt}/{maximumAttempts} failed: {exception.Message}");
                    _poller.ResetWriteCache();
                    DisconnectClients();

                    if (attempt < maximumAttempts)
                    {
                        await DelayAsync(
                            _options.Runtime.RetryBackoffMs * attempt,
                            cancellationToken).ConfigureAwait(false);
                    }
                }
            }

            stopwatch.Stop();
            var failure = lastException ?? new InvalidOperationException("Bridge cycle failed.");
            PublishFailure(failure, stopwatch.Elapsed.TotalMilliseconds);
            _logger.Error("Bridge cycle failed after all retry attempts.", failure);
            throw new BridgeOperationException("Bridge cycle failed.", failure);
        }
        finally
        {
            _cycleGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        await StopAsync().ConfigureAwait(false);
        _disposed = true;
        _cycleGate.Dispose();
        _lifecycleGate.Dispose();
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await ExecuteCycleAsync(cancellationToken).ConfigureAwait(false);
                    await DelayAsync(_options.Runtime.PollIntervalMs, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (BridgeOperationException)
                {
                    var multiplier = Math.Min(10, Math.Max(1, Status.ConsecutiveFailures));
                    var delay = Math.Min(30_000, _options.Runtime.RetryBackoffMs * multiplier);
                    await DelayAsync(delay, cancellationToken).ConfigureAwait(false);
                }
            }
        }
        finally
        {
            DisconnectClients();
        }
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        var reconnected = false;
        if (!_source.IsConnected)
        {
            await _source.ConnectAsync(cancellationToken).ConfigureAwait(false);
            reconnected = true;
        }

        if (!_target.IsConnected)
        {
            await _target.ConnectAsync(cancellationToken).ConfigureAwait(false);
            reconnected = true;
        }

        if (reconnected)
        {
            _poller.ResetWriteCache();
        }
    }

    private static async Task DelayAsync(int milliseconds, CancellationToken cancellationToken)
    {
        if (milliseconds > 0)
        {
            await Task.Delay(milliseconds, cancellationToken).ConfigureAwait(false);
        }
    }

    private void ResetWriteCacheIfResyncDue()
    {
        var now = _timeProvider.GetUtcNow();
        if (now < _nextFullResyncUtc)
        {
            return;
        }

        _poller.ResetWriteCache();
        _nextFullResyncUtc = now.AddMilliseconds(_options.Runtime.FullResyncIntervalMs);
    }

    private void PublishSuccess(BridgeCycleResult result, double latencyMs)
    {
        var current = Status;
        PublishStatus(current with
        {
            State = BridgeRunState.Running,
            SuccessfulPolls = current.SuccessfulPolls + 1,
            ConsecutiveFailures = 0,
            TotalBatchesWritten = current.TotalBatchesWritten + result.BatchesWritten,
            TotalWritesSkipped = current.TotalWritesSkipped + (result.WriteSkipped ? 1 : 0),
            LastRegistersRead = result.RegistersRead,
            LastLatencyMs = latencyMs,
            LastSuccessUtc = DateTimeOffset.UtcNow,
            LastError = null
        });
    }

    private void PublishFailure(Exception exception, double latencyMs)
    {
        var current = Status;
        PublishStatus(current with
        {
            State = BridgeRunState.Degraded,
            FailedPolls = current.FailedPolls + 1,
            ConsecutiveFailures = current.ConsecutiveFailures + 1,
            LastLatencyMs = latencyMs,
            LastFailureUtc = DateTimeOffset.UtcNow,
            LastError = exception.Message
        });
    }

    private void PublishStatus(BridgeStatus status)
    {
        lock (_statusLock)
        {
            _status = status;
        }

        try
        {
            StatusChanged?.Invoke(this, status);
        }
        catch (Exception exception)
        {
            _logger.Warning($"Status subscriber failed: {exception.Message}");
        }
    }

    private void DisconnectClients()
    {
        try
        {
            _source.Disconnect();
        }
        catch (Exception exception)
        {
            _logger.Warning($"Source disconnect failed: {exception.Message}");
        }

        try
        {
            _target.Disconnect();
        }
        catch (Exception exception)
        {
            _logger.Warning($"Target disconnect failed: {exception.Message}");
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
