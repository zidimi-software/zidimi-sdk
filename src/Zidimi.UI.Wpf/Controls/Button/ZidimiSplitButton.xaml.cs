using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Zidimi.UI.Wpf.Controls.Menu;

namespace Zidimi.UI.Wpf.Controls.Button;

/// <summary>
/// A split button control combining a primary action button and a dropdown menu trigger.
/// </summary>
[TemplatePart(Name = PrimaryButtonPartName, Type = typeof(System.Windows.Controls.Button))]
[TemplatePart(Name = DropDownButtonPartName, Type = typeof(System.Windows.Controls.Button))]
public class ZidimiSplitButton : System.Windows.Controls.Button
{
    private const string PrimaryButtonPartName = "PART_PrimaryButton";
    private const string DropDownButtonPartName = "PART_DropDownButton";

    private System.Windows.Controls.Button? _primaryButton;
    private System.Windows.Controls.Button? _dropDownButton;

    public static readonly DependencyProperty MenuProperty =
        DependencyProperty.Register(
            nameof(Menu),
            typeof(System.Windows.Controls.ContextMenu),
            typeof(ZidimiSplitButton),
            new PropertyMetadata(null));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ZidimiSplitButton),
            new PropertyMetadata(new CornerRadius(6)));

    public System.Windows.Controls.ContextMenu? Menu
    {
        get => (System.Windows.Controls.ContextMenu?)GetValue(MenuProperty);
        set => SetValue(MenuProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    static ZidimiSplitButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiSplitButton),
            new FrameworkPropertyMetadata(typeof(ZidimiSplitButton)));

        MenuProperty.OverrideMetadata(
            typeof(ZidimiContextMenu),
            new FrameworkPropertyMetadata(null, null));
    }

    public override void OnApplyTemplate()
    {
        if (_primaryButton is not null)
            _primaryButton.Click -= OnPrimaryButtonClick;

        if (_dropDownButton is not null)
            _dropDownButton.Click -= OnDropDownButtonClick;

        base.OnApplyTemplate();

        _primaryButton = GetTemplateChild(PrimaryButtonPartName) as System.Windows.Controls.Button;
        _dropDownButton = GetTemplateChild(DropDownButtonPartName) as System.Windows.Controls.Button;

        if (_primaryButton is not null)
            _primaryButton.Click += OnPrimaryButtonClick;

        if (_dropDownButton is not null)
            _dropDownButton.Click += OnDropDownButtonClick;
    }

    private void OnPrimaryButtonClick(object sender, RoutedEventArgs e)
    {
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
    }

    private void OnDropDownButtonClick(object sender, RoutedEventArgs e)
    {
        if (Menu is null)
            return;

        Menu.PlacementTarget = this;
        Menu.Placement = PlacementMode.Bottom;
        Menu.HorizontalOffset = 0;
        Menu.IsOpen = true;
    }
}
