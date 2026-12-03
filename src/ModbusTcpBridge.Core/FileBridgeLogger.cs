namespace ModbusTcpBridge.Core;

public sealed class FileBridgeLogger : IBridgeLogger, IDisposable
{
    private readonly object _sync = new();
    private readonly string _directory;
    private readonly string _prefix;
    private readonly int _retentionDays;
    private DateTime _currentDate;
    private StreamWriter? _writer;

    public FileBridgeLogger(string directory, string prefix = "bridge", int retentionDays = 14)
    {
        _directory = Path.GetFullPath(directory);
        _prefix = prefix;
        _retentionDays = Math.Max(1, retentionDays);
        Directory.CreateDirectory(_directory);
        DeleteExpiredFiles(DateTimeOffset.Now);
    }

    public void Info(string message) => Write("INFO", message, null);

    public void Warning(string message) => Write("WARN", message, null);

    public void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    public void Dispose()
    {
        lock (_sync)
        {
            _writer?.Dispose();
            _writer = null;
        }
    }

    private void Write(string level, string message, Exception? exception)
    {
        lock (_sync)
        {
            try
            {
                var now = DateTimeOffset.Now;
                EnsureWriter(now);
                var text = exception is null
                    ? $"[{level}] {message}"
                    : $"[{level}] {message} | {exception}";
                _writer!.WriteLine(
                    $"{now:yyyy-MM-dd HH:mm:ss.fff zzz} {text.ReplaceLineEndings(" | ")}");
                _writer.Flush();
            }
            catch (Exception writeException) when (writeException is IOException or UnauthorizedAccessException)
            {
                _writer?.Dispose();
                _writer = null;
            }
        }
    }

    private void EnsureWriter(DateTimeOffset now)
    {
        if (_writer is not null && now.Date == _currentDate)
        {
            return;
        }

        _writer?.Dispose();
        _currentDate = now.Date;
        DeleteExpiredFiles(now);
        var path = Path.Combine(_directory, $"{_prefix}-{now:yyyyMMdd}.log");
        _writer = new StreamWriter(
            new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite),
            System.Text.Encoding.UTF8);
    }

    private void DeleteExpiredFiles(DateTimeOffset now)
    {
        var threshold = now.UtcDateTime.Date.AddDays(-_retentionDays);
        foreach (var path in Directory.EnumerateFiles(_directory, $"{_prefix}-*.log"))
        {
            if (File.GetLastWriteTimeUtc(path) < threshold)
            {
                try
                {
                    File.Delete(path);
                }
                catch (IOException)
                {
                }
            }
        }
    }
}
