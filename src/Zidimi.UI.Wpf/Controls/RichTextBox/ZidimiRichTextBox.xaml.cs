using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using WpfButton = System.Windows.Controls.Button;
using WpfScrollViewer = System.Windows.Controls.ScrollViewer;

namespace Zidimi.UI.Wpf.Controls.RichTextBox;

/// <summary>
/// Modern theme-aware RichTextBox with header, watermark placeholder, helper and validation error alerts,
/// optional formatting toolbar, character and word counters, and two-way data binding for plain text, RTF, and XAML.
/// </summary>
[TemplatePart(Name = PartContentHost, Type = typeof(WpfScrollViewer))]
[TemplatePart(Name = PartClearButton, Type = typeof(WpfButton))]
[TemplatePart(Name = PartPlaceholder, Type = typeof(TextBlock))]
public class ZidimiRichTextBox : System.Windows.Controls.RichTextBox
{
    public const string PartContentHost = "PART_ContentHost";
    public const string PartClearButton = "PART_ClearButton";
    public const string PartPlaceholder = "PART_Placeholder";

    #region Dependency Properties

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(ZidimiRichTextBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(nameof(Placeholder), typeof(string), typeof(ZidimiRichTextBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty HelperTextProperty =
        DependencyProperty.Register(nameof(HelperText), typeof(string), typeof(ZidimiRichTextBox), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ErrorTextProperty =
        DependencyProperty.Register(nameof(ErrorText), typeof(string), typeof(ZidimiRichTextBox),
            new PropertyMetadata(string.Empty, OnErrorTextChanged));

    private static readonly DependencyPropertyKey HasErrorPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasError), typeof(bool), typeof(ZidimiRichTextBox), new PropertyMetadata(false));

    public static readonly DependencyProperty HasErrorProperty = HasErrorPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey HasDocumentPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasDocument), typeof(bool), typeof(ZidimiRichTextBox), new PropertyMetadata(false));

