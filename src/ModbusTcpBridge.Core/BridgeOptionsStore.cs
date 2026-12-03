using System.Text.Json;

namespace ModbusTcpBridge.Core;

public sealed class BridgeOptionsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true
    };

    private readonly string _path;

    public BridgeOptionsStore(string path)
    {
        _path = Path.GetFullPath(path);
    }

    public string FilePath => _path;

    public BridgeOptions Load()
    {
        string json;
        try
        {
            json = File.ReadAllText(_path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new BridgeConfigurationException($"Unable to read configuration '{_path}'.", exception);
        }

        BridgeOptions? options;
        try
        {
            options = JsonSerializer.Deserialize<BridgeOptions>(json, SerializerOptions);
        }
        catch (JsonException exception)
        {
            throw new BridgeConfigurationException(
                $"Configuration '{_path}' is not valid JSON: {exception.Message}",
                exception);
        }

        var validation = BridgeOptionsValidator.Validate(options);
        if (!validation.IsValid || options is null)
        {
            throw new BridgeConfigurationException(
                $"Configuration '{_path}' is invalid: {string.Join(" ", validation.Errors)}");
        }

        return options;
    }

    public BridgeOptions LoadOrCreate()
    {
        if (File.Exists(_path))
        {
            return Load();
        }

        var options = BridgeOptions.CreateDefault();
        Save(options);
        return options;
    }

    public void Save(BridgeOptions options)
    {
        var validation = BridgeOptionsValidator.Validate(options);
        if (!validation.IsValid)
        {
            throw new BridgeConfigurationException(
                $"Configuration is invalid: {string.Join(" ", validation.Errors)}");
        }

        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporaryPath = $"{_path}.{Guid.NewGuid():N}.tmp";
        try
        {
            var json = JsonSerializer.Serialize(options, SerializerOptions);
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new BridgeConfigurationException($"Unable to save configuration '{_path}'.", exception);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}

public sealed class BridgeConfigurationException : Exception
{
    public BridgeConfigurationException(string message)
        : base(message)
    {
    }

    public BridgeConfigurationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
