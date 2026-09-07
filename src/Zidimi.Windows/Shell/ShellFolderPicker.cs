using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Shell;
using Zidimi.Windows.Interop.Windowing;

namespace Zidimi.Windows.Shell;

/// <summary>
/// Legacy Windows shell picker used as a native fallback for WPF browser dialogs.
/// </summary>
public sealed class ShellFolderPicker : IShellFolderPicker
{
    private const int PathBufferCharacters = 32768;

    public string? Browse(
        IntPtr ownerHandle = default,
        string title = "Select a file or folder",
        string? initialPath = null,
        bool includeFiles = true,
        bool showNewFolderButton = true)
    {
        var flags =
            NativeBrowseFolderFlags.NewDialogStyle
            | NativeBrowseFolderFlags.EditBox;

        if (includeFiles)
        {
            flags |= NativeBrowseFolderFlags.BrowseIncludeFiles;
        }

        if (!showNewFolderButton)
        {
            flags |= NativeBrowseFolderFlags.NoNewFolderButton;
        }

        var pathBuffer = Marshal.AllocHGlobal(
            PathBufferCharacters * sizeof(char));

        var displayNameBuffer = Marshal.AllocHGlobal(
            PathBufferCharacters * sizeof(char));

        var initialPathPointer = !string.IsNullOrWhiteSpace(initialPath)
            ? Marshal.StringToHGlobalUni(initialPath)
            : IntPtr.Zero;

        try
        {
            var browseInfo = new NativeBrowseFolderInfo
            {
                OwnerHandle = ownerHandle,
                Title = title,
                Flags = flags,
                DisplayNameBuffer = displayNameBuffer,
                Callback = initialPathPointer == IntPtr.Zero
                    ? null
                    : (windowHandle, message, _, _) =>
                    {
                        if (message == ShellNative.BrowseInitializedMessage)
                        {
                            WindowNative.SendMessage(
                                windowHandle,
                                ShellNative.SetSelectionMessage,
                                new IntPtr(1),
                                initialPathPointer);
                        }

                        return 0;
                    }
            };

            var itemIdList = ShellNative.SHBrowseForFolder(ref browseInfo);

            if (itemIdList == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                if (ShellNative.SHGetPathFromIDList(
                    itemIdList,
                    pathBuffer))
                {
                    return Marshal.PtrToStringUni(pathBuffer);
                }

                return Marshal.PtrToStringUni(displayNameBuffer);
            }
            finally
            {
                Marshal.FreeCoTaskMem(itemIdList);
            }
        }
        finally
        {
            if (initialPathPointer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(initialPathPointer);
            }

            Marshal.FreeHGlobal(pathBuffer);
            Marshal.FreeHGlobal(displayNameBuffer);
        }
    }
}
