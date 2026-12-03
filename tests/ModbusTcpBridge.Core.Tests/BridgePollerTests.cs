using ModbusTcpBridge.Core;

namespace ModbusTcpBridge.Core.Tests;

public sealed class BridgePollerTests
{
    [Fact]
    public async Task FirstCycle_WritesCompleteSourceBlockToOffsetTarget()
    {
        var options = CreateOptions(registerCount: 4, offset: 100);
        var source = new FakeBridgeClient([10, 20, 30, 40]);
        var target = new FakeBridgeClient([]);
        var poller = new BridgePoller(source, target, options);

        var result = await poller.ExecuteCycleAsync(CancellationToken.None);

        Assert.True(result.WroteTarget);
        Assert.False(result.WriteSkipped);
        Assert.Equal(4, result.RegistersRead);
        var write = Assert.Single(target.Writes);
        Assert.Equal(100, write.StartAddress);
        Assert.Equal([10, 20, 30, 40], write.Values);
    }

    [Fact]
    public async Task UnchangedCycle_SkipsTargetWriteWhenWriteOnChangeEnabled()
    {
        var options = CreateOptions(registerCount: 3);
        var source = new FakeBridgeClient([1, 2, 3]);
        var target = new FakeBridgeClient([]);
        var poller = new BridgePoller(source, target, options);
        await poller.ExecuteCycleAsync(CancellationToken.None);

        var result = await poller.ExecuteCycleAsync(CancellationToken.None);

        Assert.False(result.WroteTarget);
        Assert.True(result.WriteSkipped);
        Assert.Single(target.Writes);
    }

    [Fact]
    public async Task ChangedCycle_RewritesWholeBlock()
    {
        var options = CreateOptions(registerCount: 3);
        var source = new FakeBridgeClient([1, 2, 3]);
        var target = new FakeBridgeClient([]);
        var poller = new BridgePoller(source, target, options);
        await poller.ExecuteCycleAsync(CancellationToken.None);
        source.Values = [1, 9, 3];

        var result = await poller.ExecuteCycleAsync(CancellationToken.None);

        Assert.True(result.WroteTarget);
        Assert.Equal(2, target.Writes.Count);
        Assert.Equal([1, 9, 3], target.Writes[1].Values);
    }

    [Fact]
    public async Task WriteOnChangeDisabled_AlwaysWrites()
    {
        var options = CreateOptions(registerCount: 2);
        options.Mapping.WriteOnChange = false;
        var source = new FakeBridgeClient([7, 8]);
        var target = new FakeBridgeClient([]);
        var poller = new BridgePoller(source, target, options);

        await poller.ExecuteCycleAsync(CancellationToken.None);
        await poller.ExecuteCycleAsync(CancellationToken.None);

        Assert.Equal(2, target.Writes.Count);
    }

    [Fact]
    public async Task ReadLimit125_IsSplitInto123AndTwoRegisterWrites()
    {
        var options = CreateOptions(registerCount: 125, offset: 1000);
        options.Mapping.WriteBatchSize = 123;
        var values = Enumerable.Range(1, 125).Select(value => (ushort)value).ToArray();
        var source = new FakeBridgeClient(values);
        var target = new FakeBridgeClient([]);
        var poller = new BridgePoller(source, target, options);

        var result = await poller.ExecuteCycleAsync(CancellationToken.None);

        Assert.Equal(2, result.BatchesWritten);
        Assert.Equal(2, target.Writes.Count);
        Assert.Equal(123, target.Writes[0].Values.Length);
        Assert.Equal(2, target.Writes[1].Values.Length);
        Assert.Equal(1000, target.Writes[0].StartAddress);
        Assert.Equal(1123, target.Writes[1].StartAddress);
    }

    [Fact]
    public async Task FailedBatch_DoesNotAdvanceWriteCache()
    {
        var options = CreateOptions(registerCount: 125);
        options.Mapping.WriteBatchSize = 100;
        var original = Enumerable.Repeat((ushort)1, 125).ToArray();
        var changed = Enumerable.Repeat((ushort)2, 125).ToArray();
        var source = new FakeBridgeClient(original);
        var target = new FakeBridgeClient([]);
        var poller = new BridgePoller(source, target, options);
        await poller.ExecuteCycleAsync(CancellationToken.None);
        source.Values = changed;
        target.FailAtWrite = 4;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => poller.ExecuteCycleAsync(CancellationToken.None));

        target.FailAtWrite = null;
        await poller.ExecuteCycleAsync(CancellationToken.None);

        Assert.Equal(5, target.Writes.Count);
        Assert.Equal(25, target.Writes[^1].Values.Length);
        Assert.All(target.Writes[^1].Values, value => Assert.Equal((ushort)2, value));
    }

    private static BridgeOptions CreateOptions(int registerCount, int offset = 10)
    {
        var options = BridgeOptions.CreateDefault();
        options.Mapping.SourceStartAddress = 0;
        options.Mapping.OffsetAddress = (ushort)offset;
        options.Mapping.RegisterCount = registerCount;
        options.Mapping.WriteBatchSize = 123;
        options.Mapping.WriteOnChange = true;
        return options;
    }

    private sealed class FakeBridgeClient(ushort[] values) : IBridgeClient
    {
        public ushort[] Values { get; set; } = values;
        public List<(int StartAddress, ushort[] Values)> Writes { get; } = [];
        public int? FailAtWrite { get; set; }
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
            Assert.Equal(0, startAddress);
            return Task.FromResult(Values.Take(count).ToArray());
        }

        public Task WriteHoldingRegistersAsync(
            byte unitId,
            ushort startAddress,
            IReadOnlyList<ushort> values,
            CancellationToken cancellationToken)
        {
            if (FailAtWrite == Writes.Count + 1)
            {
                throw new InvalidOperationException("simulated batch failure");
            }

            Writes.Add((startAddress, values.ToArray()));
            return Task.CompletedTask;
        }

        public void Disconnect()
        {
            IsConnected = false;
        }
    }
}
