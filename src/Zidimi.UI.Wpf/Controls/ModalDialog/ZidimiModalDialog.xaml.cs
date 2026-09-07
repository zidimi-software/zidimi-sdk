using Zidimi.UI.Wpf.Animations;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Zidimi.UI.Wpf.Controls.ModalDialog;

/// <summary>
/// Modern in-window modal dialog overlay with backdrop dimming, smooth scale animation,
/// and support for custom content.
/// </summary>
public class ZidimiModalDialog : ContentControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(ZidimiModalDialog), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(nameof(Message), typeof(string), typeof(ZidimiModalDialog), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(Geometry), typeof(ZidimiModalDialog), new PropertyMetadata(null));

    public static readonly DependencyProperty ConfirmTextProperty =
        DependencyProperty.Register(nameof(ConfirmText), typeof(string), typeof(ZidimiModalDialog), new PropertyMetadata("OK"));

    public static readonly DependencyProperty CancelTextProperty =
        DependencyProperty.Register(nameof(CancelText), typeof(string), typeof(ZidimiModalDialog), new PropertyMetadata("Cancel"));

    public static readonly DependencyProperty HideCancelProperty =
        DependencyProperty.Register(nameof(HideCancel), typeof(bool), typeof(ZidimiModalDialog),
            new PropertyMetadata(false, OnHideCancelChanged));

    private static readonly DependencyPropertyKey CancelButtonVisibilityPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(CancelButtonVisibility), typeof(Visibility), typeof(ZidimiModalDialog),
            new PropertyMetadata(Visibility.Visible));

    public static readonly DependencyProperty CancelButtonVisibilityProperty = CancelButtonVisibilityPropertyKey.DependencyProperty;

    public static readonly DependencyProperty ConfirmCommandProperty =
        DependencyProperty.Register(nameof(ConfirmCommand), typeof(ICommand), typeof(ZidimiModalDialog), new PropertyMetadata(null));

    public static readonly DependencyProperty ConfirmCommandParameterProperty =
        DependencyProperty.Register(nameof(ConfirmCommandParameter), typeof(object), typeof(ZidimiModalDialog), new PropertyMetadata(null));

    public static readonly DependencyProperty ButtonsContentProperty =
        DependencyProperty.Register(nameof(ButtonsContent), typeof(object), typeof(ZidimiModalDialog), new PropertyMetadata(null));

    public static readonly DependencyProperty ShowHeaderProperty =
        DependencyProperty.Register(nameof(ShowHeader), typeof(bool), typeof(ZidimiModalDialog), new PropertyMetadata(true));

    public static readonly DependencyProperty ShowDefaultButtonsProperty =
        DependencyProperty.Register(nameof(ShowDefaultButtons), typeof(bool), typeof(ZidimiModalDialog), new PropertyMetadata(true));

    public static readonly DependencyProperty CardWidthProperty =
        DependencyProperty.Register(nameof(CardWidth), typeof(double), typeof(ZidimiModalDialog), new PropertyMetadata(460.0));

    public static readonly DependencyProperty CardHeightProperty =
        DependencyProperty.Register(nameof(CardHeight), typeof(double), typeof(ZidimiModalDialog), new PropertyMetadata(double.NaN));

    public static readonly DependencyProperty CardMaxWidthProperty =
        DependencyProperty.Register(nameof(CardMaxWidth), typeof(double), typeof(ZidimiModalDialog), new PropertyMetadata(900.0));

    public static readonly DependencyProperty CardMaxHeightProperty =
        DependencyProperty.Register(nameof(CardMaxHeight), typeof(double), typeof(ZidimiModalDialog), new PropertyMetadata(700.0));

    public static readonly DependencyProperty IsLightDismissEnabledProperty =
        DependencyProperty.Register(nameof(IsLightDismissEnabled), typeof(bool), typeof(ZidimiModalDialog), new PropertyMetadata(false));

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(ZidimiModalDialog),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Message { get => (string)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public string ConfirmText { get => (string)GetValue(ConfirmTextProperty); set => SetValue(ConfirmTextProperty, value); }
    public string CancelText { get => (string)GetValue(CancelTextProperty); set => SetValue(CancelTextProperty, value); }
    public bool HideCancel { get => (bool)GetValue(HideCancelProperty); set => SetValue(HideCancelProperty, value); }
    public Visibility CancelButtonVisibility => (Visibility)GetValue(CancelButtonVisibilityProperty);
    public ICommand? ConfirmCommand { get => (ICommand?)GetValue(ConfirmCommandProperty); set => SetValue(ConfirmCommandProperty, value); }
    public object? ConfirmCommandParameter { get => GetValue(ConfirmCommandParameterProperty); set => SetValue(ConfirmCommandParameterProperty, value); }
    public object? ButtonsContent { get => GetValue(ButtonsContentProperty); set => SetValue(ButtonsContentProperty, value); }
    public bool ShowHeader { get => (bool)GetValue(ShowHeaderProperty); set => SetValue(ShowHeaderProperty, value); }
    public bool ShowDefaultButtons { get => (bool)GetValue(ShowDefaultButtonsProperty); set => SetValue(ShowDefaultButtonsProperty, value); }
    public double CardWidth { get => (double)GetValue(CardWidthProperty); set => SetValue(CardWidthProperty, value); }
    public double CardHeight { get => (double)GetValue(CardHeightProperty); set => SetValue(CardHeightProperty, value); }
    public double CardMaxWidth { get => (double)GetValue(CardMaxWidthProperty); set => SetValue(CardMaxWidthProperty, value); }
    public double CardMaxHeight { get => (double)GetValue(CardMaxHeightProperty); set => SetValue(CardMaxHeightProperty, value); }
    public bool IsLightDismissEnabled { get => (bool)GetValue(IsLightDismissEnabledProperty); set => SetValue(IsLightDismissEnabledProperty, value); }
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }

    /// <summary>Optional one-shot callback invoked when the current dialog session closes.</summary>
    public Action<bool>? OnResult { get; set; }

    private TaskCompletionSource<bool>? _pendingShow;
    private bool? _requestedCloseResult;
    private Border? _overlay;
    private Border? _card;
    private ButtonBase? _confirmButton;
    private ButtonBase? _cancelButton;

    static ZidimiModalDialog()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiModalDialog), new FrameworkPropertyMetadata(typeof(ZidimiModalDialog)));
    }

    private static void OnHideCancelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiModalDialog dialog)
            dialog.SetValue(CancelButtonVisibilityPropertyKey, (bool)e.NewValue ? Visibility.Collapsed : Visibility.Visible);
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dialog = (ZidimiModalDialog)d;
        dialog.UpdateOpenState();

        // IsOpen can be closed through a TwoWay binding, not only through CloseWithResult().
        // Always complete a pending ShowAsync call so callers can never be left waiting forever.
        if (!(bool)e.NewValue)
        {
            var result = dialog._requestedCloseResult ?? false;
            dialog._requestedCloseResult = null;
            dialog.CompletePendingSession(result);
        }
    }

    public override void OnApplyTemplate()
    {
        DetachTemplatePartHandlers();
        base.OnApplyTemplate();

        _overlay = GetTemplateChild("PART_Overlay") as Border;
        _card = GetTemplateChild("PART_Card") as Border;
        _confirmButton = GetTemplateChild("PART_ConfirmButton") as ButtonBase;
        _cancelButton = GetTemplateChild("PART_CancelButton") as ButtonBase;

        AttachTemplatePartHandlers();
        UpdateOpenState();
    }

    private void AttachTemplatePartHandlers()
    {
        if (_confirmButton != null) _confirmButton.Click += OnConfirmButtonClick;
        if (_cancelButton != null) _cancelButton.Click += OnCancelButtonClick;

        if (_overlay != null)
        {
            _overlay.Focusable = true;
            _overlay.KeyDown += OnOverlayKeyDown;
            _overlay.PreviewMouseDown += OnOverlayPreviewMouseDown;
        }
    }

    private void DetachTemplatePartHandlers()
    {
        if (_confirmButton != null) _confirmButton.Click -= OnConfirmButtonClick;
        if (_cancelButton != null) _cancelButton.Click -= OnCancelButtonClick;

        if (_overlay != null)
        {
            _overlay.KeyDown -= OnOverlayKeyDown;
            _overlay.PreviewMouseDown -= OnOverlayPreviewMouseDown;
        }
    }

    protected virtual void OnConfirmButtonClick(object sender, RoutedEventArgs e)
    {
        var param = ConfirmCommandParameter;
        if (ConfirmCommand != null && ConfirmCommand.CanExecute(param))
        {
            ConfirmCommand.Execute(param);
        }
        CloseWithResult(true);
    }

    protected virtual void OnCancelButtonClick(object sender, RoutedEventArgs e) => CloseWithResult(false);

    private void OnOverlayKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            CloseWithResult(false);
            e.Handled = true;
        }
    }

    private void OnOverlayPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, _overlay)) return;

        if (IsLightDismissEnabled)
            CloseWithResult(false);
        else
            System.Media.SystemSounds.Beep.Play();
    }

    /// <summary>
    /// Opens the dialog and returns the current dialog session task. Repeated calls while the
    /// same dialog is already awaiting a result return the same task instead of orphaning it.
    /// </summary>
    public Task<bool> ShowAsync()
    {
        if (_pendingShow is { Task.IsCompleted: false })
            return _pendingShow.Task;

        _pendingShow = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _requestedCloseResult = null;
        SetCurrentValue(IsOpenProperty, true);
        return _pendingShow.Task;
    }

    public void CloseWithResult(bool result)
    {
        _requestedCloseResult = result;

        if (IsOpen)
        {
            SetCurrentValue(IsOpenProperty, false);
            return;
        }

        // Also make the method safe if a binding closed IsOpen immediately before this call.
        CompletePendingSession(result);
        _requestedCloseResult = null;
    }

    private void CompletePendingSession(bool result)
    {
        var callback = OnResult;
        OnResult = null;

        var pending = _pendingShow;
        _pendingShow = null;

        // Complete the task first so an optional UI callback can never orphan an awaiting caller.
        pending?.TrySetResult(result);

        if (callback is null) return;
        try
        {
            callback(result);
        }
        catch (Exception exception)
        {
            // Result callbacks are convenience hooks; failures must not break dialog lifecycle.
            Trace.TraceError("ZidimiModalDialog.OnResult callback failed: {0}", exception);
        }
    }

    private void UpdateOpenState()
    {
        if (_overlay == null || _card == null) return;

        if (IsOpen)
        {
            _overlay.BeginAnimation(UIElement.OpacityProperty, null);
            _overlay.Visibility = Visibility.Visible;
            _overlay.Opacity = 0;
            _overlay.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0, 1, ZidimiAnimationTiming.Fast));

            var scale = new ScaleTransform(0.92, 0.92);
            _card.RenderTransform = scale;
            _card.RenderTransformOrigin = new Point(0.5, 0.5);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,
                new DoubleAnimation(0.92, 1, ZidimiAnimationTiming.Fast));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty,
                new DoubleAnimation(0.92, 1, ZidimiAnimationTiming.Fast));

            _overlay.Focus();
            return;
        }

        var animation = new DoubleAnimation(_overlay.Opacity, 0, TimeSpan.FromMilliseconds(140));
        animation.Completed += (_, _) =>
        {
            if (!IsOpen && _overlay != null)
                _overlay.Visibility = Visibility.Collapsed;
        };
        _overlay.BeginAnimation(UIElement.OpacityProperty, animation);
    }
}
