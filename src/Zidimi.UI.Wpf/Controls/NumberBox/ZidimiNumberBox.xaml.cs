using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Zidimi.UI.Wpf.Controls.NumberBox;

/// <summary>Numeric input with integrated increment and decrement buttons.</summary>
public class ZidimiNumberBox : Control
{
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(ZidimiNumberBox),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, null, CoerceValue), IsFinite);

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(ZidimiNumberBox),
            new PropertyMetadata(0.0, OnMinimumChanged, CoerceMinimum), IsFinite);

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(ZidimiNumberBox),
            new PropertyMetadata(100.0, OnMaximumChanged, CoerceMaximum), IsFinite);

    public static readonly DependencyProperty StepProperty =
        DependencyProperty.Register(nameof(Step), typeof(double), typeof(ZidimiNumberBox),
            new PropertyMetadata(1.0), IsPositiveFinite);

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double Step { get => (double)GetValue(StepProperty); set => SetValue(StepProperty, value); }

    private ButtonBase? _upButton;
    private ButtonBase? _downButton;

    static ZidimiNumberBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiNumberBox), new FrameworkPropertyMetadata(typeof(ZidimiNumberBox)));
    }

    public override void OnApplyTemplate()
    {
        DetachTemplatePartHandlers();
        base.OnApplyTemplate();

        _upButton = GetTemplateChild("PART_UpButton") as ButtonBase;
        _downButton = GetTemplateChild("PART_DownButton") as ButtonBase;

        if (_upButton != null) _upButton.Click += OnUpButtonClick;
        if (_downButton != null) _downButton.Click += OnDownButtonClick;
    }

    private static bool IsFinite(object value) => double.IsFinite((double)value);
    private static bool IsPositiveFinite(object value) => double.IsFinite((double)value) && (double)value > 0;

    private static object CoerceMinimum(DependencyObject d, object baseValue)
        => Math.Min((double)baseValue, ((ZidimiNumberBox)d).Maximum);

    private static object CoerceMaximum(DependencyObject d, object baseValue)
        => Math.Max((double)baseValue, ((ZidimiNumberBox)d).Minimum);

    private static object CoerceValue(DependencyObject d, object baseValue)
    {
        var box = (ZidimiNumberBox)d;
        return Math.Clamp((double)baseValue, box.Minimum, box.Maximum);
    }

    private static void OnMinimumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ZidimiNumberBox)d;
        box.CoerceValue(MaximumProperty);
        box.CoerceValue(ValueProperty);
    }

    private static void OnMaximumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ZidimiNumberBox)d;
        box.CoerceValue(MinimumProperty);
        box.CoerceValue(ValueProperty);
    }

    private void OnUpButtonClick(object sender, RoutedEventArgs e)
    {
        var next = Value + Step;
        SetCurrentValue(ValueProperty, double.IsFinite(next) ? Math.Min(Maximum, next) : Maximum);
    }

    private void OnDownButtonClick(object sender, RoutedEventArgs e)
    {
        var next = Value - Step;
        SetCurrentValue(ValueProperty, double.IsFinite(next) ? Math.Max(Minimum, next) : Minimum);
    }

    private void DetachTemplatePartHandlers()
    {
        if (_upButton != null) _upButton.Click -= OnUpButtonClick;
        if (_downButton != null) _downButton.Click -= OnDownButtonClick;
    }
}
