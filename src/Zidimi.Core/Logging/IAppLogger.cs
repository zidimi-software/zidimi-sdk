namespace Zidimi.Core.Logging;

public interface IAppLogger
{
    void Log(LogLevel level, string message, Exception? exception = null, string? category = null);
    void Trace(string message, string? category = null);
    void Debug(string message, string? category = null);
    void Info(string message, string? category = null);
    void Warn(string message, Exception? exception = null, string? category = null);
    void Error(string message, Exception? exception = null, string? category = null);
    void Critical(string message, Exception? exception = null, string? category = null);
}
