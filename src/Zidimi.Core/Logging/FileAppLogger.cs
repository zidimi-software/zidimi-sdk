using System.Collections.Concurrent;
using System.Text;

namespace Zidimi.Core.Logging;

/// <summary>Thread-safe rolling file logger with asynchronous batch writing and deterministic draining on dispose.</summary>
public sealed class FileAppLogger : IAppLogger, IAsyncDisposable, IDisposable
{
    private readonly string _logDirectory;
    private readonly string _appPrefix;
    private readonly LogLevel _minLevel;
    private readonly BlockingCollection<string> _logQueue = new(new ConcurrentQueue<string>(), 10000);
    private readonly Task _workerTask;
    private int _isDisposed;

    public FileAppLogger(string logDirectory, string appPrefix = "zidimi", LogLevel minLevel = LogLevel.Information)
    {
        if (string.IsNullOrWhiteSpace(logDirectory)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(logDirectory));
        if (string.IsNullOrWhiteSpace(appPrefix)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(appPrefix));
        _logDirectory = logDirectory;
        _appPrefix = appPrefix;
        _minLevel = minLevel;
        _workerTask = Task.Run(ProcessQueueAsync);
    }

    public void Log(LogLevel level, string message, Exception? exception = null, string? category = null)
    {
        if (level < _minLevel || Volatile.Read(ref _isDisposed) != 0) return;

        var builder = new StringBuilder();
        builder.Append($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] ");
        builder.Append($"[{level.ToString().ToUpperInvariant().PadRight(5)}] ");
        if (!string.IsNullOrEmpty(category)) builder.Append($"[{category}] ");
        builder.Append(message);

        if (exception != null)
        {
            builder.AppendLine();
            builder.Append("Exception: ").Append(exception.GetType().FullName).Append(": ").AppendLine(exception.Message);
            builder.Append(exception.StackTrace);
        }

        try
        {
            _logQueue.TryAdd(builder.ToString());
        }
        catch (Exception queueException) when (queueException is InvalidOperationException or ObjectDisposedException)
        {
            // CompleteAdding/dispose can race with a producer that already passed the disposed check.
        }
    }

    public void Trace(string message, string? category = null) => Log(LogLevel.Trace, message, null, category);
    public void Debug(string message, string? category = null) => Log(LogLevel.Debug, message, null, category);
    public void Info(string message, string? category = null) => Log(LogLevel.Information, message, null, category);
    public void Warn(string message, Exception? exception = null, string? category = null) => Log(LogLevel.Warning, message, exception, category);
    public void Error(string message, Exception? exception = null, string? category = null) => Log(LogLevel.Error, message, exception, category);
    public void Critical(string message, Exception? exception = null, string? category = null) => Log(LogLevel.Critical, message, exception, category);

    private async Task ProcessQueueAsync()
    {
        var buffer = new List<string>(64);

        while (!_logQueue.IsCompleted)
        {
            if (!_logQueue.TryTake(out var entry, 200)) continue;

            buffer.Add(entry);
            while (buffer.Count < 64 && _logQueue.TryTake(out var extra)) buffer.Add(extra);
            await FlushBufferToFileAsync(buffer).ConfigureAwait(false);
            buffer.Clear();
        }

        while (_logQueue.TryTake(out var remaining)) buffer.Add(remaining);
        if (buffer.Count > 0) await FlushBufferToFileAsync(buffer).ConfigureAwait(false);
    }

    private async Task FlushBufferToFileAsync(List<string> entries)
    {
        try
        {
            Directory.CreateDirectory(_logDirectory);
            string filePath = Path.Combine(_logDirectory, $"{_appPrefix}_{DateTime.Now:yyyyMMdd}.log");
#if NETFRAMEWORK
            File.AppendAllLines(filePath, entries, Encoding.UTF8);
            await Task.CompletedTask.ConfigureAwait(false);
#else
            await File.AppendAllLinesAsync(filePath, entries, Encoding.UTF8).ConfigureAwait(false);
#endif
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException or NotSupportedException)
        {
            // Logging is best-effort; storage failures must not crash the host application.
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) != 0) return;

        _logQueue.CompleteAdding();
        try
        {
            _workerTask.GetAwaiter().GetResult();
        }
        finally
        {
            _logQueue.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) != 0) return;

        _logQueue.CompleteAdding();
        try
        {
            await _workerTask.ConfigureAwait(false);
        }
        finally
        {
            _logQueue.Dispose();
        }
    }
}
