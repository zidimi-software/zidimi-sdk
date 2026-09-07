namespace Zidimi.Windows.Shell;

public enum SpecialShellFolder
{
    Desktop,
    ThisPC,
    Network,
    UserProfile,
    Libraries
}

public interface IShellIconProvider
{
    ShellIconHandle? GetIcon(string path, bool large = false, bool openFolder = false);
    ShellIconHandle? GetSpecialFolderIcon(SpecialShellFolder folder, bool large = false);
}
