using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Zidimi.UI.Wpf.Controls.RichTextBox;

namespace Zidimi.UI.Wpf.Tests;

public sealed class RichTextBoxTests
{
    [Fact]
    public async Task RichTextBox_Defaults_AreInitializedProperly()
    {
        await StaTestHost.RunAsync(() =>
        {
            var control = new ZidimiRichTextBox();

            Assert.Equal(string.Empty, control.Header);
            Assert.Equal(string.Empty, control.Placeholder);
            Assert.Equal(string.Empty, control.HelperText);
            Assert.Equal(string.Empty, control.ErrorText);
            Assert.False(control.HasError);
            Assert.False(control.HasDocument);
            Assert.False(control.ShowToolbar);
            Assert.False(control.ShowCharacterCount);
            Assert.False(control.ShowClearButton);
            Assert.Equal(0, control.CharacterCount);
            Assert.Equal(0, control.WordCount);
            Assert.Equal(0, control.MaxCharacters);
            Assert.False(control.IsOverMaxCharacters);
            Assert.Equal(new CornerRadius(6), control.CornerRadius);
        });
    }

    [Fact]
    public async Task RichTextBox_SettingText_SynchronizesDocumentAndStatistics()
    {
        await StaTestHost.RunAsync(() =>
        {
            var control = new ZidimiRichTextBox();
            control.Text = "Hello Zidimi WPF RichTextBox!";

            Assert.True(control.HasDocument);
            Assert.Equal("Hello Zidimi WPF RichTextBox!", control.GetPlainText());
            Assert.Equal(29, control.CharacterCount);
            Assert.Equal(4, control.WordCount);
            Assert.Contains("4 words", control.CountSummary);
            Assert.Contains("29 chars", control.CountSummary);
        });
    }

    [Fact]
    public async Task RichTextBox_ErrorText_TogglesHasErrorState()
    {
        await StaTestHost.RunAsync(() =>
        {
            var control = new ZidimiRichTextBox();
            Assert.False(control.HasError);

            control.ErrorText = "Required input field";
            Assert.True(control.HasError);

            control.ErrorText = string.Empty;
            Assert.False(control.HasError);
        });
    }

    [Fact]
    public async Task RichTextBox_Clear_EmptiesDocumentAndResetsStatistics()
    {
        await StaTestHost.RunAsync(() =>
        {
            var control = new ZidimiRichTextBox { Text = "Temporary content for test" };
            Assert.True(control.HasDocument);
            Assert.True(control.CharacterCount > 0);

            control.Clear();

            Assert.False(control.HasDocument);
            Assert.Equal(0, control.CharacterCount);
            Assert.Equal(0, control.WordCount);
            Assert.Equal(string.Empty, control.Text);
            Assert.Equal(string.Empty, control.GetPlainText());
        });
    }

    [Fact]
    public async Task RichTextBox_MaxCharacters_UpdatesOverLimitStatus()
    {
        await StaTestHost.RunAsync(() =>
        {
            var control = new ZidimiRichTextBox
            {
                MaxCharacters = 10,
                Text = "Under"
            };

            Assert.False(control.IsOverMaxCharacters);
            Assert.Equal("5 / 10 chars", control.CountSummary);

            control.Text = "This text exceeds ten characters";
            Assert.True(control.IsOverMaxCharacters);
            Assert.Equal("32 / 10 chars", control.CountSummary);
        });
    }

    [Fact]
    public async Task RichTextBox_RtfAndXaml_CanBeRetrievedAndSynchronized()
    {
        await StaTestHost.RunAsync(() =>
        {
            var control = new ZidimiRichTextBox { Text = "Rich text formatting test" };

            string rtf = control.GetRtf();
            string xaml = control.GetXaml();

            Assert.False(string.IsNullOrWhiteSpace(rtf));
            Assert.False(string.IsNullOrWhiteSpace(xaml));
            Assert.Contains("Rich text formatting test", xaml);

            var secondControl = new ZidimiRichTextBox();
            secondControl.SetRtf(rtf);
            Assert.Equal("Rich text formatting test", secondControl.GetPlainText());
        });
    }

    [Fact]
    public async Task RichTextBox_ApplyTemplate_ResolvesTemplateParts()
    {
        await StaTestHost.RunAsync(() =>
        {
            var host = new Grid();
            host.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml") });
            host.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml") });

            var control = new ZidimiRichTextBox
            {
                Header = "Notes",
                Placeholder = "Write something...",
                HelperText = "Markdown supported",
                ShowToolbar = true,
                ShowCharacterCount = true,
                ShowClearButton = true,
                Text = "Sample note content"
            };

            host.Children.Add(control);
            control.ApplyTemplate();

            var contentHost = control.Template.FindName(ZidimiRichTextBox.PartContentHost, control);
            var clearButton = control.Template.FindName(ZidimiRichTextBox.PartClearButton, control);
            var placeholder = control.Template.FindName(ZidimiRichTextBox.PartPlaceholder, control);
            var toolbar = control.Template.FindName("PART_Toolbar", control);
            var footer = control.Template.FindName("PART_Footer", control);

            Assert.NotNull(contentHost);
            Assert.NotNull(clearButton);
            Assert.NotNull(placeholder);
            Assert.NotNull(toolbar);
            Assert.NotNull(footer);
        });
    }

    [Fact]
    public async Task RichTextBox_WhenConstrainedBySize_EnablesScrollBarsInsteadOfClipping()
    {
        await StaTestHost.RunAsync(() =>
        {
            var host = new Grid();
            host.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml") });
            host.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml") });

            var control = new ZidimiRichTextBox
            {
                Width = 250,
                Height = 120,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Text = "Line 1\nLine 2\nLine 3\nLine 4\nLine 5\nLine 6\nLine 7\nLine 8\nLine 9\nLine 10\nVeryLongWordThatExceedsTheWidthOfTheControlWithoutAnySpaces12345678901234567890"
            };

            host.Children.Add(control);
            control.ApplyTemplate();
            var scrollViewer = control.Template.FindName(ZidimiRichTextBox.PartContentHost, control) as ScrollViewer;
            Assert.NotNull(scrollViewer);
            scrollViewer.ApplyTemplate();

            host.Measure(new Size(250, 120));
            host.Arrange(new Rect(0, 0, 250, 120));
            control.UpdateLayout();

            Assert.True(scrollViewer.ScrollableHeight > 0, 
                $"Expected ScrollableHeight > 0, but was {scrollViewer.ScrollableHeight}");
            Assert.True(scrollViewer.ScrollableWidth > 0,
                $"Expected ScrollableWidth > 0, but was {scrollViewer.ScrollableWidth}");
        });
    }
}
