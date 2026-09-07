using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.InfoBar;

public enum InfoBarSeverity
{
    Info,
    Informational = Info,
    Success,
    Warning,
    Danger,
    Error = Danger
}

/// <summary>
/// Status notification banner (Info, Success, Warning, Danger) with title, message, and close button.
/// </summary>
public class ZidimiInfoBar : Control
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(ZidimiInfoBar), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(nameof(Message), typeof(string), typeof(ZidimiInfoBar), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty SeverityProperty =
        DependencyProperty.Register(nameof(Severity), typeof(InfoBarSeverity), typeof(ZidimiInfoBar), new PropertyMetadata(InfoBarSeverity.Info));

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(ZidimiInfoBar), new PropertyMetadata(true, OnIsOpenChanged));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public InfoBarSeverity Severity
    {
        get => (InfoBarSeverity)GetValue(SeverityProperty);
        set => SetValue(SeverityProperty, value);
    }

    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public event RoutedEventHandler? Closed;

    static ZidimiInfoBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiInfoBar), new FrameworkPropertyMetadata(typeof(ZidimiInfoBar)));
    }

    private System.Windows.Controls.Button? _closeButton;

    public override void OnApplyTemplate()
    {
        if (_closeButton != null)
            _closeButton.Click -= OnCloseButtonClick;

        base.OnApplyTemplate();
        _closeButton = GetTemplateChild("PART_CloseButton") as System.Windows.Controls.Button;

        if (_closeButton != null)
            _closeButton.Click += OnCloseButtonClick;
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        IsOpen = false;
        Closed?.Invoke(this, e);
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiInfoBar bar)
        {
            bar.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
