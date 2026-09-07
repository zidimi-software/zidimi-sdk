using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Zidimi.UI.Wpf.Controls.Rating;

/// <summary>
/// Star rating visual indicator for scores, app rankings, and system health status.
/// </summary>
public class ZidimiRating : Control
{
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(int), typeof(ZidimiRating),
            new FrameworkPropertyMetadata(5, FrameworkPropertyMetadataOptions.AffectsRender, OnRatingChanged));

    public static readonly DependencyProperty MaxStarsProperty =
        DependencyProperty.Register(nameof(MaxStars), typeof(int), typeof(ZidimiRating),
            new FrameworkPropertyMetadata(5, FrameworkPropertyMetadataOptions.AffectsRender, OnRatingChanged));

    public static readonly DependencyProperty ItemSizeProperty =
        DependencyProperty.Register(nameof(ItemSize), typeof(double), typeof(ZidimiRating), new PropertyMetadata(16.0));

    public int Value
    {
        get => (int)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public int MaxStars
    {
        get => (int)GetValue(MaxStarsProperty);
        set => SetValue(MaxStarsProperty, value);
    }

    public double ItemSize
    {
        get => (double)GetValue(ItemSizeProperty);
        set => SetValue(ItemSizeProperty, value);
    }

    static ZidimiRating()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiRating), new FrameworkPropertyMetadata(typeof(ZidimiRating)));
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStars();
    }

    private static void OnRatingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiRating rating)
        {
            rating.UpdateStars();
        }
    }

    private void UpdateStars()
    {
        if (GetTemplateChild("PART_StarsPanel") is not StackPanel panel) return;

        panel.Children.Clear();
        var starGeometry = (Geometry)FindResource("Icon.Action.Star");
        var activeBrush = Foreground ?? Brushes.Gold;
        var inactiveBrush = (Brush)FindResource("SurfaceSecondaryBrush");

        for (int i = 1; i <= MaxStars; i++)
        {
            var path = new System.Windows.Shapes.Path
            {
                Data = starGeometry,
                Width = ItemSize,
                Height = ItemSize,
                Stretch = Stretch.Uniform,
                Fill = i <= Value ? activeBrush : inactiveBrush,
                Margin = new Thickness(0, 0, 3, 0)
            };
            panel.Children.Add(path);
        }
    }
}
