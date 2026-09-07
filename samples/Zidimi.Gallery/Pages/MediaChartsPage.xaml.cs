using System.Windows.Controls;
using Zidimi.UI.Wpf.Controls.Chart;

namespace Zidimi.Gallery.Pages;

public partial class MediaChartsPage : UserControl
{
    public MediaChartsPage()
    {
        InitializeComponent();

        DemoBarChart.ItemsSource = new[]
        {
            new BarChartItem { Label = "Jan", Value = 45 },
            new BarChartItem { Label = "Feb", Value = 62 },
            new BarChartItem { Label = "Mar", Value = 84 },
            new BarChartItem { Label = "Apr", Value = 78 },
            new BarChartItem { Label = "May", Value = 95 },
            new BarChartItem { Label = "Jun", Value = 110 }
        };

        DemoLineChart.ItemsSource = new double[] { 28, 45, 36, 65, 52, 78, 92, 85, 115 };

        DemoPieChart.ItemsSource = new[]
        {
            new PieChartItem { Title = "Storage", Value = 42, Brush = TryFindResource("AccentBrush") as System.Windows.Media.Brush },
            new PieChartItem { Title = "Compute", Value = 30, Brush = TryFindResource("SuccessBrush") as System.Windows.Media.Brush },
            new PieChartItem { Title = "Networking", Value = 18, Brush = TryFindResource("WarningBrush") as System.Windows.Media.Brush },
            new PieChartItem { Title = "Other", Value = 10, Brush = TryFindResource("DangerBrush") as System.Windows.Media.Brush }
        };
    }
}