    public static readonly DependencyProperty HasDocumentProperty = HasDocumentPropertyKey.DependencyProperty;

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ZidimiRichTextBox), new PropertyMetadata(new CornerRadius(6)));

    public static readonly DependencyProperty ShowClearButtonProperty =
        DependencyProperty.Register(nameof(ShowClearButton), typeof(bool), typeof(ZidimiRichTextBox), new PropertyMetadata(false));

    public static readonly DependencyProperty ShowToolbarProperty =
        DependencyProperty.Register(nameof(ShowToolbar), typeof(bool), typeof(ZidimiRichTextBox), new PropertyMetadata(false));

    public static readonly DependencyProperty ShowCharacterCountProperty =
        DependencyProperty.Register(nameof(ShowCharacterCount), typeof(bool), typeof(ZidimiRichTextBox), new PropertyMetadata(false));

    public static readonly DependencyProperty MaxCharactersProperty =
        DependencyProperty.Register(nameof(MaxCharacters), typeof(int), typeof(ZidimiRichTextBox),
            new PropertyMetadata(0, OnStatisticsAffectingPropertyChanged));

    private static readonly DependencyPropertyKey CharacterCountPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(CharacterCount), typeof(int), typeof(ZidimiRichTextBox), new PropertyMetadata(0));

    public static readonly DependencyProperty CharacterCountProperty = CharacterCountPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey WordCountPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(WordCount), typeof(int), typeof(ZidimiRichTextBox), new PropertyMetadata(0));

    public static readonly DependencyProperty WordCountProperty = WordCountPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CountSummaryPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(CountSummary), typeof(string), typeof(ZidimiRichTextBox), new PropertyMetadata("0 words • 0 chars"));

    public static readonly DependencyProperty CountSummaryProperty = CountSummaryPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsOverMaxCharactersPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsOverMaxCharacters), typeof(bool), typeof(ZidimiRichTextBox), new PropertyMetadata(false));

    public static readonly DependencyProperty IsOverMaxCharactersProperty = IsOverMaxCharactersPropertyKey.DependencyProperty;

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(ZidimiRichTextBox),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTextPropertyChanged));

    public static readonly DependencyProperty RtfProperty =
        DependencyProperty.Register(nameof(Rtf), typeof(string), typeof(ZidimiRichTextBox),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnRtfPropertyChanged));

    public static readonly DependencyProperty XamlTextProperty =
        DependencyProperty.Register(nameof(XamlText), typeof(string), typeof(ZidimiRichTextBox),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnXamlTextPropertyChanged));

    #endregion

    #region Properties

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

    public bool HasDocument => (bool)GetValue(HasDocumentProperty);

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public bool ShowClearButton
    {
        get => (bool)GetValue(ShowClearButtonProperty);
        set => SetValue(ShowClearButtonProperty, value);
    }

    public bool ShowToolbar
    {
        get => (bool)GetValue(ShowToolbarProperty);
        set => SetValue(ShowToolbarProperty, value);
    }

    public bool ShowCharacterCount
    {
        get => (bool)GetValue(ShowCharacterCountProperty);
        set => SetValue(ShowCharacterCountProperty, value);
    }

    public int MaxCharacters
    {
        get => (int)GetValue(MaxCharactersProperty);
        set => SetValue(MaxCharactersProperty, value);
    }

    public int CharacterCount => (int)GetValue(CharacterCountProperty);

    public int WordCount => (int)GetValue(WordCountProperty);

    public string CountSummary => (string)GetValue(CountSummaryProperty);

    public bool IsOverMaxCharacters => (bool)GetValue(IsOverMaxCharactersProperty);

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string Rtf
    {
        get => (string)GetValue(RtfProperty);
        set => SetValue(RtfProperty, value);
    }

    public string XamlText
    {
        get => (string)GetValue(XamlTextProperty);
        set => SetValue(XamlTextProperty, value);
    }

    #endregion

    private bool _isSynchronizing;
    private WpfButton? _clearButton;

    static ZidimiRichTextBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiRichTextBox), new FrameworkPropertyMetadata(typeof(ZidimiRichTextBox)));
        HorizontalScrollBarVisibilityProperty.OverrideMetadata(typeof(ZidimiRichTextBox),
            new FrameworkPropertyMetadata(ScrollBarVisibility.Auto, (d, _) => ((ZidimiRichTextBox)d).UpdateDocumentPageWidth()));
        VerticalScrollBarVisibilityProperty.OverrideMetadata(typeof(ZidimiRichTextBox),
            new FrameworkPropertyMetadata(ScrollBarVisibility.Auto));
    }

    public ZidimiRichTextBox()
    {
        TextChanged += OnInternalTextChanged;
        Loaded += OnInternalLoaded;
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_clearButton != null)
        {
            _clearButton.Click -= OnClearButtonClick;
            _clearButton = null;
        }

        if (GetTemplateChild(PartClearButton) is WpfButton clearButton)
        {
            _clearButton = clearButton;
            _clearButton.Click += OnClearButtonClick;
        }

        UpdateStatistics();
    }

    private void OnInternalLoaded(object sender, RoutedEventArgs e)
    {
        UpdateStatistics();
    }

    private void OnClearButtonClick(object sender, RoutedEventArgs e)
    {
        Clear();
        Focus();
        e.Handled = true;
    }

    public void Clear()
    {
        Document.Blocks.Clear();
        UpdateStatistics();

        if (!_isSynchronizing)
        {
            _isSynchronizing = true;
            try
            {
                SetCurrentValue(TextProperty, string.Empty);
                SetCurrentValue(RtfProperty, string.Empty);
                SetCurrentValue(XamlTextProperty, string.Empty);
            }
            finally
            {
                _isSynchronizing = false;
            }
        }
    }

    public string GetPlainText()
    {
        var range = new TextRange(Document.ContentStart, Document.ContentEnd);
        string text = range.Text;
        if (text.EndsWith("\r\n", StringComparison.Ordinal))
        {
            text = text[..^2];
        }
        return text;
    }

    public void SetPlainText(string? text)
    {
        _isSynchronizing = true;
        try
        {
            Document.Blocks.Clear();
            if (!string.IsNullOrEmpty(text))
            {
                var paragraph = new Paragraph();
                paragraph.Inlines.Add(new Run(text));
                Document.Blocks.Add(paragraph);
            }
        }
        finally
        {
            _isSynchronizing = false;
        }
        UpdateStatistics();
    }

    public string GetRtf()
    {
        var range = new TextRange(Document.ContentStart, Document.ContentEnd);
        using var stream = new MemoryStream();
        range.Save(stream, DataFormats.Rtf);
        return Encoding.Default.GetString(stream.ToArray());
    }

    public void SetRtf(string? rtf)
    {
        _isSynchronizing = true;
        try
        {
            Document.Blocks.Clear();
            if (!string.IsNullOrEmpty(rtf))
            {
                var range = new TextRange(Document.ContentStart, Document.ContentEnd);
                using var stream = new MemoryStream(Encoding.Default.GetBytes(rtf));
                range.Load(stream, DataFormats.Rtf);
            }
        }
        finally
        {
            _isSynchronizing = false;
        }
        UpdateStatistics();
    }

    public string GetXaml()
    {
        var range = new TextRange(Document.ContentStart, Document.ContentEnd);
        using var stream = new MemoryStream();
        range.Save(stream, DataFormats.Xaml);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public void SetXaml(string? xaml)
    {
        _isSynchronizing = true;
        try
        {
            Document.Blocks.Clear();
            if (!string.IsNullOrEmpty(xaml))
            {
                var range = new TextRange(Document.ContentStart, Document.ContentEnd);
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xaml));
                range.Load(stream, DataFormats.Xaml);
            }
        }
        finally
        {
            _isSynchronizing = false;
        }
        UpdateStatistics();
    }

    public void ToggleStrikethrough()
    {
        if (Selection.IsEmpty)
            return;

        object current = Selection.GetPropertyValue(Inline.TextDecorationsProperty);
        if (current is TextDecorationCollection coll && coll.Contains(TextDecorations.Strikethrough[0]))
        {
            Selection.ApplyPropertyValue(Inline.TextDecorationsProperty, null);
        }
        else
        {
            Selection.ApplyPropertyValue(Inline.TextDecorationsProperty, TextDecorations.Strikethrough);
        }
    }

    public void ClearFormatting()
    {
        if (!Selection.IsEmpty)
        {
            Selection.ClearAllProperties();
        }
        else
        {
            var range = new TextRange(Document.ContentStart, Document.ContentEnd);
            range.ClearAllProperties();
        }
    }

    private void OnInternalTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isSynchronizing)
            return;

        _isSynchronizing = true;
        try
        {
            UpdateStatistics();
            string plain = GetPlainText();
            if (Text != plain)
            {
                SetCurrentValue(TextProperty, plain);
            }

            if (BindingOperations.GetBindingExpression(this, RtfProperty) != null || !string.IsNullOrEmpty(Rtf))
            {
                SetCurrentValue(RtfProperty, GetRtf());
            }

            if (BindingOperations.GetBindingExpression(this, XamlTextProperty) != null || !string.IsNullOrEmpty(XamlText))
            {
                SetCurrentValue(XamlTextProperty, GetXaml());
            }
        }
        finally
        {
            _isSynchronizing = false;
        }
    }

    private void UpdateStatistics()
    {
        string text = GetPlainText();
        int charCount = text.Length;
        int wordCount = 0;

        if (charCount > 0)
        {
            wordCount = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        bool hasDoc = charCount > 0 && !string.IsNullOrWhiteSpace(text);
        SetValue(HasDocumentPropertyKey, hasDoc);
        SetValue(CharacterCountPropertyKey, charCount);
        SetValue(WordCountPropertyKey, wordCount);

        int max = MaxCharacters;
        bool isOver = max > 0 && charCount > max;
        SetValue(IsOverMaxCharactersPropertyKey, isOver);

        string summary = max > 0
            ? $"{charCount} / {max} chars"
            : $"{wordCount} {(wordCount == 1 ? "word" : "words")} • {charCount} chars";
        SetValue(CountSummaryPropertyKey, summary);

        UpdateDocumentPageWidth();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        UpdateDocumentPageWidth();
    }

    private void UpdateDocumentPageWidth()
    {
        if (Document == null)
            return;

        if (HorizontalScrollBarVisibility == ScrollBarVisibility.Disabled)
        {
            Document.PageWidth = double.NaN;
            return;
        }

        string text = GetPlainText();
        if (string.IsNullOrEmpty(text))
        {
            Document.PageWidth = double.NaN;
            return;
        }

        double maxLineWidth = 0;
        using (var reader = new StringReader(text))
        {
            string? line;
            var typeface = new Typeface(FontFamily, FontStyle, FontWeight, FontStretch);
            double emSize = FontSize > 0 ? FontSize : 13;
            var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length == 0) continue;
                var formattedText = new FormattedText(
                    line,
                    System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    emSize,
                    Brushes.Black,
                    pixelsPerDip);
                if (formattedText.WidthIncludingTrailingWhitespace > maxLineWidth)
                {
                    maxLineWidth = formattedText.WidthIncludingTrailingWhitespace;
                }
            }
        }

        double viewportWidth = ActualWidth > 0 ? ActualWidth : (Width > 0 && !double.IsNaN(Width) ? Width : 0);
        double padding = Padding.Left + Padding.Right + 32;
        double requiredWidth = maxLineWidth + padding;

        if (viewportWidth > 0 && requiredWidth > viewportWidth)
        {
            Document.PageWidth = requiredWidth;
        }
        else
        {
            Document.PageWidth = double.NaN;
        }
    }

    private static void OnErrorTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiRichTextBox richTextBox)
        {
            richTextBox.SetValue(HasErrorPropertyKey, !string.IsNullOrWhiteSpace(e.NewValue as string));
        }
    }

    private static void OnStatisticsAffectingPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiRichTextBox richTextBox)
        {
            richTextBox.UpdateStatistics();
        }
    }

    private static void OnTextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiRichTextBox richTextBox && !richTextBox._isSynchronizing)
        {
            string? newText = e.NewValue as string;
            if (richTextBox.GetPlainText() != (newText ?? string.Empty))
            {
                richTextBox.SetPlainText(newText);
            }
        }
    }

    private static void OnRtfPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiRichTextBox richTextBox && !richTextBox._isSynchronizing)
        {
            richTextBox.SetRtf(e.NewValue as string);
        }
    }

    private static void OnXamlTextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiRichTextBox richTextBox && !richTextBox._isSynchronizing)
        {
            richTextBox.SetXaml(e.NewValue as string);
        }
    }
}
