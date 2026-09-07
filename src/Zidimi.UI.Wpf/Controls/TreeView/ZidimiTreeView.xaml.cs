using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.TreeView;

/// <summary>
/// Modern Fluent TreeView with customized chevron toggles, rounded selection, virtualization support,
/// and two-way bindable selected item for MVVM architectures.
/// </summary>
public class ZidimiTreeView : System.Windows.Controls.TreeView
{
    public static readonly DependencyProperty BindableSelectedItemProperty =
        DependencyProperty.Register(
            nameof(BindableSelectedItem),
            typeof(object),
            typeof(ZidimiTreeView),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnBindableSelectedItemChanged));

    private bool _isSyncingSelection;

    public object? BindableSelectedItem
    {
        get => GetValue(BindableSelectedItemProperty);
        set => SetValue(BindableSelectedItemProperty, value);
    }

    static ZidimiTreeView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiTreeView), new FrameworkPropertyMetadata(typeof(ZidimiTreeView)));
    }

    protected override void OnSelectedItemChanged(RoutedPropertyChangedEventArgs<object> e)
    {
        base.OnSelectedItemChanged(e);
        if (!_isSyncingSelection)
        {
            _isSyncingSelection = true;
            try
            {
                BindableSelectedItem = e.NewValue;
            }
            finally
            {
                _isSyncingSelection = false;
            }
        }
    }

    private static void OnBindableSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiTreeView treeView && !treeView._isSyncingSelection)
        {
            treeView._isSyncingSelection = true;
            try
            {
                if (e.NewValue == null)
                {
                    ClearSelection(treeView);
                }
                else if (e.NewValue is TreeViewItem directContainer)
                {
                    directContainer.IsSelected = true;
                    directContainer.BringIntoView();
                }
                else
                {
                    treeView.SelectContainerFromItem(treeView, e.NewValue);
                }
            }
            finally
            {
                treeView._isSyncingSelection = false;
            }
        }
    }

    private static void ClearSelection(ItemsControl parent)
    {
        foreach (var item in parent.Items)
        {
            var container = item as ZidimiTreeViewItem ?? parent.ItemContainerGenerator.ContainerFromItem(item) as ZidimiTreeViewItem;
            if (container != null)
            {
                if (container.IsSelected)
                {
                    container.IsSelected = false;
                }
                ClearSelection(container);
            }
        }
    }

    private bool SelectContainerFromItem(ItemsControl parent, object target)
    {
        foreach (var item in parent.Items)
        {
            var container = item as ZidimiTreeViewItem ?? parent.ItemContainerGenerator.ContainerFromItem(item) as ZidimiTreeViewItem;

            if (Equals(item, target))
            {
                if (container != null)
                {
                    container.IsSelected = true;
                    container.BringIntoView();
                    return true;
                }
            }

            if (container != null)
            {
                if (SelectContainerFromItem(container, target))
                    return true;
            }
        }
        return false;
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new ZidimiTreeViewItem();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is TreeViewItem;
    }
}

