using System.Windows;
using System.Windows.Markup;

[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,
    ResourceDictionaryLocation.SourceAssembly)]

//
// One XML namespace for the whole library: any view can write
//   xmlns:z="http://schemas.zidimi.com/wpf"
// and reach every control, converter and animation layer.
//
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Animations")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ActionCard")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Badge")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Breadcrumb")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Button")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Card")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Carousel")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Chart")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.CheckBox")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Clock")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.CodeBlock")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ComboBox")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.DataGrid")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Divider")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.DropZone")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.EmptyState")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Expander")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.GlassPanel")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.HyperlinkButton")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ImageView")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.InfoBar")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ListView")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Menu")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.MessageBox")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ModalDialog")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.NotificationBadge")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.NotifyIcon")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.NumberBox")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.OtpBox")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Pagination")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.PasswordBox")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ProgressBar")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ProgressButton")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ProgressRing")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.RadioButton")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Rating")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.RichTextBox")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ScrollBar")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ScrollViewer")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.SearchBox")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.SegmentedControl")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Skeleton")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Slider")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.StatCard")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.TabControl")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.TextBox")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Timeline")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ToastPopup")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ToggleSwitch")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.ToolTip")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.TransitionHost")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.TrayPopup")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.TreeView")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Controls.Window")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Converters")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Helpers")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Services.Dialogs")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Services.Localization")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Services.Themes")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Shell.Browsers")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Shell.Icons")]
[assembly: XmlnsDefinition(Zidimi.UI.Wpf.Xmlns.Uri, "Zidimi.UI.Wpf.Shell.Localization")]

namespace Zidimi.UI.Wpf
{
    /// <summary>XML namespace uri shared by every Zidimi.UI.Wpf control namespace.</summary>
    public static class Xmlns
    {
        public const string Uri = "http://schemas.zidimi.com/wpf";
    }
}
