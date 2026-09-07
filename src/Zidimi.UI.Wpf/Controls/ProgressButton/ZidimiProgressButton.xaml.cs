namespace Zidimi.UI.Wpf.Controls.ProgressButton;

/// <summary>
/// Action button that can switch to a compact busy state without changing layout.
/// </summary>
public class ZidimiProgressButton : System.Windows.Controls.Button
{
    public static readonly DependencyProperty IsBusyProperty =
        DependencyProperty.Register(nameof(IsBusy), typeof(bool), typeof(ZidimiProgressButton), new PropertyMetadata(false));

    public static readonly DependencyProperty BusyTextProperty =
        DependencyProperty.Register(nameof(BusyText), typeof(string), typeof(ZidimiProgressButton), new PropertyMetadata("Working..."));

    public bool IsBusy
    {
        get => (bool)GetValue(IsBusyProperty);
        set => SetValue(IsBusyProperty, value);
    }

    public string BusyText
    {
        get => (string)GetValue(BusyTextProperty);
        set => SetValue(BusyTextProperty, value);
    }

    static ZidimiProgressButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiProgressButton), new FrameworkPropertyMetadata(typeof(ZidimiProgressButton)));
    }
}
