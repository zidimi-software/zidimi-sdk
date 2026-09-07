using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Zidimi.Windows.Shell;

namespace Zidimi.UI.Wpf.Shell.Icons;

/// <summary>
/// Converts Windows Shell icon handles into immutable WPF bitmap sources.
/// A small bounded cache prevents repeated Shell/COM work while keeping the UI memory footprint predictable.
/// Native handle ownership remains inside Zidimi.Windows.
/// </summary>
public static class ShellIconExtractor
{
    private const int MaxCacheEntries = 768;
    private static readonly IShellIconProvider IconProvider = WindowsServices.ShellIcons;
    private static readonly ConcurrentDictionary<string, Lazy<BitmapSource?>> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentQueue<string> CacheOrder = new();

    public static BitmapSource? ExtractIcon(string path, bool large = false, bool openFolder = false)
        => ExtractIcon(IconProvider, path, large, openFolder);

    internal static BitmapSource? ExtractIcon(IShellIconProvider provider, string path, bool large = false, bool openFolder = false)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        if (!ReferenceEquals(provider, IconProvider))
            return ExtractIconUncached(provider, path, large, openFolder);

        var key = $"P|{path}|{large}|{openFolder}";
        var lazy = Cache.GetOrAdd(key, _ =>
        {
            CacheOrder.Enqueue(key);
            return new Lazy<BitmapSource?>(
                () => ExtractIconUncached(provider, path, large, openFolder),
                LazyThreadSafetyMode.ExecutionAndPublication);
        });

        var result = lazy.Value;
        TrimCacheIfNeeded();
        return result;
    }

    public static BitmapSource? ExtractSpecialFolderIcon(SpecialShellFolder folder, bool large = false)
        => ExtractSpecialFolderIcon(IconProvider, folder, large);

    internal static BitmapSource? ExtractSpecialFolderIcon(IShellIconProvider provider, SpecialShellFolder folder, bool large = false)
    {
        if (!ReferenceEquals(provider, IconProvider))
            return ExtractSpecialFolderIconUncached(provider, folder, large);

        var key = $"S|{folder}|{large}";
        var lazy = Cache.GetOrAdd(key, _ =>
        {
            CacheOrder.Enqueue(key);
            return new Lazy<BitmapSource?>(
                () => ExtractSpecialFolderIconUncached(provider, folder, large),
                LazyThreadSafetyMode.ExecutionAndPublication);
        });

        var result = lazy.Value;
        TrimCacheIfNeeded();
        return result;
    }

    internal static void ClearCache()
    {
        Cache.Clear();
        while (CacheOrder.TryDequeue(out _)) { }
    }

    private static BitmapSource? ExtractIconUncached(IShellIconProvider provider, string path, bool large, bool openFolder)
    {
        try
        {
            using var iconHandle = provider.GetIcon(path, large, openFolder);
            if (iconHandle is null || iconHandle.IsInvalid)
                return null;

            var source = Imaging.CreateBitmapSourceFromHIcon(
                iconHandle.DangerousGetHandle(),
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        catch (Exception exception) when (
            exception is ArgumentException
                or InvalidOperationException
                or System.ComponentModel.Win32Exception
                or System.Runtime.InteropServices.ExternalException)
        {
            return null;
        }
    }

    private static BitmapSource? ExtractSpecialFolderIconUncached(IShellIconProvider provider, SpecialShellFolder folder, bool large)
    {
        try
        {
            using var iconHandle = provider.GetSpecialFolderIcon(folder, large);
            if (iconHandle is null || iconHandle.IsInvalid)
                return null;

            var source = Imaging.CreateBitmapSourceFromHIcon(
                iconHandle.DangerousGetHandle(),
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        catch (Exception exception) when (
            exception is ArgumentException
                or InvalidOperationException
                or System.ComponentModel.Win32Exception
                or System.Runtime.InteropServices.ExternalException)
        {
            return null;
        }
    }

    private static void TrimCacheIfNeeded()
    {
        if (Cache.Count <= MaxCacheEntries)
            return;

        while (Cache.Count > MaxCacheEntries && CacheOrder.TryDequeue(out var key))
            Cache.TryRemove(key, out _);
    }
}
