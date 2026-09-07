using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Zidimi.Gallery.Controls;

[TemplatePart(Name = ToggleButtonPartName, Type = typeof(ButtonBase))]
public class ControlExample : ContentControl
{
    private const string ToggleButtonPartName = "PART_CodeToggleBtn";

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ControlExample),
            new FrameworkPropertyMetadata(new CornerRadius(10), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(ControlExample),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(
            nameof(Description),
            typeof(string),
            typeof(ControlExample),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty CodeProperty =
        DependencyProperty.Register(
            nameof(Code),
            typeof(string),
            typeof(ControlExample),
            new PropertyMetadata(string.Empty, null, CoerceCode));

    public static readonly DependencyProperty CodeLanguageProperty =
        DependencyProperty.Register(
            nameof(CodeLanguage),
            typeof(string),
            typeof(ControlExample),
            new PropertyMetadata("xaml"));

    public static readonly DependencyProperty IsCodeExpandedProperty =
        DependencyProperty.Register(
            nameof(IsCodeExpanded),
            typeof(bool),
            typeof(ControlExample),
            new PropertyMetadata(false));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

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

    public bool IsCodeExpanded
    {
        get => (bool)GetValue(IsCodeExpandedProperty);
        set => SetValue(IsCodeExpandedProperty, value);
    }

    static ControlExample()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ControlExample),
            new FrameworkPropertyMetadata(typeof(ControlExample)));
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (GetTemplateChild(ToggleButtonPartName) is ButtonBase toggleBtn)
        {
            toggleBtn.Click += (_, _) => IsCodeExpanded = !IsCodeExpanded;
        }
    }

    private static object CoerceCode(DependencyObject d, object baseValue)
    {
        if (baseValue is string text)
        {
            return NormalizeCode(text);
        }
        return baseValue;
    }

    internal static string NormalizeCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return string.Empty;

        var normalized = code.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = normalized.Split('\n');

        int start = 0;
        while (start < lines.Length && string.IsNullOrWhiteSpace(lines[start]))
            start++;

        int end = lines.Length - 1;
        while (end >= start && string.IsNullOrWhiteSpace(lines[end]))
            end--;

        if (start > end)
            return string.Empty;

        int minIndent = int.MaxValue;
        for (int i = start; i <= end; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
                continue;

            int indent = 0;
            while (indent < line.Length && line[indent] == ' ')
                indent++;

            if (indent < minIndent)
                minIndent = indent;
        }

        if (minIndent == int.MaxValue)
            minIndent = 0;

        var sb = new StringBuilder();
        for (int i = start; i <= end; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
            {
                sb.AppendLine();
            }
            else
            {
                sb.AppendLine(line.Length >= minIndent ? line[minIndent..] : line);
            }
        }

        return sb.ToString().TrimEnd();
    }
}
