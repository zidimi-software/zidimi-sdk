namespace Zidimi.UI.Wpf.Controls.PasswordBox;

/// <summary>Password input box with an integrated show/hide toggle.</summary>
public class ZidimiPasswordBox : Control
{
    public static readonly DependencyProperty PasswordProperty =
        DependencyProperty.Register(nameof(Password), typeof(string), typeof(ZidimiPasswordBox),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPasswordChanged));

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(ZidimiPasswordBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(nameof(Placeholder), typeof(string), typeof(ZidimiPasswordBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty HelperTextProperty =
        DependencyProperty.Register(nameof(HelperText), typeof(string), typeof(ZidimiPasswordBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ErrorTextProperty =
        DependencyProperty.Register(nameof(ErrorText), typeof(string), typeof(ZidimiPasswordBox),
            new PropertyMetadata(string.Empty, OnErrorTextChanged));

    private static readonly DependencyPropertyKey HasErrorPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasError), typeof(bool), typeof(ZidimiPasswordBox), new PropertyMetadata(false));

    public static readonly DependencyProperty HasErrorProperty = HasErrorPropertyKey.DependencyProperty;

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

    public bool HasError => (bool)GetValue(HasErrorProperty);

    public static readonly DependencyProperty IsPasswordRevealedProperty =
        DependencyProperty.Register(nameof(IsPasswordRevealed), typeof(bool), typeof(ZidimiPasswordBox),
            new PropertyMetadata(false, OnIsPasswordRevealedChanged));

    public string Password { get => (string)GetValue(PasswordProperty); set => SetValue(PasswordProperty, value); }
    public bool IsPasswordRevealed { get => (bool)GetValue(IsPasswordRevealedProperty); set => SetValue(IsPasswordRevealedProperty, value); }

    private System.Windows.Controls.PasswordBox? _passwordBox;
    private System.Windows.Controls.TextBox? _revealBox;
    private System.Windows.Controls.Button? _revealButton;
    private System.Windows.Shapes.Path? _eyeIcon;
    private bool _isSynchronizing;

    static ZidimiPasswordBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiPasswordBox), new FrameworkPropertyMetadata(typeof(ZidimiPasswordBox)));
    }

    public override void OnApplyTemplate()
    {
        DetachTemplatePartHandlers();
        base.OnApplyTemplate();

        _passwordBox = GetTemplateChild("PART_PasswordBox") as System.Windows.Controls.PasswordBox;
        _revealBox = GetTemplateChild("PART_RevealBox") as System.Windows.Controls.TextBox;
        _revealButton = GetTemplateChild("PART_RevealButton") as System.Windows.Controls.Button;
        _eyeIcon = GetTemplateChild("PART_EyeIcon") as System.Windows.Shapes.Path;

        AttachTemplatePartHandlers();
        SynchronizeEditorsFromPassword();
        UpdateRevealState(focusEditor: false);
    }

    private static void OnPasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiPasswordBox box && !box._isSynchronizing)
            box.SynchronizeEditorsFromPassword();
    }

    private static void OnIsPasswordRevealedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiPasswordBox box)
            box.UpdateRevealState(focusEditor: false);
    }

    private void AttachTemplatePartHandlers()
    {
        if (_passwordBox != null) _passwordBox.PasswordChanged += OnPasswordBoxPasswordChanged;
        if (_revealBox != null) _revealBox.TextChanged += OnRevealBoxTextChanged;
        if (_revealButton != null) _revealButton.Click += OnRevealButtonClick;
    }

    private void DetachTemplatePartHandlers()
    {
        if (_passwordBox != null) _passwordBox.PasswordChanged -= OnPasswordBoxPasswordChanged;
        if (_revealBox != null) _revealBox.TextChanged -= OnRevealBoxTextChanged;
        if (_revealButton != null) _revealButton.Click -= OnRevealButtonClick;
    }

    private void OnPasswordBoxPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_isSynchronizing || IsPasswordRevealed || _passwordBox == null) return;
        SetPasswordFromEditor(_passwordBox.Password);
    }

    private void OnRevealBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isSynchronizing || !IsPasswordRevealed || _revealBox == null) return;
        SetPasswordFromEditor(_revealBox.Text);
    }

    private void OnRevealButtonClick(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsPasswordRevealedProperty, !IsPasswordRevealed);
        UpdateRevealState(focusEditor: true);
    }

    private void SetPasswordFromEditor(string value)
    {
        try
        {
            _isSynchronizing = true;
            SetCurrentValue(PasswordProperty, value);

            if (_passwordBox != null && _passwordBox.Password != value)
                _passwordBox.Password = value;
            if (_revealBox != null && _revealBox.Text != value)
                _revealBox.Text = value;
        }
        finally
        {
            _isSynchronizing = false;
        }
    }

    private void SynchronizeEditorsFromPassword()
    {
        var value = Password ?? string.Empty;
        try
        {
            _isSynchronizing = true;
            if (_passwordBox != null && _passwordBox.Password != value) _passwordBox.Password = value;
            if (_revealBox != null && _revealBox.Text != value) _revealBox.Text = value;
        }
        finally
        {
            _isSynchronizing = false;
        }
    }

    private void UpdateRevealState(bool focusEditor)
    {
        if (_passwordBox == null || _revealBox == null) return;

        SynchronizeEditorsFromPassword();
        _passwordBox.Visibility = IsPasswordRevealed ? Visibility.Collapsed : Visibility.Visible;
        _revealBox.Visibility = IsPasswordRevealed ? Visibility.Visible : Visibility.Collapsed;

        if (_eyeIcon != null)
        {
            var key = IsPasswordRevealed ? "Icon.Action.EyeOff" : "Icon.Action.Eye";
            if (TryFindResource(key) is Geometry geometry)
                _eyeIcon.Data = geometry;
        }

        if (!focusEditor) return;

        if (IsPasswordRevealed)
        {
            _revealBox.Focus();
            _revealBox.CaretIndex = _revealBox.Text.Length;
        }
        else
        {
            _passwordBox.Focus();
        }
    }

    private static void OnErrorTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiPasswordBox textBox)
        {
            textBox.SetValue(HasErrorPropertyKey, !string.IsNullOrWhiteSpace(e.NewValue as string));
        }
    }

    /// <summary>Clears the password.</summary>
    public void Clear()
    {
        Password = string.Empty;
    }
}
