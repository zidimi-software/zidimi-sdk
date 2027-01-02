using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace Zidimi.UI.WinForms.Helper;

/// <summary>
/// Generic object pool for reducing allocations in high-frequency scenarios (e.g., animations, rendering).
/// Thread-safe implementation using ConcurrentBag.
/// </summary>
/// <typeparam name="T">The type of objects to pool. Must have a parameterless constructor.</typeparam>
public sealed class ObjectPool<T> : IDisposable where T : class, new()
{
    private readonly ConcurrentBag<T> _objects = new();
    private readonly Func<T> _factory;
    private readonly Action<T>? _reset;
    private readonly int _maxSize;
    private int _count;

    /// <summary>
    /// Initializes a new instance of the <see cref="ObjectPool{T}"/> class.
    /// </summary>
    /// <param name="factory">Factory function to create new objects. Defaults to <c>new T()</c>.</param>
    /// <param name="reset">Optional action to reset object state before returning to pool.</param>
    /// <param name="maxSize">Maximum number of objects to keep in the pool. Default is 100.</param>
    public ObjectPool(Func<T>? factory = null, Action<T>? reset = null, int maxSize = 100)
    {
        _factory = factory ?? (() => new T());
        _reset = reset;
        _maxSize = maxSize > 0 ? maxSize : 100;
    }

    /// <summary>
    /// Gets an object from the pool, creating a new one if none available.
    /// </summary>
    public T Rent()
    {
        if (_objects.TryTake(out var obj))
        {
            _count--;
            return obj;
        }
        return _factory();
    }

    /// <summary>
    /// Returns an object to the pool.
    /// </summary>
    /// <param name="obj">The object to return.</param>
    public void Return(T obj)
    {
        if (obj == null) return;

        _reset?.Invoke(obj);

        if (_count < _maxSize)
        {
            _objects.Add(obj);
            _count++;
        }
        // If pool is full, let the object be garbage collected
    }

    /// <summary>
    /// Gets the current number of objects in the pool.
    /// </summary>
    public int Count => _count;

    /// <summary>
    /// Clears the pool and disposes all objects if they implement IDisposable.
    /// </summary>
    public void Clear()
    {
        while (_objects.TryTake(out var obj))
        {
            if (obj is IDisposable disposable)
            {
                disposable.Dispose();
            }
            _count--;
        }
    }

    /// <summary>
    /// Pre-warms the pool with the specified number of objects.
    /// </summary>
    public void Warmup(int count)
    {
        count = Math.Min(count, _maxSize);
        for (int i = 0; i < count; i++)
        {
            var obj = _factory();
            _objects.Add(obj);
            _count++;
        }
    }

    public void Dispose()
    {
        Clear();
    }
}

/// <summary>
/// Specialized pool for GraphicsPath objects to reduce allocations during rendering.
/// </summary>
public sealed class GraphicsPathPool : IDisposable
{
    private readonly ObjectPool<System.Drawing.Drawing2D.GraphicsPath> _pool;

    public GraphicsPathPool(int maxSize = 50)
    {
        _pool = new ObjectPool<System.Drawing.Drawing2D.GraphicsPath>(
            factory: () => new System.Drawing.Drawing2D.GraphicsPath(),
            reset: p => p.Reset(),
            maxSize: maxSize);
    }

    public System.Drawing.Drawing2D.GraphicsPath Rent() => _pool.Rent();

    public void Return(System.Drawing.Drawing2D.GraphicsPath path) => _pool.Return(path);

    public int Count => _pool.Count;

    public void Dispose() => _pool.Dispose();
}

/// <summary>
/// Specialized pool for List&lt;T&gt; objects to reduce allocations.
/// </summary>
public sealed class ListPool<T> : IDisposable
{
    private readonly ObjectPool<List<T>> _pool;

    public ListPool(int maxSize = 50)
    {
        _pool = new ObjectPool<List<T>>(
            factory: () => new List<T>(),
            reset: l => l.Clear(),
            maxSize: maxSize);
    }

    public List<T> Rent() => _pool.Rent();

    public void Return(List<T> list) => _pool.Return(list);

    public int Count => _pool.Count;

    public void Dispose() => _pool.Dispose();
}

/// <summary>
/// Specialized pool for StringBuilder objects.
/// </summary>
public sealed class StringBuilderPool : IDisposable
{
    private readonly ObjectPool<StringBuilder> _pool;

    public StringBuilderPool(int maxSize = 20)
    {
        _pool = new ObjectPool<StringBuilder>(
            factory: () => new StringBuilder(256),
            reset: sb => sb.Clear(),
            maxSize: maxSize);
    }

    public StringBuilder Rent() => _pool.Rent();

    public void Return(StringBuilder sb) => _pool.Return(sb);

    public int Count => _pool.Count;

    public void Dispose() => _pool.Dispose();
}

/// <summary>
/// High-performance bitmap cache for frequently used images.
/// </summary>
public sealed class BitmapCache : IDisposable
{
    private readonly Dictionary<string, Bitmap> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();
    private readonly int _maxSize;
    private readonly LinkedList<string> _lru = new();

    public BitmapCache(int maxSize = 100)
    {
        _maxSize = maxSize > 0 ? maxSize : 100;
    }

    /// <summary>
    /// Gets a bitmap from cache or creates it using the factory.
    /// </summary>
    public Bitmap GetOrCreate(string key, Func<Bitmap> factory)
    {
        lock (_lock)
        {
            if (_cache.TryGetValue(key, out var cached))
            {
                // Move to front (most recently used)
                _lru.Remove(key);
                _lru.AddFirst(key);
                return cached;
            }

            var bitmap = factory();

            if (_cache.Count >= _maxSize)
            {
                // Remove least recently used
                var lruNode = _lru.Last;
                if (lruNode != null)
                {
                    var lruKey = lruNode.Value;
                    _lru.RemoveLast();
                    if (_cache.TryGetValue(lruKey, out var oldBitmap))
                    {
                        oldBitmap.Dispose();
                        _cache.Remove(lruKey);
                    }
                }
            }

            _cache[key] = bitmap;
            _lru.AddFirst(key);
            return bitmap;
        }
    }

    /// <summary>
    /// Tries to get a bitmap from cache.
    /// </summary>
    public bool TryGet(string key, out Bitmap? bitmap)
    {
        lock (_lock)
        {
            if (_cache.TryGetValue(key, out bitmap))
            {
                _lru.Remove(key);
                _lru.AddFirst(key);
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Removes a bitmap from cache.
    /// </summary>
    public bool Remove(string key)
    {
        lock (_lock)
        {
            if (_cache.TryGetValue(key, out var bitmap))
            {
                bitmap.Dispose();
                _cache.Remove(key);
                _lru.Remove(key);
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Clears the cache and disposes all bitmaps.
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            foreach (var bitmap in _cache.Values)
            {
                bitmap.Dispose();
            }
            _cache.Clear();
            _lru.Clear();
        }
    }

    public int Count
    {
        get
        {
            lock (_lock) return _cache.Count;
        }
    }

    public void Dispose() => Clear();
}