using System.Text.RegularExpressions;
using System.Windows.Documents;

namespace Zidimi.UI.Wpf.Controls.CodeBlock;

/// <summary>
/// Lightweight, high-performance syntax highlighter for code snippets in Zidimi controls.
/// </summary>
internal static class CodeBlockHighlighter
{
    private static readonly Brush KeywordBrush = CreateFrozenBrush("#569CD6");
    private static readonly Brush TypeBrush = CreateFrozenBrush("#4EC9B0");
    private static readonly Brush StringBrush = CreateFrozenBrush("#CE9178");
    private static readonly Brush CommentBrush = CreateFrozenBrush("#6A9955");
    private static readonly Brush NumberBrush = CreateFrozenBrush("#B5CEA8");
    private static readonly Brush TagBrush = CreateFrozenBrush("#569CD6");
    private static readonly Brush AttributeBrush = CreateFrozenBrush("#9CDCFE");
    private static readonly Brush DirectiveBrush = CreateFrozenBrush("#C586C0");
    private static readonly Brush VariableBrush = CreateFrozenBrush("#9CDCFE");
    private static readonly Brush DefaultTextBrush = CreateFrozenBrush("#D4D4D4");

    private static Brush CreateFrozenBrush(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFrom(hex)!;
        brush.Freeze();
        return brush;
    }

    internal readonly record struct CodeToken(string Text, Brush Foreground, bool IsBold = false);

    public static FlowDocument CreateDocument(
        string code,
        string? language,
        FontFamily fontFamily,
        double fontSize,
        Brush? fallbackForeground = null,
        bool wrapLines = false)
    {
        var textBrush = fallbackForeground ?? DefaultTextBrush;

        var doc = new FlowDocument
        {
            PagePadding = new Thickness(0),
            Background = Brushes.Transparent,
            FontFamily = fontFamily,
            FontSize = fontSize,
            LineHeight = 20,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };

        if (wrapLines)
        {
            doc.PageWidth = double.NaN;
        }

        doc.SetValue(System.Windows.Markup.XmlAttributeProperties.XmlSpaceProperty, "preserve");

        var paragraph = new Paragraph
        {
            Margin = new Thickness(0),
            Padding = new Thickness(0),
            LineHeight = 20,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };

        var tokens = Tokenize(code, language, textBrush);
        foreach (var token in tokens)
        {
            var run = new Run(token.Text)
            {
                Foreground = token.Foreground,
                FontWeight = token.IsBold ? FontWeights.SemiBold : FontWeights.Normal
            };
            paragraph.Inlines.Add(run);
        }

        doc.Blocks.Add(paragraph);
        return doc;
    }

    public static IReadOnlyList<CodeToken> Tokenize(string code, string? language, Brush? fallbackForeground = null)
    {
        var defaultBrush = fallbackForeground ?? DefaultTextBrush;
        if (string.IsNullOrEmpty(code))
            return [];

        // Normalize tabs to 4 spaces for uniform indentation
        code = code.Replace("\t", "    ");

        var normalizedLang = (language ?? string.Empty).Trim().ToLowerInvariant();

        try
        {
            return normalizedLang switch
            {
                "csharp" or "cs" or "c#" => TokenizeCSharp(code, defaultBrush),
                "json" => TokenizeJson(code, defaultBrush),
                "xml" or "html" or "xaml" or "svg" => TokenizeXml(code, defaultBrush),
                "javascript" or "typescript" or "js" or "ts" or "jsx" or "tsx" => TokenizeJavaScript(code, defaultBrush),
                "python" or "py" => TokenizePython(code, defaultBrush),
                "sql" or "tsql" => TokenizeSql(code, defaultBrush),
                "bash" or "sh" or "powershell" or "ps1" or "cmd" or "bat" or "shell" => TokenizeShell(code, defaultBrush),
                "css" or "scss" or "less" => TokenizeCss(code, defaultBrush),
                _ => [new CodeToken(code, defaultBrush)]
            };
        }
        catch
        {
            return [new CodeToken(code, defaultBrush)];
        }
    }

