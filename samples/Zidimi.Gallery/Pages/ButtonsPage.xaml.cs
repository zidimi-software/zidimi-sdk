using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Zidimi.Gallery.Pages;

public partial class ButtonsPage : UserControl
{
    public ButtonsPage()
    {
        InitializeComponent();
    }

    private void OnProgressButtonClick(object sender, RoutedEventArgs e)
    {
        DemoProgressBtn.IsBusy = true;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (s, args) =>
        {
            timer.Stop();
            DemoProgressBtn.IsBusy = false;
        };
        timer.Start();
    }
}
