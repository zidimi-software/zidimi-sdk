using System.Runtime.InteropServices;
using System.Text;

namespace Zidimi.Windows.Interop.Shell;

[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("000214E6-0000-0000-C000-000000000046")]
internal interface IShellFolder
{
    [PreserveSig]
    int ParseDisplayName(
        IntPtr hwnd,
        IntPtr pbc,
        [MarshalAs(UnmanagedType.LPWStr)] string pszDisplayName,
        out uint pchEaten,
        out IntPtr ppidl,
        ref uint pdwAttributes);

    [PreserveSig]
    int EnumObjects(
        IntPtr hwnd,
        int grfFlags,
        out IntPtr ppenumIDList);

    [PreserveSig]
    int BindToObject(
        IntPtr pidl,
        IntPtr pbc,
        [In] ref Guid riid,
        out IntPtr ppv);

    [PreserveSig]
    int BindToStorage(
        IntPtr pidl,
        IntPtr pbc,
        [In] ref Guid riid,
        out IntPtr ppv);

    [PreserveSig]
    int CompareIDs(
        IntPtr lParam,
        IntPtr pidl1,
        IntPtr pidl2);

    [PreserveSig]
    int CreateViewObject(
        IntPtr hwndOwner,
        [In] ref Guid riid,
        out IntPtr ppv);

    [PreserveSig]
    int GetAttributesOf(
        uint cidl,
        [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] IntPtr[] apidl,
        ref uint rgfInOut);

    [PreserveSig]
    int GetUIObjectOf(
        IntPtr hwndOwner,
        uint cidl,
        [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] IntPtr[] apidl,
        [In] ref Guid riid,
        IntPtr rgfReserved,
        out IntPtr ppv);

    [PreserveSig]
    int GetDisplayNameOf(
        IntPtr pidl,
        uint uFlags,
        out IntPtr pName);

    [PreserveSig]
    int SetNameOf(
        IntPtr hwnd,
        IntPtr pidl,
        [MarshalAs(UnmanagedType.LPWStr)] string pszName,
        uint uFlags,
        out IntPtr ppidlOut);
}

[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("000214e4-0000-0000-c000-000000000046")]
internal interface IContextMenu
{
    [PreserveSig]
    int QueryContextMenu(
        IntPtr hmenu,
        uint indexMenu,
        uint idCmdFirst,
        uint idCmdLast,
        uint uFlags);

    [PreserveSig]
    int InvokeCommand(
        ref CMINVOKECOMMANDINFOEX pici);

    [PreserveSig]
    int GetCommandString(
        UIntPtr idcmd,
        uint uflags,
        IntPtr reserved,
        [MarshalAs(UnmanagedType.LPStr)] StringBuilder commandstring,
        int cch);
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct CMINVOKECOMMANDINFOEX
{
    internal int cbSize;
    internal int fMask;
    internal IntPtr hwnd;
    internal IntPtr lpVerb;
    [MarshalAs(UnmanagedType.LPStr)]
    internal string? lpParameters;
    [MarshalAs(UnmanagedType.LPStr)]
    internal string? lpDirectory;
    internal int nShow;
    internal int dwHotKey;
    internal IntPtr hIcon;
    [MarshalAs(UnmanagedType.LPStr)]
    internal string? lpTitle;
    internal IntPtr lpVerbW;
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string? lpParametersW;
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string? lpDirectoryW;
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string? lpTitleW;
    internal POINT ptInvoke;
}

[StructLayout(LayoutKind.Sequential)]
internal struct POINT
{
    internal int X;
    internal int Y;
}

internal static class ShellContextMenuNative
{
    internal static readonly Guid IID_IContextMenu = new("000214e4-0000-0000-c000-000000000046");
    internal static readonly Guid IID_IShellFolder = new("000214E6-0000-0000-C000-000000000046");

    internal const uint CMF_NORMAL = 0x00000000;
    internal const uint CMF_EXPLORE = 0x00000004;

    internal const uint TPM_LEFTALIGN = 0x0000;
    internal const uint TPM_RETURNCMD = 0x0100;
    internal const uint TPM_RIGHTBUTTON = 0x0002;

    internal const int SW_SHOWNORMAL = 1;

    [DllImport("shell32.dll")]
    internal static extern int SHGetDesktopFolder(out IShellFolder ppshf);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    internal static extern int SHParseDisplayName(
        [MarshalAs(UnmanagedType.LPWStr)] string pszName,
        IntPtr pbc,
        out IntPtr ppidl,
        uint sfgaoIn,
        out uint psfgaoOut);

    [DllImport("shell32.dll")]
    internal static extern IntPtr ILFindLastID(IntPtr pidl);

    [DllImport("shell32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ILRemoveLastID(IntPtr pidl);

    [DllImport("shell32.dll")]
    internal static extern IntPtr ILClone(IntPtr pidl);

    [DllImport("shell32.dll")]
    internal static extern void ILFree(IntPtr pidl);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint TrackPopupMenuEx(
        IntPtr hMenu,
        uint uFlags,
        int x,
        int y,
        IntPtr hWnd,
        IntPtr lpTPMParams);
}
