using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using Zidimi.UI.Wpf.Helpers;

namespace Zidimi.UI.Wpf.Controls.Chart;

/// <summary>
/// Một chuỗi dữ liệu dùng cho biểu đồ nhiều chuỗi (multi-series).
/// </summary>
public class ChartSeries : DependencyObject
{
    public static readonly DependencyProperty NameProperty =
        DependencyProperty.Register(nameof(Name), typeof(string), typeof(ChartSeries), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ValuesProperty =
        DependencyProperty.Register(nameof(Values), typeof(IList<double>), typeof(ChartSeries),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty BrushProperty =
        DependencyProperty.Register(nameof(Brush), typeof(Brush), typeof(ChartSeries), new PropertyMetadata(null));

    public static readonly DependencyProperty LabelsProperty =
        DependencyProperty.Register(nameof(Labels), typeof(IList<string>), typeof(ChartSeries), new PropertyMetadata(null));

    public string Name
    {
        get => (string)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }

    /// <summary>Nhãn hạng mục trục X tương ứng từng giá trị trong <see cref="Values"/> (tùy chọn).</summary>
    public IList<string>? Labels
    {
        get => (IList<string>?)GetValue(LabelsProperty);
        set => SetValue(LabelsProperty, value);
    }

    public IList<double>? Values
    {
        get => (IList<double>?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public Brush? Brush
    {
        get => (Brush?)GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    public ChartSeries() { }

    public ChartSeries(string name, IList<double>? values = null, Brush? brush = null, IList<string>? labels = null)
    {
        Name = name;
        Values = values;
        Brush = brush;
        Labels = labels;
    }
}

/// <summary>
/// Bộ sưu tập chuỗi dữ liệu với thay đổi thông báo.
/// </summary>
public class ChartSeriesCollection : ObservableCollection<ChartSeries> { }
