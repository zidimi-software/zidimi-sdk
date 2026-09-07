using Zidimi.UI.Wpf.Animations;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Zidimi.UI.Wpf.Controls.Carousel;

public enum CarouselTransition
{
    SlideAndFade, // Combined horizontal slide, opacity fade and subtle scale
    Slide,        // Classic slide in and slide out
    Fade,         // Smooth crossfade in and fade out
    Fly,          // Vertical lift & elevation fly in / fly out
    Zoom          // Scale zoom in and zoom out
}

public class CarouselItemChangedEventArgs : RoutedEventArgs
{
    public int OldIndex { get; }
    public int NewIndex { get; }

    public CarouselItemChangedEventArgs(RoutedEvent routedEvent, int oldIndex, int newIndex)
        : base(routedEvent)
    {
        OldIndex = oldIndex;
        NewIndex = newIndex;
    }
}

public class CarouselIndicatorItem : INotifyPropertyChanged
{
    public int Index { get; set; }

    private bool _isActive;
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive != value)
            {
                _isActive = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsActive)));
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>
/// Modern image and banner carousel slider supporting multiple transition effects: Slide In/Out, Fade In/Out, Fly In/Out, Zoom In/Out.
/// </summary>
public class ZidimiCarousel : ItemsControl
{
    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(nameof(SelectedIndex), typeof(int), typeof(ZidimiCarousel),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedIndexChanged, CoerceSelectedIndex));

    public static readonly DependencyProperty AutoPlayProperty =
        DependencyProperty.Register(nameof(AutoPlay), typeof(bool), typeof(ZidimiCarousel),
            new PropertyMetadata(true, OnAutoPlayChanged));

    public static readonly DependencyProperty IntervalProperty =
        DependencyProperty.Register(nameof(Interval), typeof(TimeSpan), typeof(ZidimiCarousel),
            new PropertyMetadata(TimeSpan.FromSeconds(3.5), OnIntervalChanged), IsPositiveInterval);

    public static readonly DependencyProperty TransitionProperty =
        DependencyProperty.Register(nameof(Transition), typeof(CarouselTransition), typeof(ZidimiCarousel),
            new PropertyMetadata(CarouselTransition.SlideAndFade));

    public static readonly DependencyProperty TransitionDurationProperty =
        DependencyProperty.Register(nameof(TransitionDuration), typeof(TimeSpan), typeof(ZidimiCarousel),
            new PropertyMetadata(ZidimiAnimationTiming.Emphasis), IsNonNegativeDuration);

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ZidimiCarousel),
            new PropertyMetadata(new CornerRadius(10)));

    public static readonly RoutedEvent SelectionChangedEvent =
        EventManager.RegisterRoutedEvent(nameof(SelectionChanged), RoutingStrategy.Bubble,
            typeof(EventHandler<CarouselItemChangedEventArgs>), typeof(ZidimiCarousel));

    public event EventHandler<CarouselItemChangedEventArgs> SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public bool AutoPlay
    {
        get => (bool)GetValue(AutoPlayProperty);
        set => SetValue(AutoPlayProperty, value);
    }

    public TimeSpan Interval
    {
        get => (TimeSpan)GetValue(IntervalProperty);
        set => SetValue(IntervalProperty, value);
    }

    public CarouselTransition Transition
    {
        get => (CarouselTransition)GetValue(TransitionProperty);
        set => SetValue(TransitionProperty, value);
    }

    public TimeSpan TransitionDuration
    {
        get => (TimeSpan)GetValue(TransitionDurationProperty);
        set => SetValue(TransitionDurationProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public ObservableCollection<CarouselIndicatorItem> Indicators { get; } = [];

    private DispatcherTimer? _timer;
    private readonly CarouselTransitionEngine _transitionEngine = new();

    static ZidimiCarousel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiCarousel), new FrameworkPropertyMetadata(typeof(ZidimiCarousel)));
    }

    public ZidimiCarousel()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        MouseEnter += OnMouseEnter;
        MouseLeave += OnMouseLeave;
        PreviewKeyDown += OnPreviewKeyDown;
        AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnButtonClick), true);
    }

    private void OnMouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _timer?.Stop();
    }

    private void OnMouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        StartOrStopTimer();
    }

    private void OnPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Left)
        {
            Previous();
            RestartTimer();
            e.Handled = true;
        }
        else if (e.Key == System.Windows.Input.Key.Right)
        {
            Next();
            RestartTimer();
            e.Handled = true;
        }
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _transitionEngine.AttachTemplate(this);

        if (GetTemplateChild("PART_PrevButton") is System.Windows.Controls.Button prevBtn)
        {
            prevBtn.Click -= OnPrevButtonClick;
            prevBtn.Click += OnPrevButtonClick;
        }

        if (GetTemplateChild("PART_NextButton") is System.Windows.Controls.Button nextBtn)
        {
            nextBtn.Click -= OnNextButtonClick;
            nextBtn.Click += OnNextButtonClick;
        }

        RebuildIndicators();
        _transitionEngine.Reset(Items, SelectedIndex, Indicators);
    }

    private void OnPrevButtonClick(object sender, RoutedEventArgs e)
    {
        Previous();
        RestartTimer();
        e.Handled = true;
    }

    private void OnNextButtonClick(object sender, RoutedEventArgs e)
    {
        Next();
        RestartTimer();
        e.Handled = true;
    }

    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        CoerceValue(SelectedIndexProperty);
        RebuildIndicators();
        _transitionEngine.Reset(Items, SelectedIndex, Indicators);
        StartOrStopTimer();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        StartOrStopTimer();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _timer?.Stop();
    }

    private static object CoerceSelectedIndex(DependencyObject d, object baseValue)
    {
        var carousel = (ZidimiCarousel)d;
        if (carousel.Items.Count == 0)
            return 0;

        return Math.Clamp((int)baseValue, 0, carousel.Items.Count - 1);
    }

    private static bool IsPositiveInterval(object value)
        => value is TimeSpan interval && interval > TimeSpan.Zero;

    private static bool IsNonNegativeDuration(object value)
        => value is TimeSpan duration && duration >= TimeSpan.Zero;

    private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ZidimiCarousel c) return;

        int oldIdx = (int)e.OldValue;
        int newIdx = (int)e.NewValue;

        if (c.Items.Count == 0)
        {
            c._transitionEngine.Reset(c.Items, c.SelectedIndex, c.Indicators);
            return;
        }

        if (c.IsLoaded)
            c._transitionEngine.Animate(c.Items, oldIdx, newIdx, c.Transition, c.TransitionDuration, c.ActualWidth, c.Indicators);
        else
            c._transitionEngine.Reset(c.Items, newIdx, c.Indicators);

        if (oldIdx != newIdx)
            c.RaiseEvent(new CarouselItemChangedEventArgs(SelectionChangedEvent, oldIdx, newIdx));
    }

    private static void OnAutoPlayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiCarousel c)
        {
            c.StartOrStopTimer();
        }
    }

    private static void OnIntervalChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiCarousel c && c._timer != null)
        {
            c._timer.Interval = (TimeSpan)e.NewValue;
        }
    }

    private void StartOrStopTimer()
    {
        if (AutoPlay && Items.Count > 1)
        {
            if (_timer == null)
            {
                _timer = new DispatcherTimer { Interval = Interval };
                _timer.Tick += OnTimerTick;
            }
            _timer.Start();
        }
        else
        {
            _timer?.Stop();
        }
    }

    private void OnTimerTick(object? sender, EventArgs e) => Next();

    public void Next()
    {
        if (Items.Count <= 0) return;
        SelectedIndex = (SelectedIndex + 1) % Items.Count;
    }

    public void Previous()
    {
        if (Items.Count <= 0) return;
        SelectedIndex = (SelectedIndex - 1 + Items.Count) % Items.Count;
    }

    private void RebuildIndicators()
    {
        Indicators.Clear();
        for (int i = 0; i < Items.Count; i++)
        {
            Indicators.Add(new CarouselIndicatorItem
            {
                Index = i,
                IsActive = (i == SelectedIndex)
            });
        }
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        System.Windows.Controls.Button? btn = e.Source as System.Windows.Controls.Button;
        if (btn == null && e.OriginalSource is DependencyObject current)
        {
            while (current != null)
            {
                if (current is System.Windows.Controls.Button b)
                {
                    btn = b;
                    break;
                }
                current = VisualTreeHelper.GetParent(current);
            }
        }

        if (btn?.Tag != null)
        {
            string tag = btn.Tag.ToString() ?? string.Empty;
            if (tag == "PREV")
            {
                Previous();
                RestartTimer();
                e.Handled = true;
            }
            else if (tag == "NEXT")
            {
                Next();
                RestartTimer();
                e.Handled = true;
            }
            else if (int.TryParse(tag, out int index))
            {
                SelectedIndex = index;
                RestartTimer();
                e.Handled = true;
            }
        }
    }

    private void RestartTimer()
    {
        if (AutoPlay && _timer != null && _timer.IsEnabled)
        {
            _timer.Stop();
            _timer.Start();
        }
    }
}
