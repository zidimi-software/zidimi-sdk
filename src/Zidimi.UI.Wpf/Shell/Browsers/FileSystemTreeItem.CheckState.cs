using System.IO;
using System.Windows.Media;
using System.Windows.Threading;
using Zidimi.UI.Wpf.Shell.Icons;
using Zidimi.UI.Wpf.Shell.Localization;
using Zidimi.Windows.Network;
using Zidimi.Windows.Shell;

namespace Zidimi.UI.Wpf.Shell.Browsers;

public partial class FileSystemTreeItem
{
    public void SetIsChecked(bool? value, bool updateChildren, bool updateParent)
    {
        if (_isChecked == value) return;

        _isChecked = value;
        OnPropertyChanged(nameof(IsChecked));

        if (updateChildren && value.HasValue)
        {
            if (!_isLoaded && (ItemType is FileSystemItemType.ThisPC or FileSystemItemType.Libraries))
            {
                _ = LoadAndCheckChildrenAsync(value.Value);
            }
            else
            {
                foreach (var child in GetCheckableChildren())
                    child.SetIsChecked(value, updateChildren: true, updateParent: false);
            }
        }

        if (updateParent)
            Parent?.VerifyCheckState();

        CheckChanged?.Invoke(this, EventArgs.Empty);
    }
    private async Task LoadAndCheckChildrenAsync(bool checkValue)
    {
        await LoadChildrenAsync();
        foreach (var child in GetCheckableChildren())
            child.SetIsChecked(checkValue, updateChildren: true, updateParent: false);
        CheckChanged?.Invoke(this, EventArgs.Empty);
    }

    internal void VerifyCheckState()
    {
        int checkedCount = 0;
        int uncheckedCount = 0;
        int realCount = 0;

        foreach (var child in GetCheckableChildren())
        {
            realCount++;
            if (child.IsChecked == true) checkedCount++;
            else if (child.IsChecked == false) uncheckedCount++;
        }

        if (realCount == 0) return;

        bool? newState = checkedCount == realCount
            ? true
            : uncheckedCount == realCount
                ? false
                : null;

        if (newState == _isChecked) return;

        _isChecked = newState;
        OnPropertyChanged(nameof(IsChecked));
        Parent?.VerifyCheckState();
        CheckChanged?.Invoke(this, EventArgs.Empty);
    }

    private IEnumerable<FileSystemTreeItem> GetCheckableChildren()
    {
        foreach (var child in Children)
        {
            if (CanInheritCheckedState(child))
                yield return child;
        }
    }


    private bool CanInheritCheckedState(FileSystemTreeItem child)
        => !ReferenceEquals(child, _dummyChild) &&
           (ItemType != FileSystemItemType.Desktop ||
            child.ItemType is not (FileSystemItemType.ThisPC or FileSystemItemType.Network or FileSystemItemType.Libraries));

    private void ForwardChildCheckChanged(object? sender, EventArgs e)
        => CheckChanged?.Invoke(sender, e);
}
