using System.Windows.Controls;
using Zidimi.UI.Wpf.Controls.TreeView;

namespace Zidimi.UI.Wpf.Tests;

public sealed class TreeViewControlTests
{
    [Fact]
    public async Task TreeView_InitializesWithDefaultValues()
    {
        await StaTestHost.RunAsync(() =>
        {
            var treeView = new ZidimiTreeView();
            Assert.Null(treeView.BindableSelectedItem);
        });
    }

    [Fact]
    public async Task TreeView_BindableSelectedItem_UpdatesOnSelectionChanged()
    {
        await StaTestHost.RunAsync(() =>
        {
            var treeView = new ZidimiTreeView();
            var item1 = new TreeViewItem { Header = "Node 1" };
            var item2 = new TreeViewItem { Header = "Node 2" };

            treeView.Items.Add(item1);
            treeView.Items.Add(item2);

            item1.IsSelected = true;
            Assert.Same(item1, treeView.BindableSelectedItem);

            item2.IsSelected = true;
            Assert.Same(item2, treeView.BindableSelectedItem);
        });
    }

    [Fact]
    public async Task TreeView_BindableSelectedItem_CanSelectByDataContextOrItem()
    {
        await StaTestHost.RunAsync(() =>
        {
            var treeView = new ZidimiTreeView();
            var item1 = new TreeViewItem { Header = "Node 1" };
            treeView.Items.Add(item1);

            treeView.BindableSelectedItem = item1;
            Assert.True(item1.IsSelected);
        });
    }

    [Fact]
    public async Task TreeView_TemplateUsesZidimiScrollViewer()
    {
        await StaTestHost.RunAsync(() =>
        {
            var host = new System.Windows.Controls.Grid();
            host.Resources.MergedDictionaries.Add(new System.Windows.ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml", UriKind.Absolute)
            });

            var treeView = new ZidimiTreeView();
            host.Children.Add(treeView);
            treeView.ApplyTemplate();

            Assert.NotNull(treeView.Template);
            var scrollViewer = FindVisualChild<Zidimi.UI.Wpf.Controls.ScrollViewer.ZidimiScrollViewer>(treeView);
            Assert.NotNull(scrollViewer);
        });
    }

    [Fact]
    public async Task TreeView_ContainerOverride_CreatesZidimiTreeViewItem()
    {
        await StaTestHost.RunAsync(() =>
        {
            var treeView = new TestableZidimiTreeView();
            var container = treeView.ExposeGetContainerForItem();
            Assert.IsType<ZidimiTreeViewItem>(container);
        });
    }

    [Fact]
    public async Task TreeView_BindableSelectedItem_UpdatesWithZidimiTreeViewItem()
    {
        await StaTestHost.RunAsync(() =>
        {
            var treeView = new ZidimiTreeView();
            var item1 = new ZidimiTreeViewItem { Header = "Node 1" };
            treeView.Items.Add(item1);

            item1.IsSelected = true;
            Assert.Same(item1, treeView.BindableSelectedItem);
        });
    }

    private sealed class TestableZidimiTreeView : ZidimiTreeView
    {
        public System.Windows.DependencyObject ExposeGetContainerForItem() => GetContainerForItemOverride();
    }

    private static T? FindVisualChild<T>(System.Windows.DependencyObject parent) where T : System.Windows.DependencyObject
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T typedChild)
                return typedChild;

            var result = FindVisualChild<T>(child);
            if (result != null)
                return result;
        }
        return null;
    }
}
