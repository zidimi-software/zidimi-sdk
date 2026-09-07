using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.Pagination;

public class PageChangedEventArgs : RoutedEventArgs
{
    public int PageIndex { get; }
    public PageChangedEventArgs(RoutedEvent routedEvent, int pageIndex) : base(routedEvent) => PageIndex = pageIndex;
}

/// <summary>Pagination control with first, previous, next and last navigation.</summary>
public class ZidimiPagination : Control
{
    public static readonly DependencyProperty PageIndexProperty =
        DependencyProperty.Register(nameof(PageIndex), typeof(int), typeof(ZidimiPagination),
            new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnPageIndexChanged, CoercePageIndex));

    public static readonly DependencyProperty TotalPagesProperty =
        DependencyProperty.Register(nameof(TotalPages), typeof(int), typeof(ZidimiPagination),
            new PropertyMetadata(1, OnTotalPagesChanged, CoerceTotalPages));

    public static readonly DependencyProperty TotalCountProperty =
        DependencyProperty.Register(nameof(TotalCount), typeof(int), typeof(ZidimiPagination),
            new PropertyMetadata(0, OnTotalCountChanged, CoerceTotalCount));

    private static readonly DependencyPropertyKey PageSummaryPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(PageSummary), typeof(string), typeof(ZidimiPagination),
            new PropertyMetadata("Page 1 of 1"));

    public static readonly DependencyProperty PageSummaryProperty = PageSummaryPropertyKey.DependencyProperty;

    public static readonly RoutedEvent PageChangedEvent =
        EventManager.RegisterRoutedEvent(nameof(PageChanged), RoutingStrategy.Bubble,
            typeof(EventHandler<PageChangedEventArgs>), typeof(ZidimiPagination));

    public event EventHandler<PageChangedEventArgs> PageChanged
    {
        add => AddHandler(PageChangedEvent, value);
        remove => RemoveHandler(PageChangedEvent, value);
    }

    public int PageIndex { get => (int)GetValue(PageIndexProperty); set => SetValue(PageIndexProperty, value); }
    public int TotalPages { get => (int)GetValue(TotalPagesProperty); set => SetValue(TotalPagesProperty, value); }
    public int TotalCount { get => (int)GetValue(TotalCountProperty); set => SetValue(TotalCountProperty, value); }
    public string PageSummary => (string)GetValue(PageSummaryProperty);

    static ZidimiPagination()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiPagination), new FrameworkPropertyMetadata(typeof(ZidimiPagination)));
    }

    public ZidimiPagination()
    {
        AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnButtonClick));
        UpdateSummary();
    }

    private static object CoerceTotalPages(DependencyObject d, object baseValue) => Math.Max(1, (int)baseValue);
    private static object CoerceTotalCount(DependencyObject d, object baseValue) => Math.Max(0, (int)baseValue);

    private static object CoercePageIndex(DependencyObject d, object baseValue)
    {
        var pagination = (ZidimiPagination)d;
        return Math.Clamp((int)baseValue, 1, Math.Max(1, pagination.TotalPages));
    }

    private static void OnPageIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var pagination = (ZidimiPagination)d;
        pagination.UpdateSummary();
        if ((int)e.OldValue != (int)e.NewValue)
            pagination.RaiseEvent(new PageChangedEventArgs(PageChangedEvent, (int)e.NewValue));
    }

    private static void OnTotalPagesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var pagination = (ZidimiPagination)d;
        pagination.CoerceValue(PageIndexProperty);
        pagination.UpdateSummary();
    }

    private static void OnTotalCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ZidimiPagination)d).UpdateSummary();

    private void UpdateSummary() => SetValue(PageSummaryPropertyKey, $"Page {PageIndex} of {TotalPages}");

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (e.Source is not System.Windows.Controls.Button { Tag: string action }) return;

        int target = action switch
        {
            "PREV" => PageIndex - 1,
            "NEXT" => PageIndex + 1,
            "FIRST" => 1,
            "LAST" => TotalPages,
            _ => PageIndex
        };

        target = Math.Clamp(target, 1, TotalPages);
        if (target == PageIndex) return;

        SetCurrentValue(PageIndexProperty, target);
        e.Handled = true;
    }
}