    private static IReadOnlyList<CodeToken> TokenizeCSharp(string code, Brush defaultBrush)
    {
        // Combined regex for C# syntax tokens
        const string pattern =
            @"(?<comment>//.*?$|/\*[\s\S]*?\*/)" +
            @"|(?<preprocessor>^\s*#[a-zA-Z]+.*?$)" +
            @"|(?<string>@""(?:""""|[^""])*""|\$@""(?:""""|[^""])*""|\$?""(?:\\.|[^\\""\r\n])*"")" +
            @"|(?<char>'(?:\\.|[^\\'\r\n])')" +
            @"|(?<keyword>\b(?:abstract|as|async|await|base|bool|break|byte|case|catch|char|checked|class|const|continue|decimal|default|delegate|do|double|else|enum|event|explicit|extern|false|finally|fixed|float|for|foreach|get|goto|if|implicit|in|init|int|interface|internal|is|lock|long|namespace|new|null|object|operator|out|override|params|private|protected|public|readonly|record|ref|return|sbyte|sealed|set|short|sizeof|stackalloc|static|string|struct|switch|this|throw|true|try|typeof|uint|ulong|unchecked|unsafe|ushort|using|var|virtual|void|volatile|while|yield)\b)" +
            @"|(?<type>\b[A-Z][a-zA-Z0-9_]*\b)" +
            @"|(?<number>\b\d+(?:\.\d+)?(?:[eE][+-]?\d+)?[fFdDmMuUlL]?\b|0[xX][0-9a-fA-F]+)";

        return MatchTokens(code, pattern, RegexOptions.Multiline, defaultBrush, match =>
        {
            if (match.Groups["comment"].Success) return (CommentBrush, false);
            if (match.Groups["preprocessor"].Success) return (DirectiveBrush, false);
            if (match.Groups["string"].Success || match.Groups["char"].Success) return (StringBrush, false);
            if (match.Groups["keyword"].Success) return (KeywordBrush, false);
            if (match.Groups["type"].Success) return (TypeBrush, false);
            if (match.Groups["number"].Success) return (NumberBrush, false);
            return (defaultBrush, false);
        });
    }

    private static IReadOnlyList<CodeToken> TokenizeJson(string code, Brush defaultBrush)
    {
        const string pattern =
            @"(?<key>""(?:\\.|[^\\""\r\n])*""\s*:)" +
            @"|(?<string>""(?:\\.|[^\\""\r\n])*"")" +
            @"|(?<keyword>\b(?:true|false|null)\b)" +
            @"|(?<number>-?\b\d+(?:\.\d+)?(?:[eE][+-]?\d+)?\b)";

        return MatchTokens(code, pattern, RegexOptions.None, defaultBrush, match =>
        {
            if (match.Groups["key"].Success) return (AttributeBrush, false);
            if (match.Groups["string"].Success) return (StringBrush, false);
            if (match.Groups["keyword"].Success) return (KeywordBrush, false);
            if (match.Groups["number"].Success) return (NumberBrush, false);
            return (defaultBrush, false);
        });
    }

    private static IReadOnlyList<CodeToken> TokenizeXml(string code, Brush defaultBrush)
    {
        const string pattern =
            @"(?<comment><!--[\s\S]*?-->)" +
            @"|(?<tag></?[a-zA-Z0-9_:\-]+(?:\s*/>|(?=\s|>)))" +
            @"|(?<attr>[a-zA-Z0-9_:\-]+(?=\s*=))" +
            @"|(?<value>""(?:\\.|[^\\""\r\n])*""|'(?:\\.|[^\\'\r\n])*')";

        return MatchTokens(code, pattern, RegexOptions.None, defaultBrush, match =>
        {
            if (match.Groups["comment"].Success) return (CommentBrush, false);
            if (match.Groups["tag"].Success) return (TagBrush, false);
            if (match.Groups["attr"].Success) return (AttributeBrush, false);
            if (match.Groups["value"].Success) return (StringBrush, false);
            return (defaultBrush, false);
        });
    }

