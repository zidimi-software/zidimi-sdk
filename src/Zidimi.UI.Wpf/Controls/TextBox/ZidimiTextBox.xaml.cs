namespace Zidimi.UI.Wpf.Controls.TextBox;

/// <summary>
/// Theme-aware text input with header, placeholder, helper/error text, and optional clear action.
/// </summary>
public class ZidimiTextBox : System.Windows.Controls.TextBox
{
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(ZidimiTextBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(nameof(Placeholder), typeof(string), typeof(ZidimiTextBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty HelperTextProperty =
        DependencyProperty.Register(nameof(HelperText), typeof(string), typeof(ZidimiTextBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ErrorTextProperty =
        DependencyProperty.Register(nameof(ErrorText), typeof(string), typeof(ZidimiTextBox),
            new PropertyMetadata(string.Empty, OnErrorTextChanged));

    public static readonly DependencyProperty ShowClearButtonProperty =
        DependencyProperty.Register(nameof(ShowClearButton), typeof(bool), typeof(ZidimiTextBox), new PropertyMetadata(false));

    private static readonly DependencyPropertyKey HasErrorPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasError), typeof(bool), typeof(ZidimiTextBox), new PropertyMetadata(false));

    public static readonly DependencyProperty HasErrorProperty = HasErrorPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey HasTextPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasText), typeof(bool), typeof(ZidimiTextBox), new PropertyMetadata(false));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ZidimiTextBox), new PropertyMetadata(new CornerRadius(10)));

    public static readonly DependencyProperty HasTextProperty = HasTextPropertyKey.DependencyProperty;

    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public string HelperText
    {
        get => (string)GetValue(HelperTextProperty);
        set => SetValue(HelperTextProperty, value);
    }

    public string ErrorText
    {
        get => (string)GetValue(ErrorTextProperty);
        set => SetValue(ErrorTextProperty, value);
    }

    public bool ShowClearButton
    {
        get => (bool)GetValue(ShowClearButtonProperty);
        set => SetValue(ShowClearButtonProperty, value);
    }

    public bool HasError => (bool)GetValue(HasErrorProperty);
    public bool HasText => (bool)GetValue(HasTextProperty);

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    static ZidimiTextBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiTextBox), new FrameworkPropertyMetadata(typeof(ZidimiTextBox)));
    }

    public ZidimiTextBox()
    {
        TextChanged += (_, _) => SetValue(HasTextPropertyKey, !string.IsNullOrEmpty(Text));
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (GetTemplateChild("PART_ClearButton") is System.Windows.Controls.Button clearButton)
        {
            clearButton.Click -= OnClearButtonClick;
            clearButton.Click += OnClearButtonClick;
        }
    }

    private void OnClearButtonClick(object sender, RoutedEventArgs e)
    {
        Clear();
        Focus();
        e.Handled = true;
    }

    private static void OnErrorTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiTextBox textBox)
        {
            textBox.SetValue(HasErrorPropertyKey, !string.IsNullOrWhiteSpace(e.NewValue as string));
        }
    }
}
