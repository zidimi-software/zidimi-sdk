namespace Zidimi.Windows.Shell;

public interface IShellFolderPicker
{
    string? Browse(
        IntPtr ownerHandle = default,
        string title = "Select a file or folder",
        string? initialPath = null,
        bool includeFiles = true,
        bool showNewFolderButton = true);
}
