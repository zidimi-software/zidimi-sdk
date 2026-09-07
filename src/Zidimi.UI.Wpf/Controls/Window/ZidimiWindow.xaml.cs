using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shell;

namespace Zidimi.UI.Wpf.Controls.Window;

/// <summary>
/// Base window for Zidimi desktop applications.
/// Native window behavior is kept here; visual presentation lives in
/// <c>Controls/Window/ZidimiWindow.xaml</c>.
/// </summary>
[TemplatePart(Name = WindowRootPartName, Type = typeof(Grid))]
public class ZidimiWindow : System.Windows.Window
{
    private const string WindowRootPartName = "PART_WindowRoot";
    private const string WindowStyleResourceKey = "ZidimiWindowStyle";

    public static readonly DependencyProperty TitleBarHeightProperty = DependencyProperty.Register(
        nameof(TitleBarHeight),
        typeof(double),
        typeof(ZidimiWindow),
        new FrameworkPropertyMetadata(35d, OnChromeMetricChanged),
        value => value is double height && double.IsFinite(height) && height >= 0d);

    public static readonly DependencyProperty ChromeResizeBorderThicknessProperty = DependencyProperty.Register(
        nameof(ChromeResizeBorderThickness),
        typeof(Thickness),
        typeof(ZidimiWindow),
        new FrameworkPropertyMetadata(new Thickness(6d), OnChromeMetricChanged),
        IsValidChromeResizeBorderThickness);

    public static readonly DependencyProperty IsCloseButtonEnabledProperty = DependencyProperty.Register(
        nameof(IsCloseButtonEnabled),
        typeof(bool),
        typeof(ZidimiWindow),
        new FrameworkPropertyMetadata(true));

    private Grid? _windowRoot;
    private WindowChrome? _windowChrome;

    static ZidimiWindow()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiWindow),
            new FrameworkPropertyMetadata(typeof(ZidimiWindow)));

        ResizeModeProperty.OverrideMetadata(
            typeof(ZidimiWindow),
            new FrameworkPropertyMetadata(ResizeMode.CanResize, OnResizeModeChanged));
    }

    public ZidimiWindow()
    {
        RegisterSystemCommands();

        // Keep the visual contract in XAML while still allowing a derived window
        // to replace Style explicitly in its own markup.
        SetResourceReference(StyleProperty, WindowStyleResourceKey);

        StateChanged += OnWindowStateChanged;
        ApplyChrome();
    }

    /// <summary>
    /// Height, in device-independent pixels, of the draggable native caption area.
    /// </summary>
    public double TitleBarHeight
    {
        get => (double)GetValue(TitleBarHeightProperty);
        set => SetValue(TitleBarHeightProperty, value);
    }

    /// <summary>
    /// Invisible resize border used by <see cref="WindowChrome"/> when the window is resizable.
    /// </summary>
    public Thickness ChromeResizeBorderThickness
    {
        get => (Thickness)GetValue(ChromeResizeBorderThicknessProperty);
        set => SetValue(ChromeResizeBorderThicknessProperty, value);
    }

    /// <summary>
    /// Enables or disables the custom title-bar close button.
    /// </summary>
    public bool IsCloseButtonEnabled
    {
        get => (bool)GetValue(IsCloseButtonEnabledProperty);
        set => SetValue(IsCloseButtonEnabledProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _windowRoot = GetTemplateChild(WindowRootPartName) as Grid;
        UpdateWindowState();
    }

    private bool CanResize
        => ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip;

    private void RegisterSystemCommands()
    {
        CommandBindings.Add(new CommandBinding(
            SystemCommands.CloseWindowCommand,
            OnCloseWindow));

        CommandBindings.Add(new CommandBinding(
            SystemCommands.MaximizeWindowCommand,
            OnMaximizeWindow,
            OnCanMaximizeWindow));

        CommandBindings.Add(new CommandBinding(
            SystemCommands.MinimizeWindowCommand,
            OnMinimizeWindow,
            OnCanMinimizeWindow));

        CommandBindings.Add(new CommandBinding(
            SystemCommands.RestoreWindowCommand,
            OnRestoreWindow,
            OnCanRestoreWindow));
    }

    private void ApplyChrome()
    {
        _windowChrome ??= new WindowChrome
        {
            GlassFrameThickness = new Thickness(-1),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false
        };

        _windowChrome.CaptionHeight = TitleBarHeight;
        _windowChrome.ResizeBorderThickness = CanResize
            ? ChromeResizeBorderThickness
            : default;

        WindowChrome.SetWindowChrome(this, _windowChrome);
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        UpdateWindowState();
        CommandManager.InvalidateRequerySuggested();
    }

    private void UpdateWindowState()
    {
        if (_windowRoot is null)
            return;

        // A maximized WindowChrome extends its invisible resize border beyond the
        // monitor work area. Keep the visual root inside that border so content
        // is not clipped at the monitor edges.
        _windowRoot.Margin = WindowState == WindowState.Maximized
            ? new Thickness(
                ChromeResizeBorderThickness.Left + 2,
                ChromeResizeBorderThickness.Top + 2,
                ChromeResizeBorderThickness.Right + 2,
                ChromeResizeBorderThickness.Bottom + 2)
            : default;
    }

    private void OnCanMaximizeWindow(object sender, CanExecuteRoutedEventArgs e)
        => e.CanExecute = CanResize && WindowState != WindowState.Maximized;

    private void OnCanMinimizeWindow(object sender, CanExecuteRoutedEventArgs e)
        => e.CanExecute = ResizeMode != ResizeMode.NoResize && WindowState != WindowState.Minimized;

    private void OnCanRestoreWindow(object sender, CanExecuteRoutedEventArgs e)
        => e.CanExecute = WindowState != WindowState.Normal;

    private void OnCloseWindow(object sender, ExecutedRoutedEventArgs e)
    {
        if (IsCloseButtonEnabled)
            SystemCommands.CloseWindow(this);
    }

    private void OnMaximizeWindow(object sender, ExecutedRoutedEventArgs e)
        => SystemCommands.MaximizeWindow(this);

    private void OnMinimizeWindow(object sender, ExecutedRoutedEventArgs e)
        => SystemCommands.MinimizeWindow(this);

    private void OnRestoreWindow(object sender, ExecutedRoutedEventArgs e)
        => SystemCommands.RestoreWindow(this);

    private static bool IsValidChromeResizeBorderThickness(object value)
    {
        if (value is not Thickness thickness)
            return false;

        return IsFiniteAndNonNegative(thickness.Left)
            && IsFiniteAndNonNegative(thickness.Top)
            && IsFiniteAndNonNegative(thickness.Right)
            && IsFiniteAndNonNegative(thickness.Bottom);
    }

    private static bool IsFiniteAndNonNegative(double value)
        => double.IsFinite(value) && value >= 0d;

    private static void OnChromeMetricChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ZidimiWindow)d).ApplyChrome();

    private static void OnResizeModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var window = (ZidimiWindow)d;
        window.ApplyChrome();
        CommandManager.InvalidateRequerySuggested();
    }
}
