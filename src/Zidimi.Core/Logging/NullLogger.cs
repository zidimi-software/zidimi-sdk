namespace Zidimi.Core.Logging;

public sealed class NullLogger : IAppLogger
{
    public static NullLogger Instance { get; } = new();

    private NullLogger()
    {
    }

    public void Log(LogLevel level, string message, Exception? exception = null, string? category = null) { }
    public void Trace(string message, string? category = null) { }
    public void Debug(string message, string? category = null) { }
    public void Info(string message, string? category = null) { }
    public void Warn(string message, Exception? exception = null, string? category = null) { }
    public void Error(string message, Exception? exception = null, string? category = null) { }
    public void Critical(string message, Exception? exception = null, string? category = null) { }
}