    private static IReadOnlyList<CodeToken> TokenizeJavaScript(string code, Brush defaultBrush)
    {
        const string pattern =
            @"(?<comment>//.*?$|/\*[\s\S]*?\*/)" +
            @"|(?<string>`(?:\\.|[^`])*`|""(?:\\.|[^\\""\r\n])*""|'(?:\\.|[^\\'\r\n])*')" +
            @"|(?<keyword>\b(?:async|await|break|case|catch|class|const|continue|debugger|default|delete|do|else|export|extends|false|finally|for|from|function|if|import|in|instanceof|interface|let|new|null|of|return|super|switch|this|throw|true|try|typeof|type|undefined|var|void|while|with|yield)\b)" +
            @"|(?<type>\b[A-Z][a-zA-Z0-9_]*\b)" +
            @"|(?<number>\b\d+(?:\.\d+)?\b)";

        return MatchTokens(code, pattern, RegexOptions.Multiline, defaultBrush, match =>
        {
            if (match.Groups["comment"].Success) return (CommentBrush, false);
            if (match.Groups["string"].Success) return (StringBrush, false);
            if (match.Groups["keyword"].Success) return (KeywordBrush, false);
            if (match.Groups["type"].Success) return (TypeBrush, false);
            if (match.Groups["number"].Success) return (NumberBrush, false);
            return (defaultBrush, false);
        });
    }

