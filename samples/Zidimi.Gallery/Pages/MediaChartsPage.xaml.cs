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
            new ChartItem { Label = "Jan", Value = 45 },
            new ChartItem { Label = "Feb", Value = 62 },
            new ChartItem { Label = "Mar", Value = 84 },
            new ChartItem { Label = "Apr", Value = 78 },
            new ChartItem { Label = "May", Value = 95 },
            new ChartItem { Label = "Jun", Value = 110 }
        };

        DemoLineChart.ItemsSource = new double[] { 28, 45, 36, 65, 52, 78, 92, 85, 115 };

        DemoDonutChart.ItemsSource = new[]
        {
            new ChartItem { Label = "Storage", Value = 42, Brush = TryFindResource("AccentBrush") as System.Windows.Media.Brush },
            new ChartItem { Label = "Compute", Value = 30, Brush = TryFindResource("SuccessBrush") as System.Windows.Media.Brush },
            new ChartItem { Label = "Networking", Value = 18, Brush = TryFindResource("WarningBrush") as System.Windows.Media.Brush },
            new ChartItem { Label = "Other", Value = 10, Brush = TryFindResource("DangerBrush") as System.Windows.Media.Brush }
        };
    }
}