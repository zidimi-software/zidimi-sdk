using System.Windows.Media.Animation;
using System.Windows.Threading;
using Zidimi.UI.Wpf.Animations;

namespace Zidimi.UI.Wpf.Controls.ToastPopup;

/// <summary>
/// A lightweight, standalone floating toast notification manager that can display any custom UserControl,
/// Window, or UI content at configurable positions with smooth animations, auto-close timer, and multi-toast list/fan stacking.
/// </summary>
public class ZidimiToastPopup
{
    private const double PopupPadding = 0.0;

    private static readonly string[] ThemeBrushKeys =
    [
        "SurfaceBrush",
        "SurfaceSecondaryBrush",
        "BorderBrush",
        "TextPrimaryBrush",
        "TextSecondaryBrush",
        "AccentBrush",
        "AccentSoftBrush",
        "AccentForegroundBrush",
        "DangerBrush",
        "SuccessBrush",
        "WarningBrush"
    ];

    private static readonly List<ZidimiToastPopup> ActiveToasts = [];
    private static readonly object SyncLock = new();

    public static ToastStackMode DefaultStackMode { get; set; } = ToastStackMode.Linear;
    public static ToastStackDirection DefaultStackDirection { get; set; } = ToastStackDirection.Auto;
   
    private readonly Popup _popup;
    private readonly Grid _popupRoot;
    private readonly Border _container;
    private readonly ContentPresenter _presenter;
    private readonly ScaleTransform _scaleTransform;
    private readonly RotateTransform _rotateTransform;
    private readonly TranslateTransform _translateTransform;

    private object? _target;
    private ToastPosition _position = ToastPosition.TopRight;
    private ToastStackMode _stackMode = DefaultStackMode;
    private ToastStackDirection _stackDirection = DefaultStackDirection;
    private double _stackSpacing = 1;
 
    private AnimationEffect? _animationEffect;
    private TimeSpan _animationDuration = TimeSpan.FromMilliseconds(220);
    private bool _autoClose = true;
    private TimeSpan _autoCloseInterval = TimeSpan.FromSeconds(3);
    private bool _pauseOnHover = true;
    private bool _isOpen;
    private double _offsetX = 24.0;
    private double _offsetY = 24.0;
    private UIElement? _placementTarget;

    private DispatcherTimer? _autoCloseTimer;
    private bool _isClosing;
    private TaskCompletionSource<bool>? _pendingShowTcs;
    private System.Windows.Window? _observedWindow;

    private double _customPlacementX;
    private double _customPlacementY;

    public object? Target
    {
        get => _target;
        set => SetTarget(value);
    }

    /// <summary>
    /// Content alias for Target to maintain intuitive compatibility with WPF content models.
    /// </summary>
    public object? Content
    {
        get => Target;
        set => Target = value;
    }

    public ToastPosition Position
    {
        get => _position;
        set
        {
            if (_position != value)
            {
                var oldPos = _position;
                _position = value;
                if (IsOpen)
                {
                    RepositionGroup(PlacementTarget, oldPos);
                    RepositionGroup(PlacementTarget, _position);
                }
            }
        }
    }

    public ToastStackMode StackMode
    {
        get => _stackMode;
        set
        {
            if (_stackMode != value)
            {
                _stackMode = value;
                if (IsOpen)
                {
                    RepositionGroup(PlacementTarget, Position);
                }
            }
        }
    }

    public ToastStackDirection StackDirection
    {
        get => _stackDirection;
        set
        {
            if (_stackDirection != value)
            {
                _stackDirection = value;
                if (IsOpen)
                {
                    RepositionGroup(PlacementTarget, Position);
                }
            }
        }
    }

    public double StackSpacing
    {
        get => _stackSpacing;
        set
        {
            if (Math.Abs(_stackSpacing - value) > 0.01)
            {
                _stackSpacing = value;
                if (IsOpen)
                {
                    RepositionGroup(PlacementTarget, Position);
                }
            }
        }
    }

    public AnimationEffect? AnimationEffect
    {
        get => _animationEffect;
        set => _animationEffect = value;
    }

    public TimeSpan AnimationDuration
    {
        get => _animationDuration;
        set => _animationDuration = value;
    }

    public bool AutoClose
    {
        get => _autoClose;
        set => _autoClose = value;
    }

    public TimeSpan AutoCloseInterval
    {
        get => _autoCloseInterval;
        set => _autoCloseInterval = value;
    }

