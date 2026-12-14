using System.Text;
using System.Windows.Documents;
using System.Windows.Threading;
using Zidimi.Core.Commands;
using WpfRichTextBox = System.Windows.Controls.RichTextBox;
using WpfScrollViewer = System.Windows.Controls.ScrollViewer;

namespace Zidimi.UI.Wpf.Controls.CodeBlock;

/// <summary>
/// Modern code block control with syntax highlighting, line numbers, header with language badge, and one-click copy.
/// </summary>
[TemplatePart(Name = PartRichTextBox, Type = typeof(WpfRichTextBox))]
[TemplatePart(Name = PartLineNumbers, Type = typeof(TextBlock))]
[TemplatePart(Name = PartLineNumberScrollViewer, Type = typeof(WpfScrollViewer))]
[TemplatePart(Name = PartCopyButton, Type = typeof(System.Windows.Controls.Button))]
public class ZidimiCodeBlock : Control
{
    public const string PartRichTextBox = "PART_RichTextBox";
    public const string PartLineNumbers = "PART_LineNumbers";
    public const string PartLineNumberScrollViewer = "PART_LineNumberScrollViewer";
    public const string PartCopyButton = "PART_CopyButton";

    #region Dependency Properties

    public static readonly DependencyProperty CodeProperty =
        DependencyProperty.Register(
            nameof(Code),
            typeof(string),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(string.Empty, OnCodeChanged));

    public static readonly DependencyProperty CodeLanguageProperty =
        DependencyProperty.Register(
            nameof(CodeLanguage),
            typeof(string),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(string.Empty, OnFormattingPropertyChanged));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ShowLineNumbersProperty =
        DependencyProperty.Register(
            nameof(ShowLineNumbers),
            typeof(bool),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(true));

    public static readonly DependencyProperty ShowHeaderProperty =
        DependencyProperty.Register(
            nameof(ShowHeader),
            typeof(bool),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(true));

    public static readonly DependencyProperty ShowCopyButtonProperty =
        DependencyProperty.Register(
            nameof(ShowCopyButton),
            typeof(bool),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(true));

    public static readonly DependencyProperty WrapLinesProperty =
        DependencyProperty.Register(
            nameof(WrapLines),
            typeof(bool),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(false, OnWrapLinesChanged));

