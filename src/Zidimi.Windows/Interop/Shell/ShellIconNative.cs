using System.Runtime.InteropServices;

namespace Zidimi.Windows.Interop.Shell;

[Flags]
internal enum NativeShellGetFileInfoFlags : uint
{
    LargeIcon = 0x00000000,
    SmallIcon = 0x00000001,
    OpenIcon = 0x00000002,
    Pidl = 0x00000008,
    UseFileAttributes = 0x00000010,
    Icon = 0x00000100,
    DisplayName = 0x00000200,
    TypeName = 0x00000400,
    LinkOverlay = 0x00008000
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct NativeShellFileInfo
{
    internal IntPtr IconHandle;
    internal int IconIndex;
    internal uint Attributes;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
    internal string DisplayName;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
    internal string TypeName;
}

internal static class ShellIconNative
{
    internal const uint DirectoryFileAttribute = 0x00000010;

    internal const int CSIDL_DESKTOP = 0x0000;
    internal const int CSIDL_DRIVES = 0x0011;
    internal const int CSIDL_NETWORK = 0x0012;
    internal const int CSIDL_PROFILE = 0x0028;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    internal static extern IntPtr SHGetFileInfo(
        string path,
        uint fileAttributes,
        ref NativeShellFileInfo fileInfo,
        uint fileInfoSize,
        NativeShellGetFileInfoFlags flags);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    internal static extern IntPtr SHGetFileInfo(
        IntPtr pidl,
        uint fileAttributes,
        ref NativeShellFileInfo fileInfo,
        uint fileInfoSize,
        NativeShellGetFileInfoFlags flags);

    [DllImport("shell32.dll")]
    internal static extern int SHGetSpecialFolderLocation(IntPtr hwnd, int csidl, out IntPtr ppidl);

    [DllImport("shell32.dll")]
    internal static extern void ILFree(IntPtr pidl);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DestroyIcon(IntPtr iconHandle);
}
