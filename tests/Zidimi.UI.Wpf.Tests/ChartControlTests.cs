using System.Collections.ObjectModel;
using System.Windows.Media;
using Zidimi.UI.Wpf.Controls.Chart;

namespace Zidimi.UI.Wpf.Tests;

public sealed class ChartControlTests
{
    [Fact]
    public async Task PieChart_PropertiesAndPercentages_AreCalculated()
    {
        await StaTestHost.RunAsync(() =>
        {
            var chart = new ZidimiPieChart();
            var items = new ObservableCollection<PieChartItem>
            {
                new("Videos", 60.0),
                new("Music", 30.0),
                new("Docs", 10.0)
            };
            chart.ItemsSource = items;
            chart.HoleRatio = 0.6; // Donut mode

            Assert.Equal(0.6, chart.HoleRatio);
            Assert.Same(items, chart.ItemsSource);
            Assert.Equal(3, chart.LegendItems.Count);
            Assert.Equal(0.6, items[0].Percentage, 2);
            Assert.Equal(0.3, items[1].Percentage, 2);
            Assert.Equal(0.1, items[2].Percentage, 2);
        });
    }

    [Fact]
    public async Task PieChart_MeasureOverride_AllocatesSpaceForChartAndLegend()
    {
        await StaTestHost.RunAsync(() =>
        {
            var chart = new ZidimiPieChart
            {
                Height = 170,
                ShowLegend = true,
                LegendPlacement = System.Windows.Controls.Dock.Right
            };

            chart.Measure(new System.Windows.Size(double.PositiveInfinity, 170));
            Assert.True(chart.DesiredSize.Width >= 170 + 140, $"Expected desired width >= 310, got {chart.DesiredSize.Width}");
            Assert.Equal(170, chart.DesiredSize.Height);
        });
    }

    [Fact]
    public async Task BarChart_PropertiesAndData_AreAssigned()
    {
        await StaTestHost.RunAsync(() =>
        {
            var chart = new ZidimiBarChart();
            var items = new ObservableCollection<BarChartItem>
            {
                new("Mon", 20.0),
                new("Tue", 45.0),
                new("Wed", 80.0)
            };
            chart.ItemsSource = items;
            chart.ShowGridLines = true;
            chart.ShowValues = true;

            Assert.True(chart.ShowGridLines);
            Assert.True(chart.ShowValues);
            Assert.Same(items, chart.ItemsSource);
        });
    }

    [Fact]
    public async Task LineChart_Properties_AreAssigned()
    {
        await StaTestHost.RunAsync(() =>
        {
            var chart = new ZidimiLineChart();
            double[] data = [10, 25, 40, 30, 65, 80, 55];
            chart.ItemsSource = data;
            chart.IsAreaFilled = true;
            chart.IsCurved = true;

            Assert.True(chart.IsAreaFilled);
            Assert.True(chart.IsCurved);
            Assert.Same(data, chart.ItemsSource);
        });
    }

    [Fact]
    public async Task Gauge_Properties_CoerceAndStoreValues()
    {
        await StaTestHost.RunAsync(() =>
        {
            var gauge = new ZidimiGauge
            {
                Minimum = 0,
                Maximum = 100,
                Value = 75,
                Unit = "°C",
                Title = "CPU Temp"
            };

            Assert.Equal(75, gauge.Value);
            Assert.Equal("°C", gauge.Unit);
            Assert.Equal("CPU Temp", gauge.Title);
        });
    }
}
