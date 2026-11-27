using System.Text.Json;
using Zidimi.Core.Helpers;

namespace Zidimi.Core.Settings;

/// <summary>Thread-safe, JSON-backed settings store with serialized and atomic disk persistence.</summary>
public class JsonSettingsStore : ISettingsStore
{
    private readonly string _filePath;
    private readonly Dictionary<string, JsonElement> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _valuesGate = new();
    private readonly SemaphoreSlim _ioGate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public JsonSettingsStore(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(filePath));
        _filePath = filePath;
    }

    public T Get<T>(string key, T defaultValue)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(key));
        lock (_valuesGate)
        {
            if (!_values.TryGetValue(key, out var element)) return defaultValue;
            try
            {
                var value = element.Deserialize<T>(JsonOptions);
                return value ?? defaultValue;
            }
            catch (Exception exception) when (exception is JsonException or NotSupportedException)
            {
                return defaultValue;
            }
        }
    }

    public void Set<T>(string key, T value)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(key));
        lock (_valuesGate)
            _values[key] = JsonSerializer.SerializeToElement(value, JsonOptions);
    }

    public bool HasKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(key));
        lock (_valuesGate) return _values.ContainsKey(key);
    }

    public void Remove(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(key));
        lock (_valuesGate) _values.Remove(key);
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _ioGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_filePath)) return;

            try
            {
#if NETFRAMEWORK
                using var stream = new FileStream(
#else
                await using var stream = new FileStream(
#endif
                    _filePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize: 4096,
                    useAsync: true);

                var loaded = await JsonSerializer.DeserializeAsync<Dictionary<string, JsonElement>>(
                    stream,
                    JsonOptions,
                    cancellationToken).ConfigureAwait(false);

                if (loaded == null) return;

                lock (_valuesGate)
                {
                    _values.Clear();
                    foreach (var kvp in loaded)
                        _values[kvp.Key] = kvp.Value.Clone();
                }
            }
            catch (JsonException)
            {
                lock (_valuesGate) _values.Clear();
            }
        }
        finally
        {
            _ioGate.Release();
        }
    }

    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        await _ioGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Snapshot only after this save owns the I/O gate. An older queued SaveAsync call can
            // therefore never write a stale pre-gate snapshot after a newer in-memory update.
            Dictionary<string, JsonElement> snapshot;
            lock (_valuesGate)
                snapshot = _values.ToDictionary(pair => pair.Key, pair => pair.Value.Clone(), StringComparer.OrdinalIgnoreCase);

            PathHelper.EnsureDirectoryExists(_filePath);
            string tempPath = $"{_filePath}.tmp.{Guid.NewGuid():N}";

            try
            {
#if NETFRAMEWORK
                using (var stream = new FileStream(
#else
                await using (var stream = new FileStream(
#endif
                    tempPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 4096,
                    useAsync: true))
                {
                    await JsonSerializer.SerializeAsync(stream, snapshot, JsonOptions, cancellationToken).ConfigureAwait(false);
                    await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                }

#if NETFRAMEWORK
                if (File.Exists(_filePath)) File.Delete(_filePath);
                File.Move(tempPath, _filePath);
#else
                File.Move(tempPath, _filePath, overwrite: true);
#endif
            }
            finally
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }
        finally
        {
            _ioGate.Release();
        }
    }
}
