using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Shell;

namespace Zidimi.Windows.Shell;

/// <summary>
/// Retrieves native file, folder, drive, and extension icons from the Windows Shell.
/// </summary>
public sealed class ShellIconProvider : IShellIconProvider
{
    public ShellIconHandle? GetIcon(string path, bool large = false, bool openFolder = false)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(path));

        var fileInfo = new NativeShellFileInfo();
        var flags = NativeShellGetFileInfoFlags.Icon
                    | (large
                        ? NativeShellGetFileInfoFlags.LargeIcon
                        : NativeShellGetFileInfoFlags.SmallIcon);

        if (openFolder)
        {
            flags |= NativeShellGetFileInfoFlags.OpenIcon;
        }

        if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            flags |= NativeShellGetFileInfoFlags.LinkOverlay;
        }

        uint fileAttributes = 0;
        bool isDriveRoot = IsDriveRoot(path);

        if (!File.Exists(path))
        {
            if (isDriveRoot)
            {
                // Drive roots (e.g. C:\, D:\) should not be marked as DirectoryFileAttribute
                // so Windows Shell extracts the volume drive icon instead of a generic folder icon.
                fileAttributes = 0;
            }
            else if (Directory.Exists(path))
            {
                fileAttributes = ShellIconNative.DirectoryFileAttribute;
            }
            else
            {
                // Path does not exist physically (or is inaccessible offline)
                fileAttributes = ShellIconNative.DirectoryFileAttribute;
                flags |= NativeShellGetFileInfoFlags.UseFileAttributes;
            }
        }

        var result = ShellIconNative.SHGetFileInfo(
            path,
            fileAttributes,
            ref fileInfo,
            (uint)Marshal.SizeOf<NativeShellFileInfo>(),
            flags);

        if (result == IntPtr.Zero || fileInfo.IconHandle == IntPtr.Zero)
        {
            return null;
        }

        return new ShellIconHandle(fileInfo.IconHandle);
    }

    public ShellIconHandle? GetSpecialFolderIcon(SpecialShellFolder folder, bool large = false)
    {
        IntPtr pidl = IntPtr.Zero;

        if (folder == SpecialShellFolder.Libraries)
        {
            int parseHr = ShellContextMenuNative.SHParseDisplayName(
                "shell:::{031E4825-7B94-4dc3-B131-E946B44C8DD5}",
                IntPtr.Zero,
                out pidl,
                0,
                out _);

            if (parseHr != 0 || pidl == IntPtr.Zero)
            {
                var libPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    @"Microsoft\Windows\Libraries");
                if (Directory.Exists(libPath))
                    return GetIcon(libPath, large);

                return GetSpecialFolderIcon(SpecialShellFolder.UserProfile, large);
            }
        }
        else
        {
            int csidl = folder switch
            {
                SpecialShellFolder.Desktop => ShellIconNative.CSIDL_DESKTOP,
                SpecialShellFolder.ThisPC => ShellIconNative.CSIDL_DRIVES,
                SpecialShellFolder.Network => ShellIconNative.CSIDL_NETWORK,
                SpecialShellFolder.UserProfile => ShellIconNative.CSIDL_PROFILE,
                _ => ShellIconNative.CSIDL_DESKTOP
            };

            int hr = ShellIconNative.SHGetSpecialFolderLocation(IntPtr.Zero, csidl, out pidl);
            if (hr != 0 || pidl == IntPtr.Zero)
            {
                return null;
            }
        }

        try
        {
            var fileInfo = new NativeShellFileInfo();
            var flags = NativeShellGetFileInfoFlags.Icon
                        | NativeShellGetFileInfoFlags.Pidl
                        | (large
                            ? NativeShellGetFileInfoFlags.LargeIcon
                            : NativeShellGetFileInfoFlags.SmallIcon);

            var result = ShellIconNative.SHGetFileInfo(
                pidl,
                0,
                ref fileInfo,
                (uint)Marshal.SizeOf<NativeShellFileInfo>(),
                flags);

            if (result == IntPtr.Zero || fileInfo.IconHandle == IntPtr.Zero)
            {
                return null;
            }

            return new ShellIconHandle(fileInfo.IconHandle);
        }
        finally
        {
            ShellIconNative.ILFree(pidl);
        }
    }

    private static bool IsDriveRoot(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        var trimmed = path.Trim();
        if (trimmed.Length == 2 && trimmed[1] == ':') return true;
        if (trimmed.Length == 3 && trimmed[1] == ':' && (trimmed[2] == '\\' || trimmed[2] == '/')) return true;
        return string.Equals(Path.GetPathRoot(trimmed), trimmed, StringComparison.OrdinalIgnoreCase);
    }
}

