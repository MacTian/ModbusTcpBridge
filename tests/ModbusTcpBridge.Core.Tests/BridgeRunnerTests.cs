using ModbusTcpBridge.Core;

namespace ModbusTcpBridge.Core.Tests;

public sealed class BridgeRunnerTests
{
    [Fact]
    public async Task HealthyCycle_UpdatesStatusAndCounters()
    {
        var options = CreateOptions(registerCount: 3);
        var source = new FakeBridgeClient([4, 5, 6]);
        var target = new FakeBridgeClient([]);
        await using var runner = CreateRunner(options, source, target);

        var result = await runner.ExecuteCycleAsync(CancellationToken.None);

        Assert.True(result.WroteTarget);
        Assert.Equal(BridgeRunState.Running, runner.Status.State);
        Assert.Equal(1, runner.Status.SuccessfulPolls);
        Assert.Equal(0, runner.Status.FailedPolls);
        Assert.Equal(1, runner.Status.TotalBatchesWritten);
        Assert.Equal(3, runner.Status.LastRegistersRead);
        Assert.NotNull(runner.Status.LastSuccessUtc);
    }

    [Fact]
    public async Task FailedCycle_RecordsDegradedStateAndResetsWriteCache()
    {
        var options = CreateOptions(registerCount: 2);
        options.Runtime.RetryCount = 1;
        var source = new FakeBridgeClient([1, 2]);
        var target = new FakeBridgeClient([]);
        await using var runner = CreateRunner(options, source, target);
        await runner.ExecuteCycleAsync(CancellationToken.None);
        source.ReadException = new IOException("network down");

        await Assert.ThrowsAsync<BridgeOperationException>(
            () => runner.ExecuteCycleAsync(CancellationToken.None));

        Assert.Equal(BridgeRunState.Degraded, runner.Status.State);
        Assert.Equal(1, runner.Status.FailedPolls);
        Assert.Equal("network down", runner.Status.LastError);

        source.ReadException = null;
        await runner.ExecuteCycleAsync(CancellationToken.None);

        Assert.Equal(2, target.Writes.Count);
        Assert.Equal(BridgeRunState.Running, runner.Status.State);
    }

    [Fact]
    public async Task StartAndStop_TransitionThroughExpectedStates()
    {
        var options = CreateOptions(registerCount: 1);
        options.Runtime.PollIntervalMs = 50;
        var source = new FakeBridgeClient([9]);
        var target = new FakeBridgeClient([]);
        await using var runner = CreateRunner(options, source, target);

        await runner.StartAsync();
        await WaitUntilAsync(() => runner.Status.SuccessfulPolls >= 1);
        await runner.StopAsync();

        Assert.Equal(BridgeRunState.Stopped, runner.Status.State);
        Assert.False(source.IsConnected);
        Assert.False(target.IsConnected);
    }

    [Fact]
    public async Task RetryCount_IsNumberOfRetriesAfterInitialAttempt()
    {
        var options = CreateOptions(registerCount: 1);
        options.Runtime.RetryCount = 2;
        options.Runtime.RetryBackoffMs = 1;
        var source = new FakeBridgeClient([1])
        {
            ReadException = new IOException("still down")
        };
        var target = new FakeBridgeClient([]);
        await using var runner = CreateRunner(options, source, target);

        await Assert.ThrowsAsync<BridgeOperationException>(
            () => runner.ExecuteCycleAsync(CancellationToken.None));

        Assert.Equal(3, source.ReadAttempts);
    }

    [Fact]
    public async Task ReconnectedTarget_ForcesFullResynchronizationWhenSourceIsStatic()
    {
        var options = CreateOptions(registerCount: 2);
        options.Runtime.RetryCount = 0;
        var source = new FakeBridgeClient([5, 6]);
        var target = new FakeBridgeClient([]);
        await using var runner = CreateRunner(options, source, target);
        await runner.ExecuteCycleAsync(CancellationToken.None);
        target.Disconnect();

        await runner.ExecuteCycleAsync(CancellationToken.None);

        Assert.Equal(2, target.Writes.Count);
        Assert.Equal([5, 6], target.Writes[^1].Values);
    }

    [Fact]
    public async Task PeriodicFullResync_RewritesStaticSourceWithoutDisconnectSignal()
    {
        var options = CreateOptions(registerCount: 2);
        options.Runtime.RetryCount = 0;
        options.Runtime.FullResyncIntervalMs = 1_000;
        var timeProvider = new ManualTimeProvider(new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero));
        var source = new FakeBridgeClient([7, 8]);
        var target = new FakeBridgeClient([]);
        await using var runner = CreateRunner(options, source, target, timeProvider);
        await runner.ExecuteCycleAsync(CancellationToken.None);

        timeProvider.Advance(TimeSpan.FromSeconds(2));
        await runner.ExecuteCycleAsync(CancellationToken.None);

        Assert.Equal(2, target.Writes.Count);
        Assert.Equal([7, 8], target.Writes[^1].Values);
    }

    private static BridgeRunner CreateRunner(
        BridgeOptions options,
        FakeBridgeClient source,
        FakeBridgeClient target,
        TimeProvider? timeProvider = null)
    {
        var clients = new Queue<IBridgeClient>([source, target]);
        return new BridgeRunner(
            options,
            _ => clients.Dequeue(),
            new CapturingLogger(),
            timeProvider);
    }

    private static BridgeOptions CreateOptions(int registerCount)
    {
        var options = BridgeOptions.CreateDefault();
        options.Mapping.RegisterCount = registerCount;
        options.Mapping.OffsetAddress = 20;
        options.Runtime.PollIntervalMs = 50;
        options.Runtime.RetryCount = 2;
        options.Runtime.RetryBackoffMs = 1;
        return options;
    }

    private static async Task WaitUntilAsync(Func<bool> predicate)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        while (!predicate())
        {
            timeout.Token.ThrowIfCancellationRequested();
            await Task.Delay(10, timeout.Token);
        }
    }

    private sealed class CapturingLogger : IBridgeLogger
    {
        public List<string> Messages { get; } = [];

        public void Info(string message) => Messages.Add(message);

        public void Warning(string message) => Messages.Add(message);

        public void Error(string message, Exception? exception = null) => Messages.Add(message);
    }

    private sealed class ManualTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private DateTimeOffset _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan duration)
        {
            _utcNow += duration;
        }
    }

    private sealed class FakeBridgeClient(ushort[] values) : IBridgeClient
    {
        public ushort[] Values { get; set; } = values;
        public Exception? ReadException { get; set; }
        public int ReadAttempts { get; private set; }
        public List<(int StartAddress, ushort[] Values)> Writes { get; } = [];
        public bool IsConnected { get; private set; }

        public Task ConnectAsync(CancellationToken cancellationToken)
        {
            IsConnected = true;
            return Task.CompletedTask;
        }

        public Task<ushort[]> ReadHoldingRegistersAsync(
            byte unitId,
            ushort startAddress,
            ushort count,
            CancellationToken cancellationToken)
        {
            ReadAttempts++;
            if (ReadException is not null)
            {
                throw ReadException;
            }

            return Task.FromResult(Values.Take(count).ToArray());
        }

        public Task WriteHoldingRegistersAsync(
            byte unitId,
            ushort startAddress,
            IReadOnlyList<ushort> values,
            CancellationToken cancellationToken)
        {
            Writes.Add((startAddress, values.ToArray()));
            return Task.CompletedTask;
        }

        public void Disconnect()
        {
            IsConnected = false;
        }
    }
}
