using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Zidimi.UI.Wpf.Controls.EmptyState;

/// <summary>
/// Friendly empty state placeholder view with icon, title, description, and action button.
/// </summary>
public class ZidimiEmptyState : Control
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(ZidimiEmptyState), new PropertyMetadata("No items found"));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(ZidimiEmptyState), new PropertyMetadata("There is nothing to display here right now."));

    public static readonly DependencyProperty IconDataProperty =
        DependencyProperty.Register(nameof(IconData), typeof(Geometry), typeof(ZidimiEmptyState), new PropertyMetadata(null));

    public static readonly DependencyProperty ActionTextProperty =
        DependencyProperty.Register(nameof(ActionText), typeof(string), typeof(ZidimiEmptyState), new PropertyMetadata(string.Empty, OnActionTextChanged));

    public static readonly DependencyProperty ActionCommandProperty =
        DependencyProperty.Register(nameof(ActionCommand), typeof(ICommand), typeof(ZidimiEmptyState), new PropertyMetadata(null));

    public static readonly DependencyProperty ActionVisibilityProperty =
        DependencyProperty.Register(nameof(ActionVisibility), typeof(Visibility), typeof(ZidimiEmptyState), new PropertyMetadata(Visibility.Collapsed));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public Geometry? IconData
    {
        get => (Geometry?)GetValue(IconDataProperty);
        set => SetValue(IconDataProperty, value);
    }

    public string ActionText
    {
        get => (string)GetValue(ActionTextProperty);
        set => SetValue(ActionTextProperty, value);
    }

    public ICommand? ActionCommand
    {
        get => (ICommand?)GetValue(ActionCommandProperty);
        set => SetValue(ActionCommandProperty, value);
    }

    public Visibility ActionVisibility
    {
        get => (Visibility)GetValue(ActionVisibilityProperty);
        set => SetValue(ActionVisibilityProperty, value);
    }

    static ZidimiEmptyState()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiEmptyState), new FrameworkPropertyMetadata(typeof(ZidimiEmptyState)));
    }

    private static void OnActionTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiEmptyState state)
        {
            state.ActionVisibility = string.IsNullOrEmpty((string)e.NewValue) ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
