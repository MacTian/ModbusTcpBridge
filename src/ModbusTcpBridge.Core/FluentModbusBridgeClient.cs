using System.Net;
using System.Net.Sockets;
using FluentModbus;

namespace ModbusTcpBridge.Core;

public sealed class FluentModbusBridgeClient : IBridgeClient, IDisposable, IAsyncDisposable
{
    private readonly EndpointOptions _endpoint;
    private readonly int _connectTimeoutMs;
    private readonly int _requestTimeoutMs;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private ModbusTcpClient? _client;
    private TcpClient? _tcpClient;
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
            _tcpClient?.Dispose();
            _client = null;
            _tcpClient = null;

            TcpClient? tcpClient = null;
            ModbusTcpClient? client = null;
            try
            {
                using var connectTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                connectTimeout.CancelAfter(_connectTimeoutMs);
                var remoteAddress = await ResolveAddressAsync(connectTimeout.Token).ConfigureAwait(false);
                tcpClient = new TcpClient();
                client = new ModbusTcpClient
                {
                    ReadTimeout = _requestTimeoutMs,
                    WriteTimeout = _requestTimeoutMs
                };
                await tcpClient.ConnectAsync(remoteAddress, _endpoint.Port, connectTimeout.Token)
                    .ConfigureAwait(false);

                var stream = tcpClient.GetStream();
                stream.ReadTimeout = _requestTimeoutMs;
                stream.WriteTimeout = _requestTimeoutMs;
                client.Initialize(tcpClient, ModbusEndianness.LittleEndian);
                _client = client;
                _tcpClient = tcpClient;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                client?.Dispose();
                tcpClient?.Dispose();
                throw new TimeoutException(
                    $"Connection to {_endpoint.Host}:{_endpoint.Port} timed out after {_connectTimeoutMs} ms.");
            }
            catch
            {
                client?.Dispose();
                tcpClient?.Dispose();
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
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_requestTimeoutMs);
            try
            {
                var values = await client
                    .ReadHoldingRegistersAsync<ushort>(unitId, startAddress, count, timeout.Token)
                    .ConfigureAwait(false);
                return values.ToArray();
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException(
                    $"Read request timed out after {_requestTimeoutMs} ms.");
            }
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
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_requestTimeoutMs);
            try
            {
                await client
                    .WriteMultipleRegistersAsync(unitId, startAddress, values.ToArray(), timeout.Token)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException(
                    $"Write request timed out after {_requestTimeoutMs} ms.");
            }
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
            _tcpClient?.Dispose();
            _client = null;
            _tcpClient = null;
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

    private async Task<IPAddress> ResolveAddressAsync(CancellationToken cancellationToken)
    {
        if (IPAddress.TryParse(_endpoint.Host, out var address))
        {
            return address;
        }

        var addresses = await Dns.GetHostAddressesAsync(_endpoint.Host, cancellationToken)
            .ConfigureAwait(false);
        return addresses.FirstOrDefault(candidate => candidate.AddressFamily == AddressFamily.InterNetwork)
            ?? addresses.FirstOrDefault()
            ?? throw new SocketException((int)SocketError.HostNotFound);
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
