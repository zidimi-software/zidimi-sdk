using System.IO;
using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Shell;

namespace Zidimi.Windows.Shell;

public static class ShellContextMenu
{
    public static bool ShowForPath(string path, int screenX, int screenY, IntPtr hwndOwner)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        if (!File.Exists(path) && !Directory.Exists(path)) return false;

        IntPtr pidl = IntPtr.Zero;
        IntPtr parentPidl = IntPtr.Zero;
        IntPtr parentFolderPtr = IntPtr.Zero;
        IntPtr contextMenuPtr = IntPtr.Zero;
        IntPtr hMenu = IntPtr.Zero;

        try
        {
            int hr = ShellContextMenuNative.SHGetDesktopFolder(out var desktopFolder);
            if (hr != 0 || desktopFolder == null) return false;

            hr = ShellContextMenuNative.SHParseDisplayName(path, IntPtr.Zero, out pidl, 0, out _);
            if (hr != 0 || pidl == IntPtr.Zero) return false;

            var childPidl = ShellContextMenuNative.ILFindLastID(pidl);
            parentPidl = ShellContextMenuNative.ILClone(pidl);
            ShellContextMenuNative.ILRemoveLastID(parentPidl);

            var iidShellFolder = ShellContextMenuNative.IID_IShellFolder;
            hr = desktopFolder.BindToObject(parentPidl, IntPtr.Zero, ref iidShellFolder, out parentFolderPtr);
            if (hr != 0 || parentFolderPtr == IntPtr.Zero) return false;

            var parentFolder = (IShellFolder)Marshal.GetObjectForIUnknown(parentFolderPtr);

            var iidContextMenu = ShellContextMenuNative.IID_IContextMenu;
            hr = parentFolder.GetUIObjectOf(
                hwndOwner,
                1,
                [childPidl],
                ref iidContextMenu,
                IntPtr.Zero,
                out contextMenuPtr);

            if (hr != 0 || contextMenuPtr == IntPtr.Zero) return false;

            var contextMenu = (IContextMenu)Marshal.GetObjectForIUnknown(contextMenuPtr);

            hMenu = ShellContextMenuNative.CreatePopupMenu();
            if (hMenu == IntPtr.Zero) return false;

            contextMenu.QueryContextMenu(
                hMenu,
                0,
                1,
                0x7FFF,
                ShellContextMenuNative.CMF_NORMAL | ShellContextMenuNative.CMF_EXPLORE);

            uint selectedCmd = ShellContextMenuNative.TrackPopupMenuEx(
                hMenu,
                ShellContextMenuNative.TPM_LEFTALIGN | ShellContextMenuNative.TPM_RETURNCMD | ShellContextMenuNative.TPM_RIGHTBUTTON,
                screenX,
                screenY,
                hwndOwner,
                IntPtr.Zero);

            if (selectedCmd > 0)
            {
                var invokeInfo = new CMINVOKECOMMANDINFOEX
                {
                    cbSize = Marshal.SizeOf<CMINVOKECOMMANDINFOEX>(),
                    hwnd = hwndOwner,
                    lpVerb = (IntPtr)(selectedCmd - 1),
                    nShow = ShellContextMenuNative.SW_SHOWNORMAL
                };

                contextMenu.InvokeCommand(ref invokeInfo);
                return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (hMenu != IntPtr.Zero) ShellContextMenuNative.DestroyMenu(hMenu);
            if (contextMenuPtr != IntPtr.Zero) Marshal.Release(contextMenuPtr);
            if (parentFolderPtr != IntPtr.Zero) Marshal.Release(parentFolderPtr);
            if (parentPidl != IntPtr.Zero) ShellContextMenuNative.ILFree(parentPidl);
            if (pidl != IntPtr.Zero) ShellContextMenuNative.ILFree(pidl);
        }
    }
}
