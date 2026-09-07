using System.Windows;
using System.Windows.Controls;
using Zidimi.UI.Wpf.Controls.Button;
using Zidimi.UI.Wpf.Controls.PasswordBox;
using Zidimi.UI.Wpf.Controls.Window;

namespace Zidimi.UI.Wpf.Tests;

public sealed class ResourceSmokeTests
{
    [Fact]
    public async Task AggregatedDictionaries_Load_AndWindowTemplateResolvesResources()
    {
        await StaTestHost.RunAsync(() =>
        {
            var dark = Load("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml");
            var zidimi = Load("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml");
            Assert.NotNull(zidimi["Icon.Chrome.Minimize"]);
            Assert.IsType<Style>(zidimi["ZidimiWindowStyle"]);
            Assert.NotNull(zidimi[typeof(Zidimi.UI.Wpf.Shell.Browsers.BrowseFileFolderModalDialog)]);

            var window = new ZidimiWindow();
            window.Resources.MergedDictionaries.Add(dark);
            window.Resources.MergedDictionaries.Add(zidimi);
            window.Width = 800;
            window.Height = 600;

            window.ApplyTemplate();
            window.Measure(new Size(800, 600));
            window.Arrange(new Rect(0, 0, 800, 600));

            Assert.NotNull(window.Template);
        });
    }

    [Fact]
    public async Task PasswordBox_TemplateSynchronizesExternalPasswordAndRevealState()
    {
        await StaTestHost.RunAsync(() =>
        {
            var host = new Grid();
            host.Resources.MergedDictionaries.Add(Load("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml"));
            host.Resources.MergedDictionaries.Add(Load("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml"));

            var control = new ZidimiPasswordBox { Password = "first" };
            host.Children.Add(control);
            control.ApplyTemplate();

            var hidden = Assert.IsType<PasswordBox>(control.Template.FindName("PART_PasswordBox", control));
            var revealed = Assert.IsType<TextBox>(control.Template.FindName("PART_RevealBox", control));
            Assert.Equal("first", hidden.Password);

            control.Password = "second";
            control.IsPasswordRevealed = true;

            Assert.Equal("second", hidden.Password);
            Assert.Equal("second", revealed.Text);
            Assert.Equal(Visibility.Visible, revealed.Visibility);
            Assert.Equal(Visibility.Collapsed, hidden.Visibility);
        });
    }


    [Fact]
    public async Task AllPublicZidimiFrameworkElements_CanBeConstructedAndApplyTheirTemplates()
    {
        await StaTestHost.RunAsync(() =>
        {
            Type[] elementTypes = typeof(ZidimiButton).Assembly.GetTypes()
                .Where(type => type.IsPublic
                    && !type.IsAbstract
                    && type.Namespace != null
                    && type.Namespace.StartsWith("Zidimi.UI.Wpf.Controls", StringComparison.Ordinal)
                    && type.Name.StartsWith("Zidimi", StringComparison.Ordinal)
                    && typeof(FrameworkElement).IsAssignableFrom(type)
                    && type.GetConstructor(Type.EmptyTypes) != null)
                .OrderBy(type => type.FullName, StringComparer.Ordinal)
                .ToArray();

            Assert.True(elementTypes.Length >= 40, $"Expected the Zidimi control surface, found only {elementTypes.Length} framework elements.");

            foreach (Type type in elementTypes)
            {
                FrameworkElement element;
                try
                {
                    element = Assert.IsAssignableFrom<FrameworkElement>(Activator.CreateInstance(type));
                    element.Resources.MergedDictionaries.Add(Load("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml"));
                    element.Resources.MergedDictionaries.Add(Load("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml"));
                    element.ApplyTemplate();

                    // Windows and popup-backed controls own their presentation roots. Ordinary controls
                    // can additionally run through a layout pass so template resource lookups are materialized.
                    if (element is not Window && element is not System.Windows.Controls.Primitives.Popup)
                    {
                        element.Measure(new Size(900, 700));
                        element.Arrange(new Rect(0, 0, Math.Max(1, element.DesiredSize.Width), Math.Max(1, element.DesiredSize.Height)));
                    }
                }
                catch (Exception exception)
                {
                    throw new InvalidOperationException($"WPF smoke test failed for {type.FullName}.", exception);
                }
            }
        });
    }

    private static ResourceDictionary Load(string uri)
        => new() { Source = new Uri(uri, UriKind.Absolute) };
}
