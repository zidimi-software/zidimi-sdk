using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.ComboBox;

/// <summary>
/// Native WPF <see cref="ComboBox"/> behavior with Zidimi presentation from
/// <c>Controls/ComboBox/ZidimiComboBox.xaml</c>.
/// </summary>
public class ZidimiComboBox : System.Windows.Controls.ComboBox
{

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register("CornerRadius", typeof(CornerRadius), typeof(ZidimiComboBox), new PropertyMetadata(new CornerRadius(0)));

    public CornerRadius CornerRadius
    {
        get { return (CornerRadius)GetValue(CornerRadiusProperty); }
        set { SetValue(CornerRadiusProperty, value); }
    }

    static ZidimiComboBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiComboBox),
            new FrameworkPropertyMetadata(typeof(ZidimiComboBox)));
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new ZidimiComboBoxItem();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is ComboBoxItem;
    }
}
