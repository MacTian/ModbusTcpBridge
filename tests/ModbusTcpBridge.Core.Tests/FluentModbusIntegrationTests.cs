using System.Net;
using System.Net.Sockets;
using FluentModbus;
using ModbusTcpBridge.Core;

namespace ModbusTcpBridge.Core.Tests;

public sealed class FluentModbusIntegrationTests
{
    [Fact]
    public async Task Adapter_ReadsAndWritesHoldingRegistersOverTcp()
    {
        var port = GetFreeTcpPort();
        using var server = new ModbusTcpServer();
        server.AddUnit(1);
        server.AddUnit(2);
        var sourceRegisters = server.GetHoldingRegisters(1);
        sourceRegisters[0] = 11;
        sourceRegisters[1] = 22;
        sourceRegisters[2] = 33;
        server.Start(new IPEndPoint(IPAddress.Loopback, port));

        await using var client = new FluentModbusBridgeClient(
            new EndpointOptions
            {
                Host = "127.0.0.1",
                Port = port,
                UnitId = 2
            },
            connectTimeoutMs: 1_000,
            requestTimeoutMs: 1_000);

        await client.ConnectAsync(CancellationToken.None);
        var read = await client.ReadHoldingRegistersAsync(1, 0, 3, CancellationToken.None);
        await client.WriteHoldingRegistersAsync(2, 100, [44, 55, 66], CancellationToken.None);

        Assert.Equal([11, 22, 33], read);
        var targetRegisters = server.GetHoldingRegisters(2);
        Assert.Equal(44, targetRegisters[100]);
        Assert.Equal(55, targetRegisters[101]);
        Assert.Equal(66, targetRegisters[102]);
    }

    [Fact]
    public async Task UnreachableServer_ThrowsWithinConfiguredTimeout()
    {
        var port = GetFreeTcpPort();
        await using var client = new FluentModbusBridgeClient(
            new EndpointOptions
            {
                Host = "127.0.0.1",
                Port = port,
                UnitId = 1
            },
            connectTimeoutMs: 200,
            requestTimeoutMs: 200);

        var started = DateTimeOffset.UtcNow;
        await Assert.ThrowsAnyAsync<Exception>(
            () => client.ConnectAsync(CancellationToken.None));

        Assert.True(DateTimeOffset.UtcNow - started < TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Runner_BridgesTwoUnitsAndSkipsUnchangedSecondCycle()
    {
        var port = GetFreeTcpPort();
        using var server = new ModbusTcpServer();
        server.AddUnit(1);
        server.AddUnit(2);
        var sourceRegisters = server.GetHoldingRegisters(1);
        sourceRegisters[10] = 101;
        sourceRegisters[11] = 102;
        sourceRegisters[12] = 103;
        server.Start(new IPEndPoint(IPAddress.Loopback, port));

        var options = BridgeOptions.CreateDefault();
        options.Source.Port = port;
        options.Source.UnitId = 1;
        options.Target.Port = port;
        options.Target.UnitId = 2;
        options.Mapping.SourceStartAddress = 10;
        options.Mapping.OffsetAddress = 90;
        options.Mapping.RegisterCount = 3;
        options.Mapping.WriteBatchSize = 3;
        options.Runtime.RetryCount = 1;

        await using var runner = new BridgeRunner(
            options,
            endpoint => new FluentModbusBridgeClient(
                endpoint,
                options.Runtime.ConnectTimeoutMs,
                options.Runtime.RequestTimeoutMs));

        await runner.ExecuteCycleAsync(CancellationToken.None);
        await runner.ExecuteCycleAsync(CancellationToken.None);

        var targetRegisters = server.GetHoldingRegisters(2);
        Assert.Equal(101, targetRegisters[100]);
        Assert.Equal(102, targetRegisters[101]);
        Assert.Equal(103, targetRegisters[102]);
        Assert.Equal(1, runner.Status.TotalWritesSkipped);
        Assert.Equal(2, runner.Status.SuccessfulPolls);
    }

    [Fact]
    public async Task Hostname_IsResolvedBeforeConnecting()
    {
        var port = GetFreeTcpPort();
        using var server = new ModbusTcpServer();
        server.GetHoldingRegisters(0)[0] = 77;
        server.Start(new IPEndPoint(IPAddress.Loopback, port));

        await using var client = new FluentModbusBridgeClient(
            new EndpointOptions
            {
                Host = "localhost",
                Port = port,
                UnitId = 0
            },
            connectTimeoutMs: 1_000,
            requestTimeoutMs: 1_000);

        await client.ConnectAsync(CancellationToken.None);
        var values = await client.ReadHoldingRegistersAsync(0, 0, 1, CancellationToken.None);

        Assert.Equal(77, values[0]);
    }

    [Fact]
    public async Task ReadFromBlackHoleServer_TimesOutWithinRequestBudget()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        _ = Task.Run(async () =>
        {
            using var accepted = await listener.AcceptTcpClientAsync();
            await Task.Delay(TimeSpan.FromSeconds(5));
        });

        await using var client = new FluentModbusBridgeClient(
            new EndpointOptions
            {
                Host = "127.0.0.1",
                Port = port,
                UnitId = 1
            },
            connectTimeoutMs: 500,
            requestTimeoutMs: 250);
        await client.ConnectAsync(CancellationToken.None);

        var started = DateTimeOffset.UtcNow;
        await Assert.ThrowsAnyAsync<Exception>(
            () => client.ReadHoldingRegistersAsync(1, 0, 1, CancellationToken.None));

        Assert.True(DateTimeOffset.UtcNow - started < TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task PeriodicResync_RestoresTargetRegistersAfterRemoteStateLoss()
    {
        var port = GetFreeTcpPort();
        using var server = new ModbusTcpServer();
        server.AddUnit(1);
        server.AddUnit(2);
        server.GetHoldingRegisters(1)[0] = 321;
        server.Start(new IPEndPoint(IPAddress.Loopback, port));
        var timeProvider = new ManualTimeProvider(
            new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero));

        var options = BridgeOptions.CreateDefault();
        options.Source.Port = port;
        options.Source.UnitId = 1;
        options.Target.Port = port;
        options.Target.UnitId = 2;
        options.Mapping.RegisterCount = 1;
        options.Mapping.WriteBatchSize = 1;
        options.Runtime.RetryCount = 0;
        options.Runtime.FullResyncIntervalMs = 1_000;

        await using var runner = new BridgeRunner(
            options,
            endpoint => new FluentModbusBridgeClient(
                endpoint,
                options.Runtime.ConnectTimeoutMs,
                options.Runtime.RequestTimeoutMs),
            timeProvider: timeProvider);

        await runner.ExecuteCycleAsync(CancellationToken.None);
        server.GetHoldingRegisters(2)[0] = 0;
        timeProvider.Advance(TimeSpan.FromSeconds(2));
        await runner.ExecuteCycleAsync(CancellationToken.None);

        Assert.Equal(321, server.GetHoldingRegisters(2)[0]);
    }

    private static int GetFreeTcpPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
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
}
