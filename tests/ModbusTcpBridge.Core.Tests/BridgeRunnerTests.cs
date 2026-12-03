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

    private static BridgeRunner CreateRunner(
        BridgeOptions options,
        FakeBridgeClient source,
        FakeBridgeClient target)
    {
        var clients = new Queue<IBridgeClient>([source, target]);
        return new BridgeRunner(
            options,
            _ => clients.Dequeue(),
            new CapturingLogger());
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

    private sealed class FakeBridgeClient(ushort[] values) : IBridgeClient
    {
        public ushort[] Values { get; set; } = values;
        public Exception? ReadException { get; set; }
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
