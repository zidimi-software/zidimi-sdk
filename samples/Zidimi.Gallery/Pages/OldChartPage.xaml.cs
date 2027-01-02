using System.Windows;
using System.Windows.Controls;
using Zidimi.UI.Wpf.Controls.Chart;

namespace Zidimi.Gallery.Pages;

public partial class OldChartPage : UserControl
{
    public OldChartPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var barData = new[]
        {
            new BarChartItem("Jan", 45),
            new BarChartItem("Feb", 62),
            new BarChartItem("Mar", 84),
            new BarChartItem("Apr", 78),
            new BarChartItem("May", 95),
            new BarChartItem("Jun", 110)
        };

        var lineData = new[] { 45.0, 62.0, 84.0, 78.0, 95.0, 110.0 };

        var pieData = new[]
        {
            new PieChartItem("Jan", 45),
            new PieChartItem("Feb", 62),
            new PieChartItem("Mar", 84),
            new PieChartItem("Apr", 78),
            new PieChartItem("May", 95)
        };

        DedicatedBarVertical.ItemsSource = barData;
        DedicatedBarHorizontal.ItemsSource = barData;
        DedicatedLine.ItemsSource = lineData;
        DedicatedPie.ItemsSource = pieData;
    }
}
