using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.Breadcrumb;

public sealed class BreadcrumbSegment
{
    public BreadcrumbSegment(string displayName, string fullPath, int index)
    {
        DisplayName = displayName;
        FullPath = fullPath;
        Index = index;
    }

    public string DisplayName { get; }
    public string FullPath { get; }
    public int Index { get; }
}

public class BreadcrumbItemClickEventArgs : RoutedEventArgs
{
    public string Item { get; }
    public int Index { get; }
    public string FullPath { get; }

    public BreadcrumbItemClickEventArgs(RoutedEvent routedEvent, string item, int index, string fullPath)
        : base(routedEvent)
    {
        Item = item;
        Index = index;
        FullPath = fullPath;
    }
}

/// <summary>Breadcrumb navigation control that preserves rooted, duplicate and UNC path semantics.</summary>
public class ZidimiBreadcrumb : Control
{
    public static readonly DependencyProperty PathProperty =
        DependencyProperty.Register(nameof(Path), typeof(string), typeof(ZidimiBreadcrumb),
            new PropertyMetadata(string.Empty, OnPathChanged));

    public static readonly DependencyProperty ShowHomeIconProperty =
        DependencyProperty.Register(nameof(ShowHomeIcon), typeof(bool), typeof(ZidimiBreadcrumb),
            new PropertyMetadata(true));

    public static readonly RoutedEvent ItemClickEvent =
        EventManager.RegisterRoutedEvent(nameof(ItemClick), RoutingStrategy.Bubble,
            typeof(EventHandler<BreadcrumbItemClickEventArgs>), typeof(ZidimiBreadcrumb));

    public event EventHandler<BreadcrumbItemClickEventArgs> ItemClick
    {
        add => AddHandler(ItemClickEvent, value);
        remove => RemoveHandler(ItemClickEvent, value);
    }

    public string Path { get => (string)GetValue(PathProperty); set => SetValue(PathProperty, value); }
    public bool ShowHomeIcon { get => (bool)GetValue(ShowHomeIconProperty); set => SetValue(ShowHomeIconProperty, value); }

    public ObservableCollection<BreadcrumbSegment> Segments { get; } = [];

    static ZidimiBreadcrumb()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiBreadcrumb), new FrameworkPropertyMetadata(typeof(ZidimiBreadcrumb)));
    }

    public ZidimiBreadcrumb()
    {
        AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnButtonClick));
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (e.Source is not System.Windows.Controls.Button button) return;

        if (button.Tag as string == "__HOME__")
        {
            RaiseEvent(new BreadcrumbItemClickEventArgs(ItemClickEvent, string.Empty, -1, string.Empty));
            e.Handled = true;
            return;
        }

        if (button.DataContext is BreadcrumbSegment segment)
        {
            RaiseEvent(new BreadcrumbItemClickEventArgs(ItemClickEvent, segment.DisplayName, segment.Index, segment.FullPath));
            e.Handled = true;
        }
    }

    private static void OnPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ZidimiBreadcrumb)d).RebuildSegments(e.NewValue as string);

    private void RebuildSegments(string? path)
    {
        Segments.Clear();
        if (string.IsNullOrWhiteSpace(path)) return;

        var normalized = path.Trim().Replace('/', '\\');
        string root = System.IO.Path.GetPathRoot(normalized) ?? string.Empty;
        string current = root;
        int index = 0;

        if (!string.IsNullOrEmpty(root))
        {
            var rootDisplay = root.TrimEnd('\\');
            if (string.IsNullOrEmpty(rootDisplay)) rootDisplay = root;
            Segments.Add(new BreadcrumbSegment(rootDisplay, root, index++));
        }

        var remainder = string.IsNullOrEmpty(root) ? normalized : normalized[root.Length..];
        foreach (var part in remainder.Split('\\', StringSplitOptions.RemoveEmptyEntries))
        {
            current = string.IsNullOrEmpty(current) ? part : System.IO.Path.Combine(current, part);
            Segments.Add(new BreadcrumbSegment(part, current, index++));
        }
    }

    public void OnSegmentClicked(int index)
    {
        if (index < 0 || index >= Segments.Count) return;
        var segment = Segments[index];
        RaiseEvent(new BreadcrumbItemClickEventArgs(ItemClickEvent, segment.DisplayName, segment.Index, segment.FullPath));
    }
}
