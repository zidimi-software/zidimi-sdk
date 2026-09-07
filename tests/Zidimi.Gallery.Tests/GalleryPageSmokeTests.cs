using System.Windows;
using Zidimi.Gallery.Pages;

namespace Zidimi.Gallery.Tests;

public sealed class GalleryPageSmokeTests
{
    [Fact]
    public async Task AllGalleryPages_CanBeInstantiated()
    {
        await StaTestHost.RunAsync(() =>
        {
            var overview = new OverviewPage();
            Assert.NotNull(overview);

            var buttons = new ButtonsPage();
            Assert.NotNull(buttons);

            var inputs = new BasicInputsPage();
            Assert.NotNull(inputs);

            var text = new TextInputsPage();
            Assert.NotNull(text);

            var collections = new CollectionsPage();
            Assert.NotNull(collections);

            var dialogs = new DialogsPopupsPage();
            Assert.NotNull(dialogs);

            var feedback = new StatusFeedbackPage();
            Assert.NotNull(feedback);

            var layout = new LayoutNavigationPage();
            Assert.NotNull(layout);

            var media = new MediaChartsPage();
            Assert.NotNull(media);

            var tokens = new DesignTokensPage();
            Assert.NotNull(tokens);

            var icons = new IconsPage();
            Assert.NotNull(icons);
        });
    }

    [Fact]
    public async Task GalleryPages_ControlExamples_CodeHasNewlines()
    {
        await StaTestHost.RunAsync(() =>
        {
            var pages = new DependencyObject[]
            {
                new MediaChartsPage(),
                new TextInputsPage(),
                new ButtonsPage(),
                new StatusFeedbackPage(),
                new OverviewPage(),
                new BasicInputsPage(),
                new CollectionsPage(),
                new LayoutNavigationPage(),
                new DialogsPopupsPage(),
                new DesignTokensPage()
            };

            foreach (var page in pages)
            {
                var examples = FindLogicalChildren<Zidimi.Gallery.Controls.ControlExample>(page).ToList();
                Assert.NotEmpty(examples);

                var multilineExample = examples.FirstOrDefault(e => e.Code.Contains('\n'));
                Assert.True(multilineExample != null, $"Page {page.GetType().Name} should have multiline code examples.");
            }
        });
    }

    [Fact]
    public void ControlExample_NormalizeCode_TrimsCommonIndentAndEmptyLines()
    {
        var raw = "\r\n    <btn:Button Content=\"Ok\"/>\r\n    <btn:Button Content=\"Cancel\"/>\r\n";
        var normalized = Zidimi.Gallery.Controls.ControlExample.NormalizeCode(raw);
        Assert.Equal("<btn:Button Content=\"Ok\"/>\n<btn:Button Content=\"Cancel\"/>", normalized.Replace("\r\n", "\n"));
    }

    private static IEnumerable<T> FindLogicalChildren<T>(DependencyObject depObj) where T : DependencyObject
    {
        if (depObj == null) yield break;
        foreach (object rawChild in LogicalTreeHelper.GetChildren(depObj))
        {
            if (rawChild is DependencyObject child)
            {
                if (child is T match) yield return match;
                foreach (T grandChild in FindLogicalChildren<T>(child))
                    yield return grandChild;
            }
        }
    }
}
