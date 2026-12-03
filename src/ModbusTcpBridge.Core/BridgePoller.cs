namespace ModbusTcpBridge.Core;

public sealed class BridgePoller
{
    private readonly IBridgeClient _source;
    private readonly IBridgeClient _target;
    private readonly BridgeOptions _options;
    private ushort[]? _lastWrittenValues;

    public BridgePoller(IBridgeClient source, IBridgeClient target, BridgeOptions options)
    {
        var validation = BridgeOptionsValidator.Validate(options);
        if (!validation.IsValid)
        {
            throw new ArgumentException(string.Join(Environment.NewLine, validation.Errors), nameof(options));
        }

        _source = source;
        _target = target;
        _options = options.Clone();
    }

    public async Task<BridgeCycleResult> ExecuteCycleAsync(CancellationToken cancellationToken)
    {
        var mapping = _options.Mapping;
        var values = await _source.ReadHoldingRegistersAsync(
            (byte)_options.Source.UnitId,
            mapping.SourceStartAddress,
            (ushort)mapping.RegisterCount,
            cancellationToken).ConfigureAwait(false);

        if (values.Length != mapping.RegisterCount)
        {
            throw new InvalidOperationException(
                $"Source returned {values.Length} registers; expected {mapping.RegisterCount}.");
        }

        var targetStart = mapping.TargetStartAddress;
        if (mapping.WriteOnChange && _lastWrittenValues is not null &&
            values.AsSpan().SequenceEqual(_lastWrittenValues))
        {
            return new BridgeCycleResult(
                values.Length,
                0,
                WroteTarget: false,
                WriteSkipped: true,
                targetStart);
        }

        var batchesWritten = 0;
        for (var offset = 0; offset < values.Length; offset += mapping.WriteBatchSize)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var count = Math.Min(mapping.WriteBatchSize, values.Length - offset);
            var batch = values.AsSpan(offset, count).ToArray();
            await _target.WriteHoldingRegistersAsync(
                (byte)_options.Target.UnitId,
                (ushort)(targetStart + offset),
                batch,
                cancellationToken).ConfigureAwait(false);

            batchesWritten++;
        }

        _lastWrittenValues = values.ToArray();
        return new BridgeCycleResult(
            values.Length,
            batchesWritten,
            WroteTarget: true,
            WriteSkipped: false,
            targetStart);
    }

    public void ResetWriteCache()
    {
        _lastWrittenValues = null;
    }
}
