using System.Runtime.InteropServices;

namespace Zidimi.Windows.Interop.Shell;

[Flags]
internal enum NativeShellFileOperationFlags : ushort
{
    Silent = 0x0004,
    NoConfirmation = 0x0010,
    AllowUndo = 0x0040,
    NoErrorUi = 0x0400
}

internal enum NativeShellFileOperationType
{
    Delete = 0x0003
}

[Flags]
internal enum NativeBrowseFolderFlags : uint
{
    ReturnOnlyFileSystemDirectories = 0x0001,
    EditBox = 0x0010,
    NewDialogStyle = 0x0040,
    NoNewFolderButton = 0x0200,
    BrowseIncludeFiles = 0x4000
}

internal delegate int NativeBrowseFolderCallback(IntPtr windowHandle, int message, IntPtr lParam, IntPtr data);

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct NativeShellFileOperation
{
    internal IntPtr WindowHandle;

    [MarshalAs(UnmanagedType.U4)]
    internal NativeShellFileOperationType Operation;

    [MarshalAs(UnmanagedType.LPWStr)]
    internal string Source;

    [MarshalAs(UnmanagedType.LPWStr)]
    internal string? Destination;

    internal NativeShellFileOperationFlags Flags;

    [MarshalAs(UnmanagedType.Bool)]
    internal bool AnyOperationsAborted;

    internal IntPtr NameMappings;

    [MarshalAs(UnmanagedType.LPWStr)]
    internal string? ProgressTitle;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct NativeBrowseFolderInfo
{
    internal IntPtr OwnerHandle;
    internal IntPtr RootItemIdList;
    internal IntPtr DisplayNameBuffer;

    [MarshalAs(UnmanagedType.LPWStr)]
    internal string Title;

    internal NativeBrowseFolderFlags Flags;
    internal NativeBrowseFolderCallback? Callback;
    internal IntPtr CallbackData;
    internal int ImageIndex;
}

internal static class ShellNative
{
    internal const int BrowseInitializedMessage = 1;
    internal const uint SetSelectionMessage = 0x0467;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    internal static extern int SHGetKnownFolderPath(
        ref Guid rfid,
        uint dwFlags,
        IntPtr hToken,
        out IntPtr ppszPath);

    [DllImport("ole32.dll")]
    internal static extern void CoTaskMemFree(IntPtr pv);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    internal static extern int SHFileOperation(ref NativeShellFileOperation operation);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    internal static extern IntPtr SHBrowseForFolder(ref NativeBrowseFolderInfo browseInfo);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SHGetPathFromIDList(IntPtr itemIdList, IntPtr pathBuffer);
}
