using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.SearchBox;

/// <summary>
/// Modern search box with embedded icon and placeholder watermark.
/// </summary>
public class ZidimiSearchBox : System.Windows.Controls.TextBox
{
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(nameof(Placeholder), typeof(string), typeof(ZidimiSearchBox), new PropertyMetadata("Search..."));

    public static readonly DependencyProperty CornerRadiusProperty =
         DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ZidimiSearchBox), new PropertyMetadata(new CornerRadius(6)));

    public static readonly DependencyProperty SearchCommandProperty =
        DependencyProperty.Register(nameof(SearchCommand), typeof(System.Windows.Input.ICommand), typeof(ZidimiSearchBox), new PropertyMetadata(null));

    public static readonly DependencyProperty IconMarginProperty =
        DependencyProperty.Register(nameof(IconMargin), typeof(Thickness), typeof(ZidimiSearchBox), new PropertyMetadata(new Thickness(0, 0, 3, 0)));

    public static readonly DependencyProperty IconSourceProperty =
        DependencyProperty.Register(nameof(IconSource), typeof(System.Windows.Media.ImageSource), typeof(ZidimiSearchBox), new PropertyMetadata(null));

    public static readonly DependencyProperty IconPathProperty =
        DependencyProperty.Register(nameof(IconPath), typeof(string), typeof(ZidimiSearchBox), new PropertyMetadata());

    public static readonly DependencyProperty IconWidthProperty =
        DependencyProperty.Register(nameof(IconWidth), typeof(double), typeof(ZidimiSearchBox), new PropertyMetadata(13.0));

    public static readonly DependencyProperty IconHeightProperty =
        DependencyProperty.Register(nameof(IconHeight), typeof(double), typeof(ZidimiSearchBox), new PropertyMetadata(13.0));

    public static readonly DependencyProperty IconFillBrushProperty =
        DependencyProperty.Register(nameof(IconFillBrush), typeof(System.Windows.Media.Brush), typeof(ZidimiSearchBox), new PropertyMetadata()); // TextSecondaryColor key in Dark.xaml

    public static readonly DependencyProperty IconStrokeBrushProperty =
        DependencyProperty.Register(nameof(IconStrokeBrush), typeof(System.Windows.Media.Brush), typeof(ZidimiSearchBox), new PropertyMetadata());

    public System.Windows.Media.Brush IconStrokeBrush
    {
        get => (System.Windows.Media.Brush)GetValue(IconStrokeBrushProperty);
        set => SetValue(IconStrokeBrushProperty, value);
    }

    public System.Windows.Media.Brush IconFillBrush
    {
        get => (System.Windows.Media.Brush)GetValue(IconFillBrushProperty);
        set => SetValue(IconFillBrushProperty, value);
    }

    public double IconWidth
    {
        get {  return (double)GetValue(IconWidthProperty);}
        set { SetValue(IconWidthProperty, value); }
    }

    public double IconHeight
    {
        get { return (double)GetValue(IconHeightProperty); }
        set { SetValue(IconHeightProperty, value); }
    }

    public string IconPath
    {
        get => (string)GetValue(IconPathProperty);
        set => SetValue(IconPathProperty, value);
    }

    public System.Windows.Media.ImageSource IconSource
    {
        get => (System.Windows.Media.ImageSource)GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    public Thickness IconMargin
    {
        get => (Thickness)GetValue(IconMarginProperty);
        set => SetValue(IconMarginProperty, value);
    }

 


    public System.Windows.Input.ICommand SearchCommand
    {
        get => (System.Windows.Input.ICommand)GetValue(SearchCommandProperty);
        set => SetValue(SearchCommandProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    static ZidimiSearchBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiSearchBox), new FrameworkPropertyMetadata(typeof(ZidimiSearchBox)));
    }
}
