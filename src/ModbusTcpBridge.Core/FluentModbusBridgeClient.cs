using FluentModbus;

namespace ModbusTcpBridge.Core;

public sealed class FluentModbusBridgeClient : IBridgeClient, IDisposable, IAsyncDisposable
{
    private readonly EndpointOptions _endpoint;
    private readonly int _connectTimeoutMs;
    private readonly int _requestTimeoutMs;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private ModbusTcpClient? _client;
    private bool _disposed;

    public FluentModbusBridgeClient(
        EndpointOptions endpoint,
        int connectTimeoutMs,
        int requestTimeoutMs)
    {
        _endpoint = endpoint.Clone();
        _connectTimeoutMs = connectTimeoutMs;
        _requestTimeoutMs = requestTimeoutMs;
    }

    public bool IsConnected => _client?.IsConnected == true;

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_client?.IsConnected == true)
            {
                return;
            }

            _client?.Dispose();
            var client = new ModbusTcpClient
            {
                ConnectTimeout = _connectTimeoutMs,
                ReadTimeout = _requestTimeoutMs,
                WriteTimeout = _requestTimeoutMs
            };

            var endpoint = FormatEndpoint(_endpoint);
            try
            {
                await Task.Run(() => client.Connect(endpoint), cancellationToken)
                    .WaitAsync(cancellationToken)
                    .ConfigureAwait(false);
                _client = client;
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<ushort[]> ReadHoldingRegistersAsync(
        byte unitId,
        ushort startAddress,
        ushort count,
        CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var client = GetConnectedClient();
            var values = await client
                .ReadHoldingRegistersAsync<ushort>(unitId, startAddress, count, cancellationToken)
                .ConfigureAwait(false);
            return values.ToArray();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task WriteHoldingRegistersAsync(
        byte unitId,
        ushort startAddress,
        IReadOnlyList<ushort> values,
        CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        if (values.Count == 0)
        {
            throw new ArgumentException("At least one register value is required.", nameof(values));
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var client = GetConnectedClient();
            await client
                .WriteMultipleRegistersAsync(unitId, startAddress, values.ToArray(), cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Disconnect()
    {
        if (_disposed)
        {
            return;
        }

        _gate.Wait();
        try
        {
            _client?.Dispose();
            _client = null;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Disconnect();
        _disposed = true;
        _gate.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }

    private ModbusTcpClient GetConnectedClient()
    {
        return _client is { IsConnected: true }
            ? _client
            : throw new InvalidOperationException("The Modbus client is not connected.");
    }

    private static string FormatEndpoint(EndpointOptions endpoint)
    {
        return endpoint.Host.Contains(':', StringComparison.Ordinal)
            ? $"[{endpoint.Host}]:{endpoint.Port}"
            : $"{endpoint.Host}:{endpoint.Port}";
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