    public bool PauseOnHover
    {
        get => _pauseOnHover;
        set => _pauseOnHover = value;
    }

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (_isOpen != value)
            {
                _isOpen = value;
                if (value)
                {
                    HandleOpen();
                }
                else
                {
                    HandleClose();
                }
            }
        }
    }

    public double OffsetX
    {
        get => _offsetX;
        set
        {
            _offsetX = value;
            if (IsOpen)
            {
                RepositionGroup(PlacementTarget, Position);
            }
        }
    }

    public double OffsetY
    {
        get => _offsetY;
        set
        {
            _offsetY = value;
            if (IsOpen)
            {
                RepositionGroup(PlacementTarget, Position);
            }
        }
    }

    public UIElement? PlacementTarget
    {
        get => _placementTarget;
        set
        {
            if (_placementTarget != value)
            {
                var oldTarget = _placementTarget;
                _placementTarget = value;
                SetupPlacementTarget(value);
                if (IsOpen)
                {
                    var targetElement = GetActualPlacementTarget();
                    _popup.PlacementTarget = targetElement;
                    _popup.Placement = targetElement != null ? PlacementMode.Custom : PlacementMode.AbsolutePoint;

                    RepositionGroup(oldTarget, Position);
                    RepositionGroup(_placementTarget, Position);
                }
            }
        }
    }

    public event EventHandler? Opened;
    public event EventHandler? Closed;

    public ZidimiToastPopup()
    {
        _presenter = new ContentPresenter();

        _scaleTransform = new ScaleTransform(1.0, 1.0);
        _rotateTransform = new RotateTransform(0.0);
        _translateTransform = new TranslateTransform(0.0, 0.0);

        var transformGroup = new TransformGroup();
        transformGroup.Children.Add(_scaleTransform);
        transformGroup.Children.Add(_rotateTransform);
        transformGroup.Children.Add(_translateTransform);

        _container = new Border
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            Margin = new Thickness(PopupPadding),
            SnapsToDevicePixels = true,
            RenderTransform = transformGroup,
            Child = _presenter
        };

        _container.MouseEnter += OnContainerMouseEnter;
        _container.MouseLeave += OnContainerMouseLeave;
        _container.SizeChanged += OnContainerSizeChanged;

        _popupRoot = new Grid
        {
            Background = null, // Transparent to clicks outside _container
            Children = { _container }
        };

        _popup = new Popup
        {
            AllowsTransparency = true,
            PopupAnimation = PopupAnimation.None,
            Focusable = false,
            Child = _popupRoot
        };

        _popup.CustomPopupPlacementCallback = OnCustomPopupPlacementCallback;
        _popup.Opened += OnPopupOpened;
        _popup.Closed += OnPopupClosed;
    }

    public ZidimiToastPopup(object? target) : this()
    {
        Target = target;
    }

    private void SetTarget(object? value)
    {
        _target = value;
        if (_target == null)
        {
            _presenter.Content = null;
            return;
        }

        // Support passing a Window as target
        if (_target is System.Windows.Window win)
        {
            if (win.IsVisible || win == Application.Current?.MainWindow)
            {
                if (PlacementTarget == null)
                {
                    PlacementTarget = win;
                }
                return;
            }

            if (win.Content != null)
            {
                var content = win.Content;
                if (content is FrameworkElement fe && fe.Parent is System.Windows.Window)
                {
                    try
                    {
                        win.Content = null;
                    }
                    catch
                    {
                    }
                }
                _presenter.Content = content;
                return;
            }
        }

        _presenter.Content = _target;
    }

    private UIElement? GetActualPlacementTarget()
    {
        if (PlacementTarget is System.Windows.Window win && win.Content is UIElement winContent)
        {
            return winContent;
        }
        return PlacementTarget;
    }

    private void SetupPlacementTarget(UIElement? target)
    {
        DetachWindowObserver();

        if (target is System.Windows.Window window)
        {
            _observedWindow = window;
            window.LocationChanged += OnWindowGeometryChanged;
            window.SizeChanged += OnWindowGeometryChanged;
        }
        else if (target != null)
        {
            var win = System.Windows.Window.GetWindow(target);
            if (win != null)
            {
                _observedWindow = win;
                win.LocationChanged += OnWindowGeometryChanged;
                win.SizeChanged += OnWindowGeometryChanged;
            }
        }
    }

    private void DetachWindowObserver()
    {
        if (_observedWindow != null)
        {
            _observedWindow.LocationChanged -= OnWindowGeometryChanged;
            _observedWindow.SizeChanged -= OnWindowGeometryChanged;
            _observedWindow = null;
        }
    }

    private void OnWindowGeometryChanged(object? sender, EventArgs e)
    {
        if (IsOpen)
        {
            RepositionGroup(PlacementTarget, Position);
        }
    }

    private static readonly System.Reflection.MethodInfo? PopupRepositionMethod =
        typeof(Popup).GetMethod("Reposition", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    private void RepositionPopup()
    {
        if (_popup == null || !_popup.IsOpen)
            return;

        if (PlacementTarget != null)
        {
            try
            {
                PopupRepositionMethod?.Invoke(_popup, null);
            }
            catch
            {
            }

            var offset = _popup.HorizontalOffset;
            _popup.HorizontalOffset = offset + 0.001;
            _popup.HorizontalOffset = offset;
        }
    }

    private void OnContainerSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (IsOpen)
        {
            RepositionGroup(PlacementTarget, Position);
        }
    }

    private void OnContainerMouseEnter(object sender, MouseEventArgs e)
    {
        if (PauseOnHover && _autoCloseTimer != null)
        {
            _autoCloseTimer.Stop();
        }

        if (StackMode == ToastStackMode.CardFan && IsOpen)
        {
            var animAngle = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(160))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var animScale = new DoubleAnimation(1.02, TimeSpan.FromMilliseconds(160))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            _rotateTransform.BeginAnimation(RotateTransform.AngleProperty, animAngle);
            _scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, animScale);
            _scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, animScale);
        }
    }

    private void OnContainerMouseLeave(object sender, MouseEventArgs e)
    {
        if (PauseOnHover && IsOpen && AutoClose && _autoCloseTimer != null)
        {
            _autoCloseTimer.Start();
        }

        if (StackMode == ToastStackMode.CardFan && IsOpen)
        {
            RepositionGroup(PlacementTarget, Position);
        }
    }

    private void OnPopupOpened(object? sender, EventArgs e)
    {
        RefreshThemeResources();
        Opened?.Invoke(this, EventArgs.Empty);
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        _isClosing = false;
        _isOpen = false;
        StopAutoCloseTimer();

        lock (SyncLock)
        {
            ActiveToasts.Remove(this);
        }

        RepositionGroup(PlacementTarget, Position);
        Closed?.Invoke(this, EventArgs.Empty);

        var tcs = _pendingShowTcs;
        _pendingShowTcs = null;
        tcs?.TrySetResult(true);
    }

    public void Show()
    {
        IsOpen = true;
    }

    public void Show(
        object target,
        ToastPosition? position = null,
        TimeSpan? duration = null,
        AnimationEffect? animation = null,
        UIElement? placementTarget = null,
        ToastStackMode? stackMode = null)
    {
        Target = target;
        if (position.HasValue)
        {
            Position = position.Value;
        }

        if (stackMode.HasValue)
        {
            StackMode = stackMode.Value;
        }

        if (duration.HasValue)
        {
            AutoClose = duration.Value != TimeSpan.Zero;
            AutoCloseInterval = duration.Value;
        }

        if (animation.HasValue)
        {
            AnimationEffect = animation.Value;
        }

        if (placementTarget != null)
        {
            PlacementTarget = placementTarget;
        }

        Show();
    }

    public void Close()
    {
        IsOpen = false;
    }

    public Task<bool> ShowAsync()
    {
        if (_pendingShowTcs is { Task.IsCompleted: false })
        {
            return _pendingShowTcs.Task;
        }

        _pendingShowTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Show();
        return _pendingShowTcs.Task;
    }

    public Task<bool> ShowAsync(
        object target,
        ToastPosition? position = null,
        TimeSpan? duration = null,
        AnimationEffect? animation = null,
        UIElement? placementTarget = null,
        ToastStackMode? stackMode = null)
    {
        Target = target;
        if (position.HasValue)
        {
            Position = position.Value;
        }

        if (stackMode.HasValue)
        {
            StackMode = stackMode.Value;
        }

        if (duration.HasValue)
        {
            AutoClose = duration.Value != TimeSpan.Zero;
            AutoCloseInterval = duration.Value;
        }

        if (animation.HasValue)
        {
            AnimationEffect = animation.Value;
        }

        if (placementTarget != null)
        {
            PlacementTarget = placementTarget;
        }

        return ShowAsync();
    }

    private void HandleOpen()
    {
        _isClosing = false;
        RefreshThemeResources();

        if (_presenter.Content == null && Target != null)
        {
            SetTarget(Target);
        }

        lock (SyncLock)
        {
            if (!ActiveToasts.Contains(this))
            {
                ActiveToasts.Add(this);
            }
        }

        if (PlacementTarget != null)
        {
            var targetElement = GetActualPlacementTarget();

            _popup.PlacementTarget = targetElement;
            _popup.Placement = PlacementMode.Custom;
            SetupPlacementTarget(PlacementTarget);
        }
        else
        {
            _popup.PlacementTarget = null;
            _popup.Placement = PlacementMode.AbsolutePoint;
        }

        // Calculate layout before opening so popup receives correct coordinates on the initial placement callback
        RepositionGroup(PlacementTarget, Position);

        _popup.IsOpen = true;

        var entranceEffect = ResolveEntranceAnimationEffect();
        ZidimiAnimationEngine.Play(
            _container,
            entranceEffect,
            AnimationDuration);

        StartAutoCloseTimer();
    }

    private void HandleClose()
    {
        if (_isClosing || !_popup.IsOpen)
        {
            if (_popup.IsOpen)
            {
                _popup.IsOpen = false;
            }
            return;
        }

        _isClosing = true;
        StopAutoCloseTimer();

        lock (SyncLock)
        {
            ActiveToasts.Remove(this);
        }

        RepositionGroup(PlacementTarget, Position);

        var exitEffect = ResolveExitAnimationEffect();
        var exitDuration = TimeSpan.FromMilliseconds(Math.Min(160, AnimationDuration.TotalMilliseconds));

        ZidimiAnimationEngine.Play(
            _container,
            exitEffect,
            exitDuration,
            ZidimiAnimationEasing.SharpAccelerate,
            () =>
            {
                _popup.IsOpen = false;
                _isClosing = false;
            });
    }

    private static List<ZidimiToastPopup> GetActiveGroup(UIElement? placementTarget, ToastPosition position)
    {
        lock (SyncLock)
        {
            return ActiveToasts
                .Where(t => !t._isClosing && t.PlacementTarget == placementTarget && t.Position == position)
                .ToList();
        }
    }

    private static void RepositionGroup(UIElement? placementTarget, ToastPosition position)
    {
        var group = GetActiveGroup(placementTarget, position);
        for (int i = 0; i < group.Count; i++)
        {
            group[i].UpdateStackedLayout(i, group.Count, group);
        }
    }

    private Size GetContainerMeasuredSize()
    {
        if (_presenter.ActualWidth > 0 && _presenter.ActualHeight > 0)
        {
            return new Size(_presenter.ActualWidth, _presenter.ActualHeight);
        }

        if (_container.ActualWidth > 0 && _container.ActualHeight > 0)
        {
            return new Size(_container.ActualWidth, _container.ActualHeight);
        }

        _presenter.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var width = _presenter.DesiredSize.Width > 0 ? _presenter.DesiredSize.Width : 360.0;
        var height = _presenter.DesiredSize.Height > 0 ? _presenter.DesiredSize.Height : 90.0;
        return new Size(width, height);
    }

    private void UpdateStackedLayout(int index, int totalCount, List<ZidimiToastPopup> group)
    {
        var size = GetContainerMeasuredSize();
        var width = size.Width;
        var height = size.Height;

        double baseX;
        double baseY;

        if (PlacementTarget != null)
        {
            var targetW = 0.0;
            var targetH = 0.0;

            var targetElement = GetActualPlacementTarget();
            if (targetElement is FrameworkElement fe && fe.ActualWidth > 0 && fe.ActualHeight > 0)
            {
                targetW = fe.ActualWidth;
                targetH = fe.ActualHeight;
            }
            else if (_observedWindow != null)
            {
                targetW = _observedWindow.ActualWidth > 0 ? _observedWindow.ActualWidth : 1100.0;
                targetH = _observedWindow.ActualHeight > 0 ? _observedWindow.ActualHeight : 700.0;
            }
            else if (PlacementTarget is FrameworkElement pfe && pfe.ActualWidth > 0 && pfe.ActualHeight > 0)
            {
                targetW = pfe.ActualWidth;
                targetH = pfe.ActualHeight;
            }

            if (targetW <= 0) targetW = 2+ (Target as FrameworkElement)?.ActualWidth ?? 0;
            if (targetH <= 0) targetH = 2+ (Target as FrameworkElement)?.ActualHeight ?? 0;

            baseX = GetTargetRelativeBaseX(Position, targetW, width, OffsetX);
            baseY = GetTargetRelativeBaseY(Position, targetH, height, OffsetY);
        }
        else
        {
            var workArea = SystemParameters.WorkArea;
            baseX = GetScreenBaseX(Position, workArea, width, OffsetX);
            baseY = GetScreenBaseY(Position, workArea, height, OffsetY);
        }

        if (StackMode == ToastStackMode.Linear)
        {
            ApplyLinearStackLayout(index, group, baseX, baseY);
        }
        else
        {
            ApplyCardFanStackLayout(index, totalCount, baseX, baseY);
        }
    }

    private void ApplyLinearStackLayout(int index, List<ZidimiToastPopup> group, double baseX, double baseY)
    {
        // Kiểu 1: Toast A hiện trước (index 0), Toast B hiện với vị trí Y = Vị trí gốc - chiều cao của Toast A (nếu stackUp)
        // hoặc Vị trí gốc + chiều cao của Toast A (nếu anchor ở trên).
        double accumulatedHeight = 0;
        for (int k = 0; k < index; k++)
        {
            var prev = group[k];
            var prevSize = prev.GetContainerMeasuredSize();
            accumulatedHeight += prevSize.Height + prev.StackSpacing;
        }

        bool stackUp = StackDirection == ToastStackDirection.Up ||
                       (StackDirection == ToastStackDirection.Auto &&
                        (Position == ToastPosition.BottomLeft ||
                         Position == ToastPosition.BottomCenter ||
                         Position == ToastPosition.BottomRight));

        double targetX = baseX;
        double targetY = stackUp ? (baseY - accumulatedHeight) : (baseY + accumulatedHeight);

        // Reset transforms to default in linear mode
        ResetContainerTransforms();

        ApplyTargetPosition(targetX, targetY);
    }

    private void ApplyCardFanStackLayout(int index, int totalCount, double baseX, double baseY)
    {
        // Kiểu 2: Tấm bài xếp tản đều (na ná cuốn sách khi bẻ cong các trang giấy)
        Point pivot;
        double angleStep;
        double deltaXStep;
        double deltaYStep;

        switch (Position)
        {
            case ToastPosition.TopRight:
                pivot = new Point(0.85, 0.15);
                angleStep = 3.5;
                deltaXStep = -12.0;
                deltaYStep = 18.0;
                break;

            case ToastPosition.BottomRight:
                pivot = new Point(0.85, 0.85);
                angleStep = -3.5;
                deltaXStep = -12.0;
                deltaYStep = -18.0;
                break;

            case ToastPosition.TopLeft:
                pivot = new Point(0.15, 0.15);
                angleStep = -3.5;
                deltaXStep = 12.0;
                deltaYStep = 18.0;
                break;

            case ToastPosition.BottomLeft:
                pivot = new Point(0.15, 0.85);
                angleStep = 3.5;
                deltaXStep = 12.0;
                deltaYStep = -18.0;
                break;

            case ToastPosition.TopCenter:
            case ToastPosition.BottomCenter:
            case ToastPosition.Center:
            default:
                pivot = new Point(0.5, 0.5);
                angleStep = totalCount > 1 ? (index - (totalCount - 1) / 2.0) * 3.5 : 0.0;
                deltaXStep = totalCount > 1 ? (index - (totalCount - 1) / 2.0) * 16.0 : 0.0;
                deltaYStep = index * 14.0;
                break;
        }

        double targetAngle = (Position == ToastPosition.Center || Position == ToastPosition.TopCenter || Position == ToastPosition.BottomCenter)
            ? angleStep
            : index * angleStep;

        double targetDeltaX = (Position == ToastPosition.Center || Position == ToastPosition.TopCenter || Position == ToastPosition.BottomCenter)
            ? deltaXStep
            : index * deltaXStep;

        double targetDeltaY = (Position == ToastPosition.Center || Position == ToastPosition.TopCenter || Position == ToastPosition.BottomCenter)
            ? deltaYStep
            : index * deltaYStep;

        double targetScale = Math.Max(0.90, 1.0 - (index * 0.025));

        AnimateContainerTransforms(targetAngle, targetScale, pivot);

        double targetX = baseX + targetDeltaX;
        double targetY = baseY + targetDeltaY;

        ApplyTargetPosition(targetX, targetY);
    }

    private void ResetContainerTransforms()
    {
        _container.RenderTransformOrigin = new Point(0.5, 0.5);
        _rotateTransform.BeginAnimation(RotateTransform.AngleProperty, null);
        _scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        _scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, null);

        _rotateTransform.Angle = 0.0;
        _scaleTransform.ScaleX = 1.0;
        _scaleTransform.ScaleY = 1.0;
    }

    private void AnimateContainerTransforms(double targetAngle, double targetScale, Point pivot)
    {
        _container.RenderTransformOrigin = pivot;

        var duration = TimeSpan.FromMilliseconds(220);
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

        if (!_popup.IsOpen)
        {
            _rotateTransform.Angle = targetAngle;
            _scaleTransform.ScaleX = targetScale;
            _scaleTransform.ScaleY = targetScale;
            return;
        }

        var animAngle = new DoubleAnimation(targetAngle, duration) { EasingFunction = easing };
        var animScaleX = new DoubleAnimation(targetScale, duration) { EasingFunction = easing };
        var animScaleY = new DoubleAnimation(targetScale, duration) { EasingFunction = easing };

        _rotateTransform.BeginAnimation(RotateTransform.AngleProperty, animAngle);
        _scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, animScaleX);
        _scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, animScaleY);
    }

    private void ApplyTargetPosition(double targetX, double targetY)
    {
        if (PlacementTarget != null)
        {
            _customPlacementX = targetX;
            _customPlacementY = targetY;
            _popup.Placement = PlacementMode.Custom;
            RepositionPopup();
        }
        else
        {
            _popup.Placement = PlacementMode.AbsolutePoint;

            var finalX = targetX - PopupPadding;
            var finalY = targetY - PopupPadding;

            if (!_popup.IsOpen || (Math.Abs(_popup.HorizontalOffset - finalX) < 1.0 && Math.Abs(_popup.VerticalOffset - finalY) < 1.0))
            {
                _popup.HorizontalOffset = finalX;
                _popup.VerticalOffset = finalY;
                return;
            }

            var duration = TimeSpan.FromMilliseconds(220);
            var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

            var animX = new DoubleAnimation(finalX, duration) { EasingFunction = easing };
            var animY = new DoubleAnimation(finalY, duration) { EasingFunction = easing };

            _popup.BeginAnimation(Popup.HorizontalOffsetProperty, animX);
            _popup.BeginAnimation(Popup.VerticalOffsetProperty, animY);
        }
    }

    private static double GetScreenBaseX(ToastPosition position, Rect workArea, double width, double offsetX)
    {
        return position switch
        {
            ToastPosition.TopLeft or ToastPosition.BottomLeft => workArea.Left + offsetX,
            ToastPosition.TopCenter or ToastPosition.BottomCenter or ToastPosition.Center => workArea.Left + Math.Max(0, (workArea.Width - width) / 2.0),
            ToastPosition.TopRight or ToastPosition.BottomRight or _ => workArea.Left + Math.Max(0, workArea.Width - width - offsetX)
        };
    }

    private static double GetScreenBaseY(ToastPosition position, Rect workArea, double height, double offsetY)
    {
        return position switch
        {
            ToastPosition.TopLeft or ToastPosition.TopCenter or ToastPosition.TopRight => workArea.Top + offsetY,
            ToastPosition.BottomLeft or ToastPosition.BottomCenter or ToastPosition.BottomRight =>  Math.Max(0, workArea.Height - height - offsetY),
            ToastPosition.Center or _ => workArea.Top + Math.Max(0, (workArea.Height - height) / 2.0)
        };
    }

    private static double GetTargetRelativeBaseX(ToastPosition position, double targetW, double width, double offsetX)
    {
        return position switch
        {
            ToastPosition.TopLeft or ToastPosition.BottomLeft => offsetX,
            ToastPosition.TopCenter or ToastPosition.BottomCenter or ToastPosition.Center => Math.Max(0, (targetW - width) / 2.0),
            ToastPosition.TopRight or ToastPosition.BottomRight or _ => Math.Max(0, targetW - width - offsetX)
        };
    }

    private static double GetTargetRelativeBaseY(ToastPosition position, double targetH, double height, double offsetY)
    {
        return position switch
        {
            ToastPosition.TopLeft or ToastPosition.TopCenter or ToastPosition.TopRight => offsetY,
            ToastPosition.BottomLeft or ToastPosition.BottomCenter or ToastPosition.BottomRight => Math.Max(0, targetH - height - offsetY),
            ToastPosition.Center or _ => Math.Max(0, (targetH - height) / 2.0)
        };
    }

    private CustomPopupPlacement[] OnCustomPopupPlacementCallback(Size popupSize, Size targetSize, Point offset)
    {
        var finalX = _customPlacementX - PopupPadding;
        var finalY = _customPlacementY - PopupPadding;
        return [new CustomPopupPlacement(new Point(finalX, finalY), PopupPrimaryAxis.None)];
    }

    private AnimationEffect ResolveEntranceAnimationEffect()
    {
        if (AnimationEffect.HasValue && AnimationEffect.Value != Animations.AnimationEffect.None)
            return AnimationEffect.Value;

        return Position switch
        {
            ToastPosition.TopLeft or ToastPosition.TopCenter or ToastPosition.TopRight => Animations.AnimationEffect.SlideDownFade,
            ToastPosition.BottomLeft or ToastPosition.BottomCenter or ToastPosition.BottomRight => Animations.AnimationEffect.SlideUpFade,
            _ => Animations.AnimationEffect.ZoomIn
        };
    }

    private static AnimationEffect ResolveExitAnimationEffect()
    {
        return Animations.AnimationEffect.FadeOut;
    }

    private void StartAutoCloseTimer()
    {
        StopAutoCloseTimer();

        if (!AutoClose || AutoCloseInterval <= TimeSpan.Zero)
            return;

        _autoCloseTimer = new DispatcherTimer
        {
            Interval = AutoCloseInterval
        };
        _autoCloseTimer.Tick += OnAutoCloseTimerTick;
        _autoCloseTimer.Start();
    }

    private void StopAutoCloseTimer()
    {
        if (_autoCloseTimer != null)
        {
            _autoCloseTimer.Stop();
            _autoCloseTimer.Tick -= OnAutoCloseTimerTick;
            _autoCloseTimer = null;
        }
    }

    private void OnAutoCloseTimerTick(object? sender, EventArgs e)
    {
        StopAutoCloseTimer();
        Close();
    }

    private void RefreshThemeResources()
    {
        var app = Application.Current;
        if (app is null)
            return;

        foreach (var key in ThemeBrushKeys)
        {
            var brush = app.TryFindResource(key);
            if (brush is not null)
            {
                _container.Resources[key] = brush;
            }
        }
    }

    /// <summary>
    /// Static convenience method to quickly show a toast notification on screen or target window.
    /// </summary>
    public static ZidimiToastPopup Show(
        object target,
        ToastPosition position = ToastPosition.TopRight,
        TimeSpan? duration = null,
        AnimationEffect? animation = null,
        UIElement? placementTarget = null,
        ToastStackMode? stackMode = null)
    {
        var toast = new ZidimiToastPopup(target)
        {
            Position = position,
            AutoClose = duration != TimeSpan.Zero,
            AutoCloseInterval = duration ?? TimeSpan.FromSeconds(3),
            PlacementTarget = placementTarget,
            StackMode = stackMode ?? DefaultStackMode
        };

        if (animation.HasValue)
        {
            toast.AnimationEffect = animation.Value;
        }

        toast.Show();
        return toast;
    }

    /// <summary>
    /// Static convenience method to show a toast notification and await until it is dismissed or closed.
    /// </summary>
    public static async Task<ZidimiToastPopup> ShowAsync(
        object target,
        ToastPosition position = ToastPosition.TopRight,
        TimeSpan? duration = null,
        AnimationEffect? animation = null,
        UIElement? placementTarget = null,
        ToastStackMode? stackMode = null)
    {
        var toast = new ZidimiToastPopup(target)
        {
            Position = position,
            AutoClose = duration != TimeSpan.Zero,
            AutoCloseInterval = duration ?? TimeSpan.FromSeconds(3),
            PlacementTarget = placementTarget,
            StackMode = stackMode ?? DefaultStackMode
        };

        if (animation.HasValue)
        {
            toast.AnimationEffect = animation.Value;
        }

        await toast.ShowAsync();
        return toast;
    }
}
