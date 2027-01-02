using System;
using System.ComponentModel;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Input;

/// <summary>
/// Read-only themed viewer that renders a simple Markdown subset:
/// headings, bold, italic, inline code, fenced code blocks, bullet lists and horizontal rules.
/// </summary>
[ToolboxBitmap(typeof(RichTextBox))]
public class ZMarkdownView : RichTextBox
{
    private string _markdown = "";
    private bool _subscribed;
    private event EventHandler<ThemeChangedEventArgs>? _themeHandler;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZMarkdownView"/> class.
    /// </summary>
    public ZMarkdownView()
    {
        BorderStyle = BorderStyle.None;
        ReadOnly = true;
        DetectUrls = true;
        ScrollBars = RichTextBoxScrollBars.Vertical;
        Font = new Font("Segoe UI", 10f, FontStyle.Regular, GraphicsUnit.Point);
    }

    /// <summary>Gets or sets the Markdown source text.</summary>
    [Category("Behavior"), DefaultValue("")]
    [Description("Markdown text to render.")]
    public string Markdown
    {
        get => _markdown;
        set
        {
            _markdown = value ?? "";
            Render();
        }
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Render();
        if (!_subscribed)
        {
            _subscribed = true;
            _themeHandler = (_, _) =>
            {
                if (IsDisposed) return;
                Render();
            };
            ZidimiStyle.ThemeChanged += _themeHandler;
        }
    }

    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (_subscribed)
        {
            _subscribed = false;
            if (_themeHandler != null) ZidimiStyle.ThemeChanged -= _themeHandler;
        }
        base.OnHandleDestroyed(e);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && _subscribed)
        {
            _subscribed = false;
            if (_themeHandler != null) ZidimiStyle.ThemeChanged -= _themeHandler;
        }
        base.Dispose(disposing);
    }

    private void Render()
    {
        if (!IsHandleCreated) return;
        try
        {
            Rtf = MarkdownToRtf(_markdown);
        }
        catch
        {
            // Fall back to plain text when the generated RTF is rejected.
            Text = _markdown;
        }
    }

    private static string MarkdownToRtf(string markdown)
    {
        Color text = ZidimiStyle.TextPrimary;
        Color accent = ZidimiStyle.Primary;
        Color secondary = ZidimiStyle.TextSecondary;
        Color codeBack = ZidimiStyle.BackgroundTertiary;

        var sb = new StringBuilder();
        sb.Append(@"{\rtf1\ansi\ansicpg1252\deff0{\fonttbl{\f0\fnil Segoe UI;}{\f1\fmodern Consolas;}}");
        sb.Append(@"{\colortbl;");
        sb.Append(ColorEntry(text));
        sb.Append(ColorEntry(accent));
        sb.Append(ColorEntry(secondary));
        sb.Append(ColorEntry(codeBack));
        sb.Append("}\n");

        string[] lines = markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        bool inCodeBlock = false;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            string trimmed = line.TrimStart();

            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                inCodeBlock = !inCodeBlock;
                continue;
            }

            if (inCodeBlock)
            {
                sb.Append(@"{\f1\cf1\highlight4 ").Append(Escape(line)).Append(@"}\par" + "\n");
                continue;
            }

            if (trimmed.Length == 0)
            {
                sb.Append(@"\par" + "\n");
                continue;
            }

            if (trimmed.StartsWith("### ", StringComparison.Ordinal))
            {
                sb.Append(@"{\fs26\b\cf2 ").Append(Inline(trimmed.Substring(4))).Append(@"}\par" + "\n");
            }
            else if (trimmed.StartsWith("## ", StringComparison.Ordinal))
            {
                sb.Append(@"{\fs30\b\cf2 ").Append(Inline(trimmed.Substring(3))).Append(@"}\par" + "\n");
            }
            else if (trimmed.StartsWith("# ", StringComparison.Ordinal))
            {
                sb.Append(@"{\fs36\b\cf2 ").Append(Inline(trimmed.Substring(2))).Append(@"}\par" + "\n");
            }
            else if (trimmed.StartsWith("---", StringComparison.Ordinal) || trimmed.StartsWith("***", StringComparison.Ordinal))
            {
                sb.Append(@"{\cf3 ________________________________________________}\par" + "\n");
            }
            else if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal))
            {
                sb.Append(@"\tab {\cf2 \u8226?} ").Append(Inline(trimmed.Substring(2))).Append(@"\par" + "\n");
            }
            else if (trimmed.StartsWith("> ", StringComparison.Ordinal))
            {
                sb.Append(@"{\i\cf3 ").Append(Inline(trimmed.Substring(2))).Append(@"}\par" + "\n");
            }
            else
            {
                sb.Append(Inline(trimmed)).Append(@"\par" + "\n");
            }
        }

        sb.Append('}');
        return sb.ToString();
    }

    private static string ColorEntry(Color color)
    {
        return "\\red" + color.R + "\\green" + color.G + "\\blue" + color.B + ";";
    }

    private static string Inline(string text)
    {
        var sb = new StringBuilder();
        int i = 0;
        while (i < text.Length)
        {
            if (i + 1 < text.Length && text[i] == '*' && text[i + 1] == '*')
            {
                int end = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (end > 0)
                {
                    sb.Append(@"{\b ").Append(Escape(text.Substring(i + 2, end - i - 2))).Append('}');
                    i = end + 2;
                    continue;
                }
            }
            else if (text[i] == '*' || text[i] == '_')
            {
                char marker = text[i];
                int end = text.IndexOf(marker, i + 1);
                if (end > i + 1)
                {
                    sb.Append(@"{\i ").Append(Escape(text.Substring(i + 1, end - i - 1))).Append('}');
                    i = end + 1;
                    continue;
                }
            }
            else if (text[i] == '`')
            {
                int end = text.IndexOf('`', i + 1);
                if (end > i + 1)
                {
                    sb.Append(@"{\f1\cf1\highlight4 ").Append(Escape(text.Substring(i + 1, end - i - 1))).Append('}');
                    i = end + 1;
                    continue;
                }
            }

            sb.Append(Escape(text[i].ToString()));
            i++;
        }
        return sb.ToString();
    }

    private static string Escape(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char ch in text)
        {
            if (ch == '\\' || ch == '{' || ch == '}') sb.Append('\\').Append(ch);
            else if (ch == '\t') sb.Append(@"\tab ");
            else if (ch > 127) sb.Append(@"\u").Append((int)(short)ch).Append('?');
            else sb.Append(ch);
        }
        return sb.ToString();
    }
}
