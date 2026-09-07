using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Zidimi.Gallery.Controls;

public enum GalleryToastType
{
    Success,
    Info,
    Warning,
    Danger,
    Social
}

public partial class GalleryToastCard : UserControl
{
    public event Action? CloseRequested;
    public event Action? PrimaryActionClicked;

    private Storyboard? _progressStoryboard;
    private TimeSpan _duration = TimeSpan.FromSeconds(3);

    public GalleryToastCard()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        MouseEnter += OnCardMouseEnter;
        MouseLeave += OnCardMouseLeave;
    }

    public void Configure(
        GalleryToastType type,
        string title,
        string message,
        string category = "Zidimi Gallery",
        string timestamp = "Just now",
        string primaryAction = "View Details",
        string secondaryAction = "Dismiss",
        TimeSpan? duration = null)
    {
        TitleTextBlock.Text = title;
        MessageTextBlock.Text = message;
        CategoryText.Text = category;
        TimestampText.Text = timestamp;
        PrimaryActionButton.Content = primaryAction;
        SecondaryActionButton.Content = secondaryAction;

        if (duration.HasValue)
        {
            _duration = duration.Value;
        }

        ApplyVariantTheme(type);

        if (IsLoaded)
        {
            StartCountdownAnimation();
        }
    }

    private void ApplyVariantTheme(GalleryToastType type)
    {
        var app = Application.Current;

        switch (type)
        {
            case GalleryToastType.Success:
                VariantBadgeBorder.Background = (Brush?)app?.TryFindResource("SuccessSoftBrush") ?? new SolidColorBrush(Color.FromArgb(40, 16, 185, 129));
                VariantIconPath.Fill = (Brush?)app?.TryFindResource("SuccessBrush") ?? new SolidColorBrush(Color.FromRgb(16, 185, 129));
                VariantIconPath.Data = (Geometry?)app?.TryFindResource("Icon.Status.Success") ?? Geometry.Parse("M9,16.17L4.83,12L3.41,13.41L9,19L21,7L19.59,5.59L9,16.17Z");
                CountdownProgressBar.Foreground = VariantIconPath.Fill;
                break;

            case GalleryToastType.Warning:
                VariantBadgeBorder.Background = (Brush?)app?.TryFindResource("WarningSoftBrush") ?? new SolidColorBrush(Color.FromArgb(40, 245, 158, 11));
                VariantIconPath.Fill = (Brush?)app?.TryFindResource("WarningBrush") ?? new SolidColorBrush(Color.FromRgb(245, 158, 11));
                VariantIconPath.Data = (Geometry?)app?.TryFindResource("Icon.Status.Warning") ?? Geometry.Parse("M12,2L1,21H23L12,2M12,6L19.53,19H4.47L12,6M11,10V14H13V10H11M11,16V18H13V16H11Z");
                CountdownProgressBar.Foreground = VariantIconPath.Fill;
                break;

            case GalleryToastType.Danger:
                VariantBadgeBorder.Background = (Brush?)app?.TryFindResource("DangerSoftBrush") ?? new SolidColorBrush(Color.FromArgb(40, 239, 68, 68));
                VariantIconPath.Fill = (Brush?)app?.TryFindResource("DangerBrush") ?? new SolidColorBrush(Color.FromRgb(239, 68, 68));
                VariantIconPath.Data = (Geometry?)app?.TryFindResource("Icon.Status.Warning") ?? Geometry.Parse("M12,2L1,21H23L12,2M12,6L19.53,19H4.47L12,6M11,10V14H13V10H11M11,16V18H13V16H11Z");
                CountdownProgressBar.Foreground = VariantIconPath.Fill;
                break;

            case GalleryToastType.Social:
                VariantBadgeBorder.Background = new SolidColorBrush(Color.FromArgb(40, 168, 85, 247));
                VariantIconPath.Fill = new SolidColorBrush(Color.FromRgb(168, 85, 247));
                VariantIconPath.Data = (Geometry?)app?.TryFindResource("Icon.Comm.Chat.Filled") ?? Geometry.Parse("M20,2H4A2,2 0 0,0 2,4V22L6,18H20A2,2 0 0,0 22,16V4A2,2 0 0,0 20,2Z");
                CountdownProgressBar.Foreground = VariantIconPath.Fill;
                break;

            case GalleryToastType.Info:
            default:
                VariantBadgeBorder.Background = (Brush?)app?.TryFindResource("AccentSoftBrush") ?? new SolidColorBrush(Color.FromArgb(40, 59, 130, 246));
                VariantIconPath.Fill = (Brush?)app?.TryFindResource("AccentBrush") ?? new SolidColorBrush(Color.FromRgb(59, 130, 246));
                VariantIconPath.Data = (Geometry?)app?.TryFindResource("Icon.Status.Info") ?? Geometry.Parse("M13,9H11V7H13M13,17H11V11H13M12,2A10,10 0 1,0 22,12A10,10 0 0,0 12,2Z");
                CountdownProgressBar.Foreground = VariantIconPath.Fill;
                break;
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        StartCountdownAnimation();
    }

    private void StartCountdownAnimation()
    {
        _progressStoryboard?.Stop();

        if (_duration <= TimeSpan.Zero)
        {
            CountdownProgressBar.Visibility = Visibility.Collapsed;
            return;
        }

        CountdownProgressBar.Visibility = Visibility.Visible;

        var animation = new DoubleAnimation
        {
            From = 100.0,
            To = 0.0,
            Duration = new Duration(_duration),
            FillBehavior = FillBehavior.HoldEnd
        };

        _progressStoryboard = new Storyboard();
        _progressStoryboard.Children.Add(animation);
        Storyboard.SetTarget(animation, CountdownProgressBar);
        Storyboard.SetTargetProperty(animation, new PropertyPath(ProgressBar.ValueProperty));

        _progressStoryboard.Begin();
    }

    private void OnCardMouseEnter(object sender, MouseEventArgs e)
    {
        _progressStoryboard?.Pause();
    }

    private void OnCardMouseLeave(object sender, MouseEventArgs e)
    {
        _progressStoryboard?.Resume();
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke();
    }

    private void OnPrimaryActionClick(object sender, RoutedEventArgs e)
    {
        PrimaryActionClicked?.Invoke();
        CloseRequested?.Invoke();
    }

    private void OnSecondaryActionClick(object sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke();
    }
}
