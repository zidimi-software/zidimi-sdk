using System.Windows;
using System.Windows.Controls;
using Zidimi.UI.Wpf.Controls.CodeBlock;

namespace Zidimi.UI.Wpf.Tests;

public sealed class CodeBlockTests
{
    private static ResourceDictionary Load(string uri)
        => new() { Source = new Uri(uri, UriKind.Absolute) };

    [Fact]
    public async Task CodeBlock_InitialState_HasExpectedDefaults()
    {
        await StaTestHost.RunAsync(() =>
        {
            var codeBlock = new ZidimiCodeBlock();

            Assert.Equal(string.Empty, codeBlock.Code);
            Assert.Equal(string.Empty, codeBlock.CodeLanguage);
            Assert.Equal(string.Empty, codeBlock.Title);
            Assert.True(codeBlock.ShowLineNumbers);
            Assert.True(codeBlock.ShowHeader);
            Assert.True(codeBlock.ShowCopyButton);
            Assert.False(codeBlock.WrapLines);
            Assert.True(codeBlock.IsReadOnly);
            Assert.True(codeBlock.SyntaxHighlightingEnabled);
            Assert.Equal(new CornerRadius(8), codeBlock.CornerRadius);
            Assert.Equal(0, codeBlock.LineCount);
            Assert.Equal(string.Empty, codeBlock.LineNumbers);
            Assert.False(codeBlock.CanCopy);
            Assert.False(codeBlock.IsCopied);
            Assert.NotNull(codeBlock.CopyCommand);
            Assert.False(codeBlock.CopyCommand.CanExecute(null));
        });
    }

    [Fact]
    public async Task CodeBlock_CodeChange_UpdatesLineCountAndNumbers()
    {
        await StaTestHost.RunAsync(() =>
        {
            var codeBlock = new ZidimiCodeBlock();

            codeBlock.Code = "var a = 1;\nvar b = 2;\nvar c = 3;";

            Assert.Equal(3, codeBlock.LineCount);
            Assert.True(codeBlock.CanCopy);
            Assert.True(codeBlock.CopyCommand.CanExecute(null));
            Assert.Contains("1", codeBlock.LineNumbers);
            Assert.Contains("2", codeBlock.LineNumbers);
            Assert.Contains("3", codeBlock.LineNumbers);

            // Empty code resets line count and CanCopy
            codeBlock.Code = string.Empty;
            Assert.Equal(0, codeBlock.LineCount);
            Assert.Equal(string.Empty, codeBlock.LineNumbers);
            Assert.False(codeBlock.CanCopy);
            Assert.False(codeBlock.CopyCommand.CanExecute(null));
        });
    }

    [Fact]
    public async Task CodeBlock_CopyToClipboard_RaisesCopiedEventAndSetsIsCopied()
    {
        await StaTestHost.RunAsync(() =>
        {
            var codeBlock = new ZidimiCodeBlock { Code = "Console.WriteLine(\"Hello\");" };
            bool copiedEventRaised = false;
            codeBlock.Copied += (s, e) => copiedEventRaised = true;

            codeBlock.CopyToClipboard();

            Assert.True(copiedEventRaised);
            Assert.True(codeBlock.IsCopied);
        });
    }

    [Fact]
    public async Task CodeBlock_TemplateApplication_ResolvesTemplateParts()
    {
        await StaTestHost.RunAsync(() =>
        {
            var host = new Grid();
            host.Resources.MergedDictionaries.Add(Load("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml"));
            host.Resources.MergedDictionaries.Add(Load("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml"));

            var codeBlock = new ZidimiCodeBlock
            {
                Code = "public class Person {\n    public string Name { get; set; }\n}",
                CodeLanguage = "csharp",
                Title = "Person.cs"
            };

            host.Children.Add(codeBlock);
            codeBlock.ApplyTemplate();

            var richTextBox = codeBlock.Template.FindName(ZidimiCodeBlock.PartRichTextBox, codeBlock) as RichTextBox;
            var lineNumbers = codeBlock.Template.FindName(ZidimiCodeBlock.PartLineNumbers, codeBlock) as TextBlock;
            var copyButton = codeBlock.Template.FindName(ZidimiCodeBlock.PartCopyButton, codeBlock) as System.Windows.Controls.Button;

            Assert.NotNull(richTextBox);
            Assert.NotNull(lineNumbers);
            Assert.NotNull(copyButton);

            codeBlock.Measure(new Size(800, 400));
            codeBlock.Arrange(new Rect(0, 0, 800, 400));

            Assert.Equal(3, codeBlock.LineCount);
        });
    }

    [Theory]
    [InlineData("csharp", "using System;\nnamespace App;\npublic class Test { int x = 42; }")]
    [InlineData("json", "{\n  \"name\": \"Zidimi\",\n  \"version\": 1.0,\n  \"active\": true\n}")]
    [InlineData("xml", "<root attribute=\"value\"><!-- comment --><child/></root>")]
    [InlineData("javascript", "const x = 10;\nfunction test() { return true; }")]
    [InlineData("python", "def calculate(x):\n    # compute\n    return x * 2")]
    [InlineData("sql", "SELECT id, name FROM users WHERE active = 1;")]
    [InlineData("bash", "#!/bin/bash\necho \"Hello $USER\"")]
    [InlineData("css", ".header { color: #ffffff; font-size: 14px; }")]
    [InlineData("unknown", "plain text without highlighting")]
    public void CodeBlockHighlighter_TokenizesWithoutException(string language, string code)
    {
        var tokens = CodeBlockHighlighter.Tokenize(code, language);
        Assert.NotEmpty(tokens);

        // All characters should be preserved in tokens
        var reconstructed = string.Concat(tokens.Select(t => t.Text));
        var expectedNormalized = code.Replace("\t", "    ");
        Assert.Equal(expectedNormalized, reconstructed);
    }
}
