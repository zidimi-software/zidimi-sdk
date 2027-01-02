using System.Collections.ObjectModel;
using Zidimi.UI.Wpf.Controls.Chart;

namespace Zidimi.UI.Wpf.Tests;

public sealed class ChartControlTests
{
    [Fact]
    public async Task Chart_PieType_PropertiesAndItems_AreAssigned()
    {
        await StaTestHost.RunAsync(() =>
        {
            var chart = new ZidimiChart
            {
                Type = ChartType.Donut,
                InnerRadiusRatio = 0.6 // Donut mode
            };
            var items = new ObservableCollection<ChartItem>
            {
                new("Videos", 60.0),
                new("Music", 30.0),
                new("Docs", 10.0)
            };
            chart.ItemsSource = items;

            Assert.Equal(ChartType.Donut, chart.Type);
            Assert.Equal(0.6, chart.InnerRadiusRatio);
            Assert.Same(items, chart.ItemsSource);
            Assert.Equal(3, items.Count);
            Assert.Equal(60.0, items[0].Value);
            Assert.Equal(30.0, items[1].Value);
            Assert.Equal(10.0, items[2].Value);
        });
    }

    [Fact]
    public async Task Chart_MultiSeries_CollectionIsAssigned()
    {
        await StaTestHost.RunAsync(() =>
        {
            var chart = new ZidimiChart { Type = ChartType.Line };
            var series = new ChartSeriesCollection
            {
                new ChartSeries("Temperature", [10.0, 25.0, 40.0]),
                new ChartSeries("Humidity", [55.0, 60.0, 65.0])
            };
            chart.Series = series;

            Assert.Same(series, chart.Series);
            Assert.Equal(2, chart.Series.Count);
            Assert.Equal("Temperature", chart.Series[0].Name);
            Assert.Equal(3, chart.Series[0].Values!.Count);
            Assert.Equal(40.0, chart.Series[0].Values![2]);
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
    public async Task Chart_LineType_Properties_AreAssigned()
    {
        await StaTestHost.RunAsync(() =>
        {
            var chart = new ZidimiChart
            {
                Type = ChartType.Spline, // curved line variant
                ShowValues = true
            };
            double[] data = [10, 25, 40, 30, 65, 80, 55];
            chart.ItemsSource = data;

            Assert.Equal(ChartType.Spline, chart.Type);
            Assert.True(chart.ShowValues);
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
