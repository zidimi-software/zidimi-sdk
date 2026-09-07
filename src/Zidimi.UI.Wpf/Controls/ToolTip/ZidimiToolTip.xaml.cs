namespace Zidimi.UI.Wpf.Controls.ToolTip;

/// <summary>
/// Rich theme-aware tooltip with optional title and vector icon.
/// </summary>
public class ZidimiToolTip : System.Windows.Controls.ToolTip
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(ZidimiToolTip), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconDataProperty =
        DependencyProperty.Register(nameof(IconData), typeof(Geometry), typeof(ZidimiToolTip), new PropertyMetadata(null));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public Geometry? IconData
    {
        get => (Geometry?)GetValue(IconDataProperty);
        set => SetValue(IconDataProperty, value);
    }

    static ZidimiToolTip()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiToolTip), new FrameworkPropertyMetadata(typeof(ZidimiToolTip)));
    }

    /// <summary>
    /// Creates a beautifully styled balloon tooltip for chart elements with shadow, indicator badge, and value details.
    /// </summary>
    public static ZidimiToolTip CreateChartBalloon(string title, string value, Brush? badgeBrush = null, string? subtitle = null)
    {
        var tooltip = new ZidimiToolTip
        {
            Title = title,
            HasDropShadow = true,
            Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint,
            HorizontalOffset = 12,
            VerticalOffset = 12
        };

        var container = new StackPanel { Orientation = Orientation.Vertical };

        var valueRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 2, 0, 0)
        };

        if (badgeBrush != null)
        {
            var pill = new Border
            {
                Width = 9,
                Height = 9,
                CornerRadius = new CornerRadius(4.5),
                Background = badgeBrush,
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            valueRow.Children.Add(pill);
        }

        var valText = new TextBlock
        {
            Text = value,
            FontWeight = FontWeights.Bold,
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center
        };
        valText.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        valueRow.Children.Add(valText);

        container.Children.Add(valueRow);

        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            var subText = new TextBlock
            {
                Text = subtitle,
                FontSize = 10.5,
                Margin = new Thickness(badgeBrush != null ? 16 : 0, 3, 0, 0)
            };
            subText.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            container.Children.Add(subText);
        }

        tooltip.Content = container;
        return tooltip;
    }
}
