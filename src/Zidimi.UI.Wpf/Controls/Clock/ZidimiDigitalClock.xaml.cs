using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Zidimi.UI.Wpf.Controls.Clock;

/// <summary>
/// Modern Fluent digital clock with customizable format, date display, AM/PM indicators, and blinking colon separators.
/// </summary>
public class ZidimiDigitalClock : Control
{
    private DispatcherTimer? _timer;
    private bool _blinkState = true;

    public static readonly DependencyProperty DateTimeProperty =
        DependencyProperty.Register(nameof(DateTime), typeof(DateTime?), typeof(ZidimiDigitalClock),
            new FrameworkPropertyMetadata(null, OnTimePropertyChanged));

    public static readonly DependencyProperty IsLiveProperty =
        DependencyProperty.Register(nameof(IsLive), typeof(bool), typeof(ZidimiDigitalClock),
            new FrameworkPropertyMetadata(true, OnIsLiveChanged));

    public static readonly DependencyProperty Is24HourProperty =
        DependencyProperty.Register(nameof(Is24Hour), typeof(bool), typeof(ZidimiDigitalClock),
            new FrameworkPropertyMetadata(true, OnTimePropertyChanged));

    public static readonly DependencyProperty ShowSecondsProperty =
        DependencyProperty.Register(nameof(ShowSeconds), typeof(bool), typeof(ZidimiDigitalClock),
            new FrameworkPropertyMetadata(true, OnTimePropertyChanged));

    public static readonly DependencyProperty ShowDateProperty =
        DependencyProperty.Register(nameof(ShowDate), typeof(bool), typeof(ZidimiDigitalClock),
            new FrameworkPropertyMetadata(true, OnTimePropertyChanged));

    public static readonly DependencyProperty IsBlinkingSeparatorProperty =
        DependencyProperty.Register(nameof(IsBlinkingSeparator), typeof(bool), typeof(ZidimiDigitalClock),
            new FrameworkPropertyMetadata(true, OnTimePropertyChanged));

    public static readonly DependencyProperty DateFormatProperty =
        DependencyProperty.Register(nameof(DateFormat), typeof(string), typeof(ZidimiDigitalClock),
            new FrameworkPropertyMetadata("dddd, MMMM dd, yyyy", OnTimePropertyChanged));

    private static readonly DependencyPropertyKey HoursTextPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HoursText), typeof(string), typeof(ZidimiDigitalClock),
            new PropertyMetadata("00"));
    public static readonly DependencyProperty HoursTextProperty = HoursTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey MinutesTextPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(MinutesText), typeof(string), typeof(ZidimiDigitalClock),
            new PropertyMetadata("00"));
    public static readonly DependencyProperty MinutesTextProperty = MinutesTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey SecondsTextPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SecondsText), typeof(string), typeof(ZidimiDigitalClock),
            new PropertyMetadata("00"));
    public static readonly DependencyProperty SecondsTextProperty = SecondsTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey AmPmTextPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(AmPmText), typeof(string), typeof(ZidimiDigitalClock),
            new PropertyMetadata(string.Empty));
    public static readonly DependencyProperty AmPmTextProperty = AmPmTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey DateTextPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(DateText), typeof(string), typeof(ZidimiDigitalClock),
            new PropertyMetadata(string.Empty));
    public static readonly DependencyProperty DateTextProperty = DateTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsSeparatorVisiblePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsSeparatorVisible), typeof(bool), typeof(ZidimiDigitalClock),
            new PropertyMetadata(true));
    public static readonly DependencyProperty IsSeparatorVisibleProperty = IsSeparatorVisiblePropertyKey.DependencyProperty;

    public DateTime? DateTime
    {
        get => (DateTime?)GetValue(DateTimeProperty);
        set => SetValue(DateTimeProperty, value);
    }

    public bool IsLive
    {
        get => (bool)GetValue(IsLiveProperty);
        set => SetValue(IsLiveProperty, value);
    }

    public bool Is24Hour
    {
        get => (bool)GetValue(Is24HourProperty);
        set => SetValue(Is24HourProperty, value);
    }

    public bool ShowSeconds
    {
        get => (bool)GetValue(ShowSecondsProperty);
        set => SetValue(ShowSecondsProperty, value);
    }

    public bool ShowDate
    {
        get => (bool)GetValue(ShowDateProperty);
        set => SetValue(ShowDateProperty, value);
    }

    public bool IsBlinkingSeparator
    {
        get => (bool)GetValue(IsBlinkingSeparatorProperty);
        set => SetValue(IsBlinkingSeparatorProperty, value);
    }

    public string DateFormat
    {
        get => (string)GetValue(DateFormatProperty);
        set => SetValue(DateFormatProperty, value);
    }

    public string HoursText => (string)GetValue(HoursTextProperty);
    public string MinutesText => (string)GetValue(MinutesTextProperty);
    public string SecondsText => (string)GetValue(SecondsTextProperty);
    public string AmPmText => (string)GetValue(AmPmTextProperty);
    public string DateText => (string)GetValue(DateTextProperty);
    public bool IsSeparatorVisible => (bool)GetValue(IsSeparatorVisibleProperty);

    static ZidimiDigitalClock()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiDigitalClock), new FrameworkPropertyMetadata(typeof(ZidimiDigitalClock)));
    }

    public ZidimiDigitalClock()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        UpdateClock();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (IsLive) StartTimer();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        StopTimer();
    }

    private static void OnIsLiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiDigitalClock clock)
        {
            if ((bool)e.NewValue) clock.StartTimer();
            else clock.StopTimer();
            clock.UpdateClock();
        }
    }

    private static void OnTimePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiDigitalClock clock)
            clock.UpdateClock();
    }

    private void StartTimer()
    {
        if (_timer == null)
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _timer.Tick += (s, e) =>
            {
                _blinkState = !_blinkState;
                UpdateClock();
            };
        }
        if (!_timer.IsEnabled) _timer.Start();
    }

    private void StopTimer()
    {
        _timer?.Stop();
    }

    private void UpdateClock()
    {
        DateTime time = DateTime ?? (IsLive ? System.DateTime.Now : System.DateTime.Today);

        if (Is24Hour)
        {
            SetValue(HoursTextPropertyKey, time.ToString("HH", CultureInfo.InvariantCulture));
            SetValue(AmPmTextPropertyKey, string.Empty);
        }
        else
        {
            SetValue(HoursTextPropertyKey, time.ToString("hh", CultureInfo.InvariantCulture));
            SetValue(AmPmTextPropertyKey, time.ToString("tt", CultureInfo.InvariantCulture));
        }

        SetValue(MinutesTextPropertyKey, time.ToString("mm", CultureInfo.InvariantCulture));
        SetValue(SecondsTextPropertyKey, time.ToString("ss", CultureInfo.InvariantCulture));

        if (ShowDate && !string.IsNullOrEmpty(DateFormat))
        {
            SetValue(DateTextPropertyKey, time.ToString(DateFormat, CultureInfo.CurrentCulture));
        }
        else
        {
            SetValue(DateTextPropertyKey, string.Empty);
        }

        bool sepVisible = !IsBlinkingSeparator || _blinkState;
        SetValue(IsSeparatorVisiblePropertyKey, sepVisible);
    }
}
