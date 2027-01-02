using System.Windows;
using System.Windows.Media;
using Zidimi.UI.Wpf.Helpers;

namespace Zidimi.UI.Wpf.Controls.Chart;

/// <summary>
/// Mẫu dữ liệu điểm đơn dùng cho các biểu đồ cột, đường, tròn...
/// </summary>
public class ChartItem : DependencyObject
{
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(ChartItem), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(ChartItem),
            new FrameworkPropertyMetadata(0.0, null, CoerceFinite));

    public static readonly DependencyProperty BrushProperty =
        DependencyProperty.Register(nameof(Brush), typeof(Brush), typeof(ChartItem), new PropertyMetadata(null));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public Brush? Brush
    {
        get => (Brush?)GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    private static object CoerceFinite(DependencyObject d, object baseValue) =>
        NumericMath.IsFinite((double)baseValue) ? baseValue : 0.0;

    public ChartItem() { }

    public ChartItem(string label, double value, Brush? brush = null)
    {
        Label = label;
        Value = value;
        Brush = brush;
    }
}
