using ModbusTcpBridge.Core;

namespace ModbusTcpBridge.Core.Tests;

public sealed class BridgeOptionsStoreTests
{
    [Fact]
    public void SaveAndLoad_RoundTripsOptions()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "bridge.settings.json");
        var store = new BridgeOptionsStore(path);
        var options = BridgeOptions.CreateDefault();
        options.Source.Host = "10.0.0.10";
        options.Source.Port = 1502;
        options.Mapping.SourceStartAddress = 10;
        options.Mapping.OffsetAddress = 200;
        options.Mapping.RegisterCount = 32;
        options.Mapping.WriteOnChange = false;

        store.Save(options);
        var loaded = store.Load();

        Assert.Equal("10.0.0.10", loaded.Source.Host);
        Assert.Equal(1502, loaded.Source.Port);
        Assert.Equal(10, loaded.Mapping.SourceStartAddress);
        Assert.Equal(200, loaded.Mapping.OffsetAddress);
        Assert.Equal(32, loaded.Mapping.RegisterCount);
        Assert.False(loaded.Mapping.WriteOnChange);
    }

    [Fact]
    public void LoadOrCreate_CreatesValidDefaultFile()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "nested", "bridge.settings.json");
        var store = new BridgeOptionsStore(path);

        var options = store.LoadOrCreate();

        Assert.True(File.Exists(path));
        Assert.True(BridgeOptionsValidator.Validate(options).IsValid);
    }

    [Fact]
    public void Save_InvalidOptions_ThrowsAndDoesNotWrite()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "bridge.settings.json");
        var store = new BridgeOptionsStore(path);
        var options = BridgeOptions.CreateDefault();
        options.Mapping.RegisterCount = 125;
        options.Mapping.OffsetAddress = 65_500;

        var exception = Assert.Throws<BridgeConfigurationException>(() => store.Save(options));

        Assert.Contains("target range", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void Load_MalformedJson_ThrowsUsefulConfigurationException()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "bridge.settings.json");
        File.WriteAllText(path, "{ not json");
        var store = new BridgeOptionsStore(path);

        var exception = Assert.Throws<BridgeConfigurationException>(() => store.Load());

        Assert.Contains("bridge.settings.json", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Load_JsonWithNullSections_ThrowsConfigurationException()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "bridge.settings.json");
        File.WriteAllText(
            path,
            """
            {
              "source": null,
              "target": null,
              "mapping": null,
              "runtime": null
            }
            """);
        var store = new BridgeOptionsStore(path);

        var exception = Assert.Throws<BridgeConfigurationException>(() => store.Load());

        Assert.Contains("source", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("mapping", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Load_MissingExplicitFile_ThrowsInsteadOfCreatingDefaults()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "missing.settings.json");
        var store = new BridgeOptionsStore(path);

        var exception = Assert.Throws<BridgeConfigurationException>(() => store.Load());

        Assert.Contains("missing.settings.json", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void FileLogger_WritesStructuredEntries()
    {
        using var directory = new TemporaryDirectory();
        using (var logger = new FileBridgeLogger(directory.Path, "test", retentionDays: 2))
        {
            logger.Info("started");
            logger.Warning("degraded");
            logger.Error("failed", new InvalidOperationException("boom"));
        }

        var logFile = Assert.Single(Directory.GetFiles(directory.Path, "test-*.log"));
        var content = File.ReadAllText(logFile);
        Assert.Contains("[INFO] started", content);
        Assert.Contains("[WARN] degraded", content);
        Assert.Contains("[ERROR] failed", content);
        Assert.Contains("InvalidOperationException: boom", content);
    }

    [Fact]
    public void FileLogger_DeletesExpiredDailyFilesOnStartup()
    {
        using var directory = new TemporaryDirectory();
        var expired = Path.Combine(directory.Path, "test-20200101.log");
        File.WriteAllText(expired, "old");
        File.SetLastWriteTimeUtc(expired, DateTime.UtcNow.AddDays(-30));

        using var logger = new FileBridgeLogger(directory.Path, "test", retentionDays: 5);
        logger.Info("new");

        Assert.False(File.Exists(expired));
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "ModbusTcpBridge.Tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }
}