    public static readonly DependencyProperty IsReadOnlyProperty =
        DependencyProperty.Register(
            nameof(IsReadOnly),
            typeof(bool),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(true, OnIsReadOnlyChanged));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(new CornerRadius(8)));

    public static readonly DependencyProperty SyntaxHighlightingEnabledProperty =
        DependencyProperty.Register(
            nameof(SyntaxHighlightingEnabled),
            typeof(bool),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(true, OnFormattingPropertyChanged));

    public static readonly DependencyProperty HeaderBackgroundProperty =
        DependencyProperty.Register(
            nameof(HeaderBackground),
            typeof(Brush),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(null));

    public static readonly DependencyProperty LineNumberForegroundProperty =
        DependencyProperty.Register(
            nameof(LineNumberForeground),
            typeof(Brush),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(null));

    private static readonly DependencyPropertyKey LineNumbersPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(LineNumbers),
            typeof(string),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty LineNumbersProperty = LineNumbersPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey LineCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(LineCount),
            typeof(int),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(0));

    public static readonly DependencyProperty LineCountProperty = LineCountPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsCopiedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsCopied),
            typeof(bool),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsCopiedProperty = IsCopiedPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CanCopyPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(CanCopy),
            typeof(bool),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(false));

    public static readonly DependencyProperty CanCopyProperty = CanCopyPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CopyCommandPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(CopyCommand),
            typeof(ICommand),
            typeof(ZidimiCodeBlock),
            new PropertyMetadata(null));

    public static readonly DependencyProperty CopyCommandProperty = CopyCommandPropertyKey.DependencyProperty;

    #endregion

    #region Properties

    public string Code
    {
        get => (string)GetValue(CodeProperty);
        set => SetValue(CodeProperty, value);
    }

    public string CodeLanguage
    {
        get => (string)GetValue(CodeLanguageProperty);
        set => SetValue(CodeLanguageProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public bool ShowLineNumbers
    {
        get => (bool)GetValue(ShowLineNumbersProperty);
        set => SetValue(ShowLineNumbersProperty, value);
    }

    public bool ShowHeader
    {
        get => (bool)GetValue(ShowHeaderProperty);
        set => SetValue(ShowHeaderProperty, value);
    }

    public bool ShowCopyButton
    {
        get => (bool)GetValue(ShowCopyButtonProperty);
        set => SetValue(ShowCopyButtonProperty, value);
    }

    public bool WrapLines
    {
        get => (bool)GetValue(WrapLinesProperty);
        set => SetValue(WrapLinesProperty, value);
    }

    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public bool SyntaxHighlightingEnabled
    {
        get => (bool)GetValue(SyntaxHighlightingEnabledProperty);
        set => SetValue(SyntaxHighlightingEnabledProperty, value);
    }

    public Brush? HeaderBackground
    {
        get => (Brush?)GetValue(HeaderBackgroundProperty);
        set => SetValue(HeaderBackgroundProperty, value);
    }

    public Brush? LineNumberForeground
    {
        get => (Brush?)GetValue(LineNumberForegroundProperty);
        set => SetValue(LineNumberForegroundProperty, value);
    }

    public string LineNumbers => (string)GetValue(LineNumbersProperty);

    public int LineCount => (int)GetValue(LineCountProperty);

    public bool IsCopied => (bool)GetValue(IsCopiedProperty);

    public bool CanCopy => (bool)GetValue(CanCopyProperty);

    public ICommand CopyCommand => (ICommand)GetValue(CopyCommandProperty);

    #endregion

    #region Events

    public static readonly RoutedEvent CopiedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(Copied),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ZidimiCodeBlock));

    public event RoutedEventHandler Copied
    {
        add => AddHandler(CopiedEvent, value);
        remove => RemoveHandler(CopiedEvent, value);
    }

    #endregion

    private WpfRichTextBox? _richTextBox;
    private WpfScrollViewer? _lineNumberScrollViewer;
    private System.Windows.Controls.Button? _copyButton;
    private DispatcherTimer? _copyTimer;
    private bool _isUpdatingDocument;

    static ZidimiCodeBlock()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiCodeBlock),
            new FrameworkPropertyMetadata(typeof(ZidimiCodeBlock)));
    }

    public ZidimiCodeBlock()
    {
        SetValue(CopyCommandPropertyKey, new RelayCommand(CopyToClipboard, () => CanCopy));
        UpdateLineNumbers(Code);
    }

    public override void OnApplyTemplate()
    {
        if (_copyButton != null)
            _copyButton.Click -= OnCopyButtonClick;

        if (_richTextBox != null)
        {
            _richTextBox.RemoveHandler(WpfScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnCodeScrollChanged));
            _richTextBox.TextChanged -= OnRichTextBoxTextChanged;
        }

        base.OnApplyTemplate();

        _copyButton = GetTemplateChild(PartCopyButton) as System.Windows.Controls.Button;
        if (_copyButton != null)
            _copyButton.Click += OnCopyButtonClick;

        _lineNumberScrollViewer = GetTemplateChild(PartLineNumberScrollViewer) as WpfScrollViewer;
        _richTextBox = GetTemplateChild(PartRichTextBox) as WpfRichTextBox;

        if (_richTextBox != null)
        {
            _richTextBox.AddHandler(WpfScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnCodeScrollChanged));
            _richTextBox.TextChanged += OnRichTextBoxTextChanged;
            _richTextBox.IsReadOnly = IsReadOnly;
            ApplyDocument();
        }
    }

    public void CopyToClipboard()
    {
        if (string.IsNullOrEmpty(Code))
            return;

        try
        {
            Clipboard.SetText(Code);
        }
        catch
        {
            // Suppress clipboard access exceptions when locked
        }

        SetValue(IsCopiedPropertyKey, true);
        RaiseEvent(new RoutedEventArgs(CopiedEvent, this));

        _copyTimer?.Stop();
        _copyTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _copyTimer.Tick += (s, e) =>
        {
            _copyTimer?.Stop();
            SetValue(IsCopiedPropertyKey, false);
        };
        _copyTimer.Start();
    }

    private void OnCopyButtonClick(object sender, RoutedEventArgs e)
    {
        CopyToClipboard();
    }

    private void OnCodeScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (_lineNumberScrollViewer != null && e.VerticalChange != 0)
        {
            _lineNumberScrollViewer.ScrollToVerticalOffset(e.VerticalOffset);
        }
    }

    private static void OnCodeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiCodeBlock control)
        {
            var newCode = e.NewValue as string ?? string.Empty;
            control.UpdateLineNumbers(newCode);
            if (!control._isUpdatingDocument)
            {
                control.ApplyDocument();
            }
        }
    }

    private static void OnFormattingPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiCodeBlock control)
        {
            control.ApplyDocument();
        }
    }

    private static void OnWrapLinesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiCodeBlock control)
        {
            control.UpdateWrapping();
        }
    }

    private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiCodeBlock control && control._richTextBox != null)
        {
            control._richTextBox.IsReadOnly = (bool)e.NewValue;
        }
    }

    private void OnRichTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsReadOnly || _isUpdatingDocument || _richTextBox == null)
            return;

        _isUpdatingDocument = true;
        try
        {
            var textRange = new TextRange(_richTextBox.Document.ContentStart, _richTextBox.Document.ContentEnd);
            var updatedText = textRange.Text;
            if (updatedText.EndsWith("\r\n", StringComparison.Ordinal))
            {
                updatedText = updatedText[..^2];
            }
            SetCurrentValue(CodeProperty, updatedText);
            UpdateLineNumbers(updatedText);
        }
        finally
        {
            _isUpdatingDocument = false;
        }
    }

    private void UpdateLineNumbers(string? code)
    {
        if (code is null || string.IsNullOrEmpty(code))
        {
            SetValue(LineCountPropertyKey, 0);
            SetValue(LineNumbersPropertyKey, string.Empty);
            SetValue(CanCopyPropertyKey, false);
            return;
        }

        SetValue(CanCopyPropertyKey, true);

        int count = 1;
        for (int i = 0; i < code.Length; i++)
        {
            if (code[i] == '\n')
                count++;
        }

        SetValue(LineCountPropertyKey, count);

        var sb = new StringBuilder(count * 6);
        for (int i = 1; i <= count; i++)
        {
            sb.AppendLine(i.ToString());
        }

        SetValue(LineNumbersPropertyKey, sb.ToString());
    }

    private void ApplyDocument()
    {
        if (_richTextBox == null)
            return;

        _isUpdatingDocument = true;
        try
        {
            var code = Code ?? string.Empty;
            var lang = SyntaxHighlightingEnabled ? CodeLanguage : null;
            var font = FontFamily ?? new FontFamily("Consolas, 'Cascadia Code', 'JetBrains Mono', 'Courier New', monospace");
            var size = FontSize > 0 ? FontSize : 12.5;

            var doc = CodeBlockHighlighter.CreateDocument(
                code,
                lang,
                font,
                size,
                Foreground,
                WrapLines);

            if (!WrapLines)
            {
                int maxLineLength = 0;
                int currentLength = 0;
                for (int i = 0; i < code.Length; i++)
                {
                    if (code[i] == '\n')
                    {
                        if (currentLength > maxLineLength) maxLineLength = currentLength;
                        currentLength = 0;
                    }
                    else if (code[i] != '\r')
                    {
                        currentLength++;
                    }
                }
                if (currentLength > maxLineLength) maxLineLength = currentLength;

                double estimatedCharWidth = size * 0.65;
                double estimatedWidth = (maxLineLength + 4) * estimatedCharWidth + 40;
                doc.PageWidth = Math.Max(estimatedWidth, 400);
            }

            _richTextBox.Document = doc;
            UpdateWrapping();
        }
        finally
        {
            _isUpdatingDocument = false;
        }
    }

    private void UpdateWrapping()
    {
        if (_richTextBox == null)
            return;

        if (WrapLines)
        {
            _richTextBox.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            if (_richTextBox.Document != null)
            {
                _richTextBox.Document.PageWidth = double.NaN;
            }
        }
        else
        {
            _richTextBox.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
        }
    }
}
