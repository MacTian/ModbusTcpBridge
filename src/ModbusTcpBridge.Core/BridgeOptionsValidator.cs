namespace ModbusTcpBridge.Core;

public sealed record ValidationResult(IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

public static class BridgeOptionsValidator
{
    public const int MaximumRegisterReadCount = 125;
    public const int MaximumRegisterWriteCount = 123;
    public const int MinimumPollIntervalMs = 50;
    public const int MaximumPollIntervalMs = 3_600_000;
    public const int MinimumTimeoutMs = 100;
    public const int MaximumTimeoutMs = 120_000;

    public static ValidationResult Validate(BridgeOptions? options)
    {
        var errors = new List<string>();

        if (options is null)
        {
            errors.Add("Options are required.");
            return new ValidationResult(errors);
        }

        if (options.Source is null)
        {
            errors.Add("Source endpoint options are required.");
        }
        else
        {
            ValidateEndpoint("source", options.Source, errors);
        }

        if (options.Target is null)
        {
            errors.Add("Target endpoint options are required.");
        }
        else
        {
            ValidateEndpoint("target", options.Target, errors);
        }

        var mapping = options.Mapping;
        if (mapping is null)
        {
            errors.Add("Mapping options are required.");
        }
        else
        {
            if (mapping.RegisterCount is < 1 or > MaximumRegisterReadCount)
            {
                errors.Add($"Register count must be between 1 and {MaximumRegisterReadCount}.");
            }

            if (mapping.WriteBatchSize is < 1 or > MaximumRegisterWriteCount)
            {
                errors.Add($"Write batch size must be between 1 and {MaximumRegisterWriteCount}.");
            }

            var sourceEnd = (int)mapping.SourceStartAddress + mapping.RegisterCount;
            if (sourceEnd > 65_536)
            {
                errors.Add("The source range exceeds Modbus address 65535.");
            }

            var targetStart = (int)mapping.SourceStartAddress + mapping.OffsetAddress;
            if (targetStart > ushort.MaxValue)
            {
                errors.Add("Source start address plus offset exceeds Modbus address 65535.");
            }
            else if (targetStart + mapping.RegisterCount > 65_536)
            {
                errors.Add("The target range exceeds Modbus address 65535.");
            }
        }

        var runtime = options.Runtime;
        if (runtime is null)
        {
            errors.Add("Runtime options are required.");
        }
        else
        {
            if (runtime.PollIntervalMs is < MinimumPollIntervalMs or > MaximumPollIntervalMs)
            {
                errors.Add($"Poll interval must be between {MinimumPollIntervalMs} and {MaximumPollIntervalMs} ms.");
            }

            ValidateTimeout("connect timeout", runtime.ConnectTimeoutMs, errors);
            ValidateTimeout("request timeout", runtime.RequestTimeoutMs, errors);

            if (runtime.RetryCount is < 0 or > 10)
            {
                errors.Add("Retry count must be between 0 and 10.");
            }

            if (runtime.RetryBackoffMs is < 0 or > 60_000)
            {
                errors.Add("Retry backoff must be between 0 and 60000 ms.");
            }

            if (runtime.LogRetentionDays is < 1 or > 365)
            {
                errors.Add("Log retention must be between 1 and 365 days.");
            }

            if (runtime.FullResyncIntervalMs is < 1_000 or > 3_600_000)
            {
                errors.Add("Full resync interval must be between 1000 and 3600000 ms.");
            }
        }

        return new ValidationResult(errors);
    }

    private static void ValidateEndpoint(string name, EndpointOptions endpoint, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(endpoint.Host))
        {
            errors.Add($"The {name} host is required.");
        }

        if (endpoint.Port is < 1 or > 65_535)
        {
            errors.Add($"The {name} port must be between 1 and 65535.");
        }

        if (endpoint.UnitId is < 0 or > byte.MaxValue)
        {
            errors.Add($"The {name} unit ID must be between 0 and 255.");
        }
    }

    private static void ValidateTimeout(string name, int value, List<string> errors)
    {
        if (value is < MinimumTimeoutMs or > MaximumTimeoutMs)
        {
            errors.Add($"The {name} must be between {MinimumTimeoutMs} and {MaximumTimeoutMs} ms.");
        }
    }
}
