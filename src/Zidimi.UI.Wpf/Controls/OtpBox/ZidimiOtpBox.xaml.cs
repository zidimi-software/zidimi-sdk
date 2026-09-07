using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Zidimi.UI.Wpf.Controls.OtpBox;

public class CodeCompletedEventArgs : RoutedEventArgs
{
    public string Code { get; }
    public CodeCompletedEventArgs(RoutedEvent routedEvent, string code) : base(routedEvent) => Code = code;
}

/// <summary>OTP/PIN input control with bounded length, auto-advance and backspace navigation.</summary>
public class ZidimiOtpBox : Control
{
    public static readonly DependencyProperty CodeProperty =
        DependencyProperty.Register(nameof(Code), typeof(string), typeof(ZidimiOtpBox),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnCodeChanged, CoerceCode));

    public static readonly DependencyProperty LengthProperty =
        DependencyProperty.Register(nameof(Length), typeof(int), typeof(ZidimiOtpBox),
            new PropertyMetadata(6, OnLengthChanged, CoerceLength));

    public static readonly RoutedEvent CodeCompletedEvent =
        EventManager.RegisterRoutedEvent(nameof(CodeCompleted), RoutingStrategy.Bubble,
            typeof(EventHandler<CodeCompletedEventArgs>), typeof(ZidimiOtpBox));

    public event EventHandler<CodeCompletedEventArgs> CodeCompleted
    {
        add => AddHandler(CodeCompletedEvent, value);
        remove => RemoveHandler(CodeCompletedEvent, value);
    }

    public string Code { get => (string)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public int Length { get => (int)GetValue(LengthProperty); set => SetValue(LengthProperty, value); }

    private readonly List<System.Windows.Controls.TextBox> _boxes = [];
    private StackPanel? _panel;
    private bool _isInternalUpdate;

    static ZidimiOtpBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiOtpBox), new FrameworkPropertyMetadata(typeof(ZidimiOtpBox)));
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _panel = GetTemplateChild("PART_BoxesPanel") as StackPanel;
        RebuildBoxes();
    }

    private static object CoerceLength(DependencyObject d, object baseValue) => Math.Clamp((int)baseValue, 3, 8);

    private static object CoerceCode(DependencyObject d, object baseValue)
    {
        var otp = (ZidimiOtpBox)d;
        var code = (baseValue as string) ?? string.Empty;
        return code.Length <= otp.Length ? code : code[..otp.Length];
    }

    private static void OnLengthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var otp = (ZidimiOtpBox)d;
        otp.CoerceValue(CodeProperty);
        otp.RebuildBoxes();
    }

    private static void OnCodeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiOtpBox otp && !otp._isInternalUpdate)
            otp.UpdateBoxesFromCode(e.NewValue as string);
    }

    private void RebuildBoxes()
    {
        if (_panel == null) return;

        _panel.Children.Clear();
        _boxes.Clear();

        for (int i = 0; i < Length; i++)
        {
            int index = i;
            var box = new System.Windows.Controls.TextBox
            {
                Width = 38,
                Height = 44,
                MaxLength = 1,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, index == Length - 1 ? 0 : 8, 0),
                BorderThickness = new Thickness(1),
                Style = null
            };

            box.SetResourceReference(BackgroundProperty, "SurfaceSecondaryBrush");
            box.SetResourceReference(ForegroundProperty, "TextPrimaryBrush");
            box.SetResourceReference(BorderBrushProperty, "BorderBrush");
            box.PreviewKeyDown += (_, e) => OnBoxPreviewKeyDown(index, e);
            box.TextChanged += (_, _) => OnBoxTextChanged(index);
            box.GotFocus += (_, _) => box.SelectAll();

            _boxes.Add(box);
            _panel.Children.Add(box);
        }

        UpdateBoxesFromCode(Code);
    }

    private void OnBoxPreviewKeyDown(int index, KeyEventArgs e)
    {
        if (e.Key == Key.Back && string.IsNullOrEmpty(_boxes[index].Text) && index > 0)
        {
            _boxes[index - 1].Focus();
            _boxes[index - 1].Text = string.Empty;
            e.Handled = true;
        }
    }

    private void OnBoxTextChanged(int index)
    {
        if (_isInternalUpdate) return;

        if (!string.IsNullOrEmpty(_boxes[index].Text) && index < _boxes.Count - 1)
            _boxes[index + 1].Focus();

        UpdateCodeFromBoxes();
    }

    private void UpdateCodeFromBoxes()
    {
        try
        {
            _isInternalUpdate = true;
            var chars = _boxes.Select(b => string.IsNullOrEmpty(b.Text) ? " " : b.Text[0].ToString()).ToArray();
            string newCode = string.Concat(chars).TrimEnd();
            SetCurrentValue(CodeProperty, newCode);

            if (newCode.Length == _boxes.Count && !newCode.Contains(' '))
                RaiseEvent(new CodeCompletedEventArgs(CodeCompletedEvent, newCode));
        }
        finally
        {
            _isInternalUpdate = false;
        }
    }

    private void UpdateBoxesFromCode(string? code)
    {
        try
        {
            _isInternalUpdate = true;
            string safeCode = code ?? string.Empty;
            for (int i = 0; i < _boxes.Count; i++)
                _boxes[i].Text = i < safeCode.Length ? safeCode[i].ToString() : string.Empty;
        }
        finally
        {
            _isInternalUpdate = false;
        }
    }
}
