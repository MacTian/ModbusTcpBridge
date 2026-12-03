namespace ModbusTcpBridge.Core;

public interface IBridgeLogger
{
    void Info(string message);
    void Warning(string message);
    void Error(string message, Exception? exception = null);
}

public sealed class NullBridgeLogger : IBridgeLogger
{
    public static NullBridgeLogger Instance { get; } = new();

    public void Info(string message)
    {
    }

    public void Warning(string message)
    {
    }

    public void Error(string message, Exception? exception = null)
    {
    }
}