    private static IReadOnlyList<CodeToken> TokenizePython(string code, Brush defaultBrush)
    {
        const string pattern =
            @"(?<comment>#.*?$)" +
            @"|(?<tripleString>""""""[\s\S]*?""""""|''''''[\s\S]*?'''''')" +
            @"|(?<string>[fFrRbBuU]?""(?:\\.|[^\\""\r\n])*""|[fFrRbBuU]?'(?:\\.|[^\\'\r\n])*')" +
            @"|(?<keyword>\b(?:and|as|assert|async|await|break|class|continue|def|del|elif|else|except|False|finally|for|from|global|if|import|in|is|lambda|None|nonlocal|not|or|pass|raise|return|True|try|while|with|yield|self)\b)" +
            @"|(?<type>\b[A-Z][a-zA-Z0-9_]*\b)" +
            @"|(?<number>\b\d+(?:\.\d+)?\b)";

        return MatchTokens(code, pattern, RegexOptions.Multiline, defaultBrush, match =>
        {
            if (match.Groups["comment"].Success) return (CommentBrush, false);
            if (match.Groups["tripleString"].Success || match.Groups["string"].Success) return (StringBrush, false);
            if (match.Groups["keyword"].Success) return (KeywordBrush, false);
            if (match.Groups["type"].Success) return (TypeBrush, false);
            if (match.Groups["number"].Success) return (NumberBrush, false);
            return (defaultBrush, false);
        });
    }

    private static IReadOnlyList<CodeToken> TokenizeSql(string code, Brush defaultBrush)
    {
        const string pattern =
            @"(?<comment>--.*?$|/\*[\s\S]*?\*/)" +
            @"|(?<string>'(?:''|[^'])*')" +
            @"|(?<keyword>\b(?:SELECT|FROM|WHERE|INSERT|INTO|UPDATE|DELETE|JOIN|INNER|LEFT|RIGHT|FULL|OUTER|ON|GROUP|BY|ORDER|HAVING|LIMIT|OFFSET|UNION|ALL|CREATE|TABLE|DROP|ALTER|ADD|CONSTRAINT|PRIMARY|KEY|FOREIGN|REFERENCES|DEFAULT|INDEX|VIEW|TRIGGER|PROCEDURE|FUNCTION|RETURNS|AS|BEGIN|END|IF|ELSE|WHILE|DECLARE|SET|EXEC|EXECUTE|CASE|WHEN|THEN|DISTINCT|COUNT|SUM|AVG|MIN|MAX|AND|OR|NOT|IN|IS|NULL|LIKE|BETWEEN|EXISTS|ASC|DESC)\b)" +
            @"|(?<number>\b\d+(?:\.\d+)?\b)";

        return MatchTokens(code, pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline, defaultBrush, match =>
        {
            if (match.Groups["comment"].Success) return (CommentBrush, false);
            if (match.Groups["string"].Success) return (StringBrush, false);
            if (match.Groups["keyword"].Success) return (KeywordBrush, false);
            if (match.Groups["number"].Success) return (NumberBrush, false);
            return (defaultBrush, false);
        });
    }

    private static IReadOnlyList<CodeToken> TokenizeShell(string code, Brush defaultBrush)
    {
        const string pattern =
            @"(?<comment>#.*?$)" +
            @"|(?<string>""(?:\\.|[^\\""\r\n])*""|'(?:\\.|[^\\'\r\n])*')" +
            @"|(?<variable>\$[a-zA-Z0-9_]+|\$\{[a-zA-Z0-9_]+\})" +
            @"|(?<keyword>\b(?:if|then|else|elif|fi|case|esac|for|while|until|do|done|in|function|select|time|return|exit|echo|export|local|read|sudo|chmod|chown|mkdir|rm|cp|mv|touch|grep|curl|wget)\b)" +
            @"|(?<param>-[a-zA-Z0-9_\-]+)";

        return MatchTokens(code, pattern, RegexOptions.Multiline, defaultBrush, match =>
        {
            if (match.Groups["comment"].Success) return (CommentBrush, false);
            if (match.Groups["string"].Success) return (StringBrush, false);
            if (match.Groups["variable"].Success) return (VariableBrush, false);
            if (match.Groups["keyword"].Success) return (KeywordBrush, false);
            if (match.Groups["param"].Success) return (AttributeBrush, false);
            return (defaultBrush, false);
        });
    }

    private static IReadOnlyList<CodeToken> TokenizeCss(string code, Brush defaultBrush)
    {
        const string pattern =
            @"(?<comment>/\*[\s\S]*?\*/)" +
            @"|(?<string>""(?:\\.|[^\\""\r\n])*""|'(?:\\.|[^\\'\r\n])*')" +
            @"|(?<prop>[a-zA-Z0-9_\-]+(?=\s*:))" +
            @"|(?<selector>[.#]?[a-zA-Z0-9_\-]+(?=\s*\{))" +
            @"|(?<unit>\b\d+(?:\.\d+)?(?:px|rem|em|%|vh|vw|pt|s|ms)?\b)" +
            @"|(?<color>#[0-9a-fA-F]{3,8}\b)";

        return MatchTokens(code, pattern, RegexOptions.None, defaultBrush, match =>
        {
            if (match.Groups["comment"].Success) return (CommentBrush, false);
            if (match.Groups["string"].Success) return (StringBrush, false);
            if (match.Groups["prop"].Success) return (AttributeBrush, false);
            if (match.Groups["selector"].Success) return (TagBrush, false);
            if (match.Groups["unit"].Success || match.Groups["color"].Success) return (NumberBrush, false);
            return (defaultBrush, false);
        });
    }

    private static IReadOnlyList<CodeToken> MatchTokens(
        string code,
        string pattern,
        RegexOptions options,
        Brush defaultBrush,
        Func<Match, (Brush Brush, bool IsBold)> classifier)
    {
        var tokens = new List<CodeToken>();
        var regex = new Regex(pattern, options | RegexOptions.Compiled);
        int lastIndex = 0;

        foreach (Match match in regex.Matches(code))
        {
            if (match.Index > lastIndex)
            {
                tokens.Add(new CodeToken(code[lastIndex..match.Index], defaultBrush));
            }

            var (brush, isBold) = classifier(match);
            tokens.Add(new CodeToken(match.Value, brush, isBold));
            lastIndex = match.Index + match.Length;
        }

        if (lastIndex < code.Length)
        {
            tokens.Add(new CodeToken(code[lastIndex..], defaultBrush));
        }

        return tokens;
    }
}
