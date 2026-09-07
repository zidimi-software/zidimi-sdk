using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Zidimi.UI.Wpf.Controls.TrayPopup;

public partial class ZidimiTrayPopup : Popup
{
    // A Popup is hosted in its own native window. Application-level DynamicResource
    // invalidation can therefore lag behind the main WPF visual tree after a runtime
    // theme swap. Snapshot the active palette into the popup surface before each show
    // so every tray color comes from the same theme generation.
    private static readonly string[] ThemeBrushKeys =
    [
        "SurfaceBrush",
        "SurfaceSecondaryBrush",
        "BorderBrush",
        "TextPrimaryBrush",
        "AccentSoftBrush",
        "AccentForegroundBrush",
        "DangerBrush"
    ];

    public event EventHandler? OpenRequested;
    public event EventHandler? AboutRequested;
    public event EventHandler? ExitRequested;

    public ZidimiTrayPopup()
    {
        InitializeComponent();
        RefreshThemeResources();
    }

    public void SetLabels(string openText, string aboutText, string exitText)
    {
        OpenText.Text = openText;
        AboutText.Text = aboutText;
        ExitText.Text = exitText;
    }

    public void ShowAtCursor()
    {
        // Popup is a separate native presentation source. Refresh its local palette
        // every time it opens so a Light <-> Dark switch cannot leave stale brushes.
        RefreshThemeResources();

        // Reopen so MousePoint placement is recalculated for the current cursor.
        IsOpen = false;
        IsOpen = true;
    }

    public bool ContainsScreenPoint(int x, int y)
    {
        if (!IsOpen || !PopupSurface.IsVisible || PopupSurface.ActualWidth <= 0 || PopupSurface.ActualHeight <= 0)
            return false;

        try
        {
            var topLeft = PopupSurface.PointToScreen(new Point(0, 0));
            var bottomRight = PopupSurface.PointToScreen(
                new Point(PopupSurface.ActualWidth, PopupSurface.ActualHeight));

            return x >= topLeft.X && x < bottomRight.X &&
                   y >= topLeft.Y && y < bottomRight.Y;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private void RefreshThemeResources()
    {
        var application = Application.Current;
        if (application is null)
            return;

        // Put the active brushes on PopupSurface itself. Descendants resolve their
        // DynamicResource values here first, so background, text, hover, icon and
        // danger colors always belong to one coherent palette.
        foreach (var key in ThemeBrushKeys)
        {
            var value = application.TryFindResource(key);
            if (value is not null)
                PopupSurface.Resources[key] = value;
        }
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        // Also refresh here for programmatic IsOpen=true callers that bypass
        // ShowAtCursor(). The operation is cheap (seven resource lookups).
        RefreshThemeResources();
        PopupSurface.Focus();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;

        IsOpen = false;
        e.Handled = true;
    }

    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        IsOpen = false;
        OpenRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnAboutClick(object sender, RoutedEventArgs e)
    {
        IsOpen = false;
        AboutRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnExitClick(object sender, RoutedEventArgs e)
    {
        IsOpen = false;
        ExitRequested?.Invoke(this, EventArgs.Empty);
    }
}
