using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.Timeline;

public enum TimelineStatus
{
    Success,
    Warning,
    Danger,
    Info,
    Pending
}

public class ZidimiTimelineItem
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Time { get; set; }
    public TimelineStatus Status { get; set; } = TimelineStatus.Info;

    public ZidimiTimelineItem() { }

    public ZidimiTimelineItem(string title, string? description = null, string? time = null, TimelineStatus status = TimelineStatus.Info)
    {
        Title = title;
        Description = description;
        Time = time;
        Status = status;
    }
}

/// <summary>
/// Modern vertical timeline control for audit logs, activity feeds, and progress history.
/// </summary>
public class ZidimiTimeline : ItemsControl
{
    static ZidimiTimeline()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiTimeline), new FrameworkPropertyMetadata(typeof(ZidimiTimeline)));
    }
}
