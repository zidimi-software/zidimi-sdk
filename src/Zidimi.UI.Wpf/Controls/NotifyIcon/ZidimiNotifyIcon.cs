using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Zidimi.UI.Wpf.Controls.NotifyIcon.Internal;
using Zidimi.UI.Wpf.Controls.TrayPopup;
using Zidimi.Windows.NotificationArea;
using Zidimi.Windows.Shell;

namespace Zidimi.UI.Wpf.Controls.NotifyIcon;

/// <summary>
/// A native Windows taskbar notification tray icon control for WPF applications.
/// WPF owns presentation and commands; Windows-native notification-area integration is provided by <see cref="INotificationAreaService"/>.
/// </summary>
public class ZidimiNotifyIcon : FrameworkElement, IDisposable
{
    private static int _nextId = 100;
    private const uint CallbackMessage = 0x8400;

    private readonly uint _iconId;
    private readonly INotificationAreaService _notificationArea;
    private TrayMessageWindow? _messageWindow;
    private NotificationAreaIconHandle? _iconHandle;
    private bool _isCreatedInShell;
    private bool _isDisposed;

    #region Dependency Properties

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(
            nameof(Icon), typeof(ImageSource), typeof(ZidimiNotifyIcon),
            new PropertyMetadata(null, OnIconChanged));

    public static readonly DependencyProperty TooltipTextProperty =
        DependencyProperty.Register(
            nameof(TooltipText), typeof(string), typeof(ZidimiNotifyIcon),
            new PropertyMetadata(string.Empty, OnTooltipTextChanged));

    public static readonly DependencyProperty MenuProperty =
        DependencyProperty.Register(
            nameof(Menu), typeof(System.Windows.Controls.ContextMenu), typeof(ZidimiNotifyIcon),
            new PropertyMetadata(null, OnMenuChanged));

    public static readonly DependencyProperty TrayPopupProperty =
        DependencyProperty.Register(
            nameof(TrayPopup), typeof(Popup), typeof(ZidimiNotifyIcon),
            new PropertyMetadata(null));

    public static readonly DependencyProperty FocusOnLeftClickProperty =
        DependencyProperty.Register(
            nameof(FocusOnLeftClick), typeof(bool), typeof(ZidimiNotifyIcon),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsRegisteredProperty =
        DependencyProperty.Register(
            nameof(IsRegistered), typeof(bool), typeof(ZidimiNotifyIcon),
            new PropertyMetadata(true, OnIsRegisteredChanged));

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            nameof(Command), typeof(ICommand), typeof(ZidimiNotifyIcon), new PropertyMetadata(null));

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(
            nameof(CommandParameter), typeof(object), typeof(ZidimiNotifyIcon), new PropertyMetadata(null));

    public static readonly DependencyProperty DoubleClickCommandProperty =
        DependencyProperty.Register(
            nameof(DoubleClickCommand), typeof(ICommand), typeof(ZidimiNotifyIcon), new PropertyMetadata(null));

    public static readonly DependencyProperty DoubleClickCommandParameterProperty =
        DependencyProperty.Register(
            nameof(DoubleClickCommandParameter), typeof(object), typeof(ZidimiNotifyIcon), new PropertyMetadata(null));

    public static readonly DependencyProperty MiddleClickCommandProperty =
        DependencyProperty.Register(
            nameof(MiddleClickCommand), typeof(ICommand), typeof(ZidimiNotifyIcon), new PropertyMetadata(null));

    public static readonly DependencyProperty MiddleClickCommandParameterProperty =
        DependencyProperty.Register(
            nameof(MiddleClickCommandParameter), typeof(object), typeof(ZidimiNotifyIcon), new PropertyMetadata(null));

