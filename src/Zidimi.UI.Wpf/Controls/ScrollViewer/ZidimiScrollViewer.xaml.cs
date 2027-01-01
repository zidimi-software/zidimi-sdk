using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Zidimi.UI.Wpf.Controls.ScrollViewer;

/// <summary>
/// Modern custom ScrollViewer control integrating fluent ZidimiScrollBar controls for smooth scrolling and clean aesthetics.
/// Supports vertical and horizontal scrolling with Shift + wheel, tilt wheels and touchpad pan gestures.
/// </summary>
public class ZidimiScrollViewer : System.Windows.Controls.ScrollViewer
{
    private const int WmMouseHWheel = 0x020E;

    private HwndSource? _hwndSource;

    static ZidimiScrollViewer()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiScrollViewer), new FrameworkPropertyMetadata(typeof(ZidimiScrollViewer)));
    }

    public ZidimiScrollViewer()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>
    /// Shift + vertical wheel scrolls the content horizontally.
    /// </summary>
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        base.OnPreviewMouseWheel(e);

        if (e.Handled || Keyboard.Modifiers != ModifierKeys.Shift) return;
        if (ScrollableWidth <= 0 || !IsInnermostViewer()) return;

        ScrollToHorizontalOffset(HorizontalOffset - e.Delta * 0.5);
        e.Handled = true;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_hwndSource != null) return;

        _hwndSource = PresentationSource.FromVisual(this) as HwndSource;
        _hwndSource?.AddHook(WndProc);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _hwndSource?.RemoveHook(WndProc);
        _hwndSource = null;
    }

    // WPF ScrollViewer ignores WM_MOUSEHWHEEL. Handle it so tilt wheels and touchpads can scroll sideways.
    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (handled || msg != WmMouseHWheel) return IntPtr.Zero;
        if (!IsMouseOver || ScrollableWidth <= 0 || !IsInnermostViewer()) return IntPtr.Zero;

        int delta = (short)((long)wParam >> 16);
        if (delta == 0) return IntPtr.Zero;

        ScrollToHorizontalOffset(HorizontalOffset + delta * 0.5);
        handled = true;
        return IntPtr.Zero;
    }

    // Only the nearest scroll viewer under the mouse reacts to a wheel event.
    private bool IsInnermostViewer()
    {
        DependencyObject? current = Mouse.DirectlyOver as DependencyObject;

        while (current != null)
        {
            if (ReferenceEquals(current, this)) return true;
            if (current is ZidimiScrollViewer) return false;

            current = current is Visual || current is System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }

        return false;
    }
}
