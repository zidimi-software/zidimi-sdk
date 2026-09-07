using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Zidimi.UI.Wpf.Controls.NotificationBadge;

/// <summary>
/// Adorning badge wrapper that displays a counter or dot indicator on top-right of any content.
/// </summary>
public class ZidimiNotificationBadge : ContentControl
{
    public static readonly DependencyProperty BadgeCountProperty =
        DependencyProperty.Register(nameof(BadgeCount), typeof(int), typeof(ZidimiNotificationBadge),
            new PropertyMetadata(0, OnBadgeCountChanged));

    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(nameof(BadgeText), typeof(string), typeof(ZidimiNotificationBadge),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IsDotProperty =
        DependencyProperty.Register(nameof(IsDot), typeof(bool), typeof(ZidimiNotificationBadge),
            new PropertyMetadata(false));

    public static readonly DependencyProperty ShowBadgeProperty =
        DependencyProperty.Register(nameof(ShowBadge), typeof(bool), typeof(ZidimiNotificationBadge),
            new PropertyMetadata(true));

    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(nameof(BadgeBackground), typeof(Brush), typeof(ZidimiNotificationBadge),
            new PropertyMetadata(null));

    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(nameof(BadgeForeground), typeof(Brush), typeof(ZidimiNotificationBadge),
            new PropertyMetadata(null));

    public int BadgeCount
    {
        get => (int)GetValue(BadgeCountProperty);
        set => SetValue(BadgeCountProperty, value);
    }

    public string BadgeText
    {
        get => (string)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public bool IsDot
    {
        get => (bool)GetValue(IsDotProperty);
        set => SetValue(IsDotProperty, value);
    }

    public bool ShowBadge
    {
        get => (bool)GetValue(ShowBadgeProperty);
        set => SetValue(ShowBadgeProperty, value);
    }

    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    static ZidimiNotificationBadge()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiNotificationBadge), new FrameworkPropertyMetadata(typeof(ZidimiNotificationBadge)));
    }

    private static void OnBadgeCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiNotificationBadge badge)
        {
            int count = (int)e.NewValue;
            if (string.IsNullOrEmpty(badge.BadgeText) || int.TryParse(badge.BadgeText, out _))
            {
                badge.BadgeText = count > 99 ? "99+" : count.ToString();
            }
        }
    }
}