    public ImageSource? Icon { get => (ImageSource?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public string? TooltipText { get => (string?)GetValue(TooltipTextProperty); set => SetValue(TooltipTextProperty, value); }
    public System.Windows.Controls.ContextMenu? Menu { get => (System.Windows.Controls.ContextMenu?)GetValue(MenuProperty); set => SetValue(MenuProperty, value); }
    public Popup? TrayPopup { get => (Popup?)GetValue(TrayPopupProperty); set => SetValue(TrayPopupProperty, value); }
    public bool FocusOnLeftClick { get => (bool)GetValue(FocusOnLeftClickProperty); set => SetValue(FocusOnLeftClickProperty, value); }
    public bool IsRegistered { get => (bool)GetValue(IsRegisteredProperty); set => SetValue(IsRegisteredProperty, value); }
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }
    public ICommand? DoubleClickCommand { get => (ICommand?)GetValue(DoubleClickCommandProperty); set => SetValue(DoubleClickCommandProperty, value); }
    public object? DoubleClickCommandParameter { get => GetValue(DoubleClickCommandParameterProperty); set => SetValue(DoubleClickCommandParameterProperty, value); }
    public ICommand? MiddleClickCommand { get => (ICommand?)GetValue(MiddleClickCommandProperty); set => SetValue(MiddleClickCommandProperty, value); }
    public object? MiddleClickCommandParameter { get => GetValue(MiddleClickCommandParameterProperty); set => SetValue(MiddleClickCommandParameterProperty, value); }

    #endregion

    #region Routed Events

    public static readonly RoutedEvent ClickEvent =
        EventManager.RegisterRoutedEvent(nameof(Click), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ZidimiNotifyIcon));
    public static readonly RoutedEvent DoubleClickEvent =
        EventManager.RegisterRoutedEvent(nameof(DoubleClick), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ZidimiNotifyIcon));
    public static readonly RoutedEvent RightClickEvent =
        EventManager.RegisterRoutedEvent(nameof(RightClick), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ZidimiNotifyIcon));
    public static readonly RoutedEvent MiddleClickEvent =
        EventManager.RegisterRoutedEvent(nameof(MiddleClick), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ZidimiNotifyIcon));
    public static readonly RoutedEvent BalloonClickEvent =
        EventManager.RegisterRoutedEvent(nameof(BalloonClick), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ZidimiNotifyIcon));

    public event RoutedEventHandler Click { add => AddHandler(ClickEvent, value); remove => RemoveHandler(ClickEvent, value); }
    public event RoutedEventHandler DoubleClick { add => AddHandler(DoubleClickEvent, value); remove => RemoveHandler(DoubleClickEvent, value); }
    public event RoutedEventHandler RightClick { add => AddHandler(RightClickEvent, value); remove => RemoveHandler(RightClickEvent, value); }
    public event RoutedEventHandler MiddleClick { add => AddHandler(MiddleClickEvent, value); remove => RemoveHandler(MiddleClickEvent, value); }
    public event RoutedEventHandler BalloonClick { add => AddHandler(BalloonClickEvent, value); remove => RemoveHandler(BalloonClickEvent, value); }

    #endregion

    public ZidimiNotifyIcon()
        : this(null)
    {
    }

    public ZidimiNotifyIcon(INotificationAreaService? notificationAreaService)
    {
        _iconId = unchecked((uint)Interlocked.Increment(ref _nextId));
        _notificationArea = notificationAreaService ?? WindowsServices.NotificationArea;

        Visibility = Visibility.Collapsed;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DesignerProperties.GetIsInDesignMode(this)) return;
        if (IsRegistered && !_isCreatedInShell) Register();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (DesignerProperties.GetIsInDesignMode(this)) return;
        Unregister();
    }

    /// <summary>Registers the notification icon in the Windows taskbar tray.</summary>
    public void Register()
    {
        if (_isDisposed || _isCreatedInShell) return;

        EnsureMessageWindow();
        if (Icon is not null && _iconHandle is null)
        {
            _iconHandle = _notificationArea.CreateIcon(CreateIcoBytes(Icon));
        }

        _isCreatedInShell = _notificationArea.AddIcon(
            _messageWindow!.Handle,
            _iconId,
            CallbackMessage,
            _iconHandle,
            TooltipText);
    }

    /// <summary>Removes the notification icon from the Windows taskbar tray.</summary>
    public void Unregister()
    {
        if (!_isCreatedInShell || _messageWindow is null) return;
        _notificationArea.RemoveIcon(_messageWindow.Handle, _iconId);
        _isCreatedInShell = false;
    }

    /// <summary>Displays a notification balloon from the tray icon.</summary>
    public void ShowBalloonTip(
        string title,
        string message,
        BalloonTipIcon icon = BalloonTipIcon.Info,
        int timeoutMs = 3000)
    {
        if (!_isCreatedInShell || _messageWindow is null) return;

        _notificationArea.ShowBalloon(
            _messageWindow.Handle,
            _iconId,
            title,
            message,
            icon switch
            {
                BalloonTipIcon.Warning => NotificationAreaBalloonIcon.Warning,
                BalloonTipIcon.Error => NotificationAreaBalloonIcon.Error,
                BalloonTipIcon.None => NotificationAreaBalloonIcon.None,
                _ => NotificationAreaBalloonIcon.Info
            },
            timeoutMs);
    }

    private void EnsureMessageWindow()
    {
        if (_messageWindow is not null) return;

        _messageWindow = new TrayMessageWindow(_notificationArea, CallbackMessage);
        _messageWindow.TaskbarCreated += OnTaskbarCreated;
        _messageWindow.LeftClick += OnLeftClick;
        _messageWindow.LeftDoubleClick += OnLeftDoubleClick;
        _messageWindow.RightClick += OnRightClick;
        _messageWindow.MiddleClick += OnMiddleClick;
        _messageWindow.BalloonClick += OnBalloonClick;
    }

    private void RefreshIconHandle()
    {
        if (Icon is null)
        {
            Unregister();
            _iconHandle?.Dispose();
            _iconHandle = null;
            return;
        }

        var nextHandle = _notificationArea.CreateIcon(CreateIcoBytes(Icon));
        if (nextHandle is null)
            return;

        var previous = _iconHandle;

        if (_isCreatedInShell && _messageWindow is not null)
        {
            if (!_notificationArea.ModifyIcon(_messageWindow.Handle, _iconId, nextHandle))
            {
                nextHandle.Dispose();
                return;
            }
        }
        else if (IsRegistered && IsLoaded)
        {
            _iconHandle = nextHandle;
            Register();
            if (!_isCreatedInShell)
            {
                _iconHandle = previous;
                nextHandle.Dispose();
                return;
            }
        }

        _iconHandle = nextHandle;
        previous?.Dispose();
    }

    private static byte[] CreateIcoBytes(ImageSource imageSource)
    {
        const int size = 32;
        BitmapSource bitmapSource;
        if (imageSource is BitmapSource source)
        {
            bitmapSource = source;
        }
        else
        {
            var visual = new DrawingVisual();
            using (var drawingContext = visual.RenderOpen())
            {
                drawingContext.DrawImage(imageSource, new Rect(0, 0, size, size));
            }

            var rendered = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            rendered.Render(visual);
            bitmapSource = rendered;
        }

        using var pngStream = new MemoryStream();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmapSource));
        encoder.Save(pngStream);
        var pngBytes = pngStream.ToArray();

        // Build a minimal ICO containing one PNG-compressed 32x32 image. Windows accepts
        // PNG-compressed RT_ICON data and the Windows project owns the native HICON creation.
        using var icoStream = new MemoryStream(6 + 16 + pngBytes.Length);
        using var writer = new BinaryWriter(icoStream);
        writer.Write((ushort)0);       // reserved
        writer.Write((ushort)1);       // icon type
        writer.Write((ushort)1);       // image count
        writer.Write((byte)32);        // width
        writer.Write((byte)32);        // height
        writer.Write((byte)0);         // color count
        writer.Write((byte)0);         // reserved
        writer.Write((ushort)1);       // color planes
        writer.Write((ushort)32);      // bits per pixel
        writer.Write(pngBytes.Length); // image size
        writer.Write(22);              // image offset (6-byte header + 16-byte entry)
        writer.Write(pngBytes);
        writer.Flush();
        return icoStream.ToArray();
    }

    private void OnTaskbarCreated()
    {
        _isCreatedInShell = false;
        if (IsRegistered) Register();
    }

    private void OnLeftClick()
    {
        if (FocusOnLeftClick) RestoreAndFocusParentWindow();

        if (TrayPopup is not null)
        {
            if (TrayPopup is ZidimiTrayPopup customPopup)
                customPopup.ShowAtCursor();
            else
            {
                TrayPopup.Placement = PlacementMode.MousePoint;
                TrayPopup.IsOpen = true;
            }
        }

        if (Command?.CanExecute(CommandParameter) == true) Command.Execute(CommandParameter);
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
    }

    private void OnLeftDoubleClick()
    {
        if (DoubleClickCommand?.CanExecute(DoubleClickCommandParameter) == true)
            DoubleClickCommand.Execute(DoubleClickCommandParameter);
        RaiseEvent(new RoutedEventArgs(DoubleClickEvent, this));
    }

    private void OnRightClick()
    {
        if (Menu is not null && _messageWindow is not null)
        {
            _notificationArea.SetForegroundWindow(_messageWindow.Handle);
            Menu.Placement = PlacementMode.MousePoint;
            Menu.IsOpen = true;
        }
        RaiseEvent(new RoutedEventArgs(RightClickEvent, this));
    }

    private void OnMiddleClick()
    {
        if (MiddleClickCommand?.CanExecute(MiddleClickCommandParameter) == true)
            MiddleClickCommand.Execute(MiddleClickCommandParameter);
        RaiseEvent(new RoutedEventArgs(MiddleClickEvent, this));
    }

    private void OnBalloonClick() => RaiseEvent(new RoutedEventArgs(BalloonClickEvent, this));

    private void RestoreAndFocusParentWindow()
    {
        var window = System.Windows.Window.GetWindow(this) ?? Application.Current?.MainWindow;
        if (window is null) return;
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Show();
        window.Activate();
    }

    private static void OnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiNotifyIcon notifyIcon) notifyIcon.RefreshIconHandle();
    }

    private static void OnTooltipTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiNotifyIcon notifyIcon && notifyIcon._isCreatedInShell && notifyIcon._messageWindow is not null)
            notifyIcon._notificationArea.ModifyIcon(notifyIcon._messageWindow.Handle, notifyIcon._iconId, tooltip: notifyIcon.TooltipText);
    }

    private static void OnMenuChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ZidimiNotifyIcon notifyIcon) return;
        if (e.OldValue is System.Windows.Controls.ContextMenu oldMenu) oldMenu.Closed -= notifyIcon.OnMenuClosed;
        if (e.NewValue is System.Windows.Controls.ContextMenu newMenu) newMenu.Closed += notifyIcon.OnMenuClosed;
    }

    private void OnMenuClosed(object? sender, RoutedEventArgs e)
    {
        if (_isCreatedInShell && _messageWindow is not null)
            _notificationArea.SetFocus(_messageWindow.Handle, _iconId);
    }

    private static void OnIsRegisteredChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ZidimiNotifyIcon notifyIcon) return;
        if ((bool)e.NewValue) notifyIcon.Register();
        else notifyIcon.Unregister();
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        Unregister();

        if (Menu is not null) Menu.Closed -= OnMenuClosed;
        _iconHandle?.Dispose();
        _iconHandle = null;
        _messageWindow?.Dispose();
        _messageWindow = null;

        GC.SuppressFinalize(this);
    }
}
