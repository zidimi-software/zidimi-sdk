using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Zidimi.UI.Wpf.Controls.Chart;

namespace Zidimi.Gallery.Pages;

public partial class UnifiedChartPage : UserControl
{
    public UnifiedChartPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Basic categorical data
        var basicData = new[]
        {
            new ChartItem("Jan", 45),
            new ChartItem("Feb", 62),
            new ChartItem("Mar", 84),
            new ChartItem("Apr", 78),
            new ChartItem("May", 95),
            new ChartItem("Jun", 110)
        };

        // Data with negative values for diverging bar
        var divergingData = new[]
        {
            new ChartItem("Q1", 60),
            new ChartItem("Q2", 35),
            new ChartItem("Q3", 15),
            new ChartItem("Q4", -20),
            new ChartItem("Q5", -45),
            new ChartItem("Q6", -70)
        };

        // Waterfall data
        var waterfallData = new[]
        {
            new ChartItem("Start", 100),
            new ChartItem("Revenue", 40),
            new ChartItem("Cost", -25),
            new ChartItem("Marketing", -15),
            new ChartItem("Ops", -10),
            new ChartItem("Tax", -8),
            new ChartItem("Net", 0) // will be computed
        };

        // Candlestick/OHLC data: mỗi nến 4 giá trị Open, High, Low, Close.
        var candleData = new List<ChartItem>
        {
            new ChartItem("D1 O", 42), new ChartItem("D1 H", 48), new ChartItem("D1 L", 40), new ChartItem("D1 C", 46),
            new ChartItem("D2 O", 46), new ChartItem("D2 H", 52), new ChartItem("D2 L", 44), new ChartItem("D2 C", 50),
            new ChartItem("D3 O", 50), new ChartItem("D3 H", 55), new ChartItem("D3 L", 47), new ChartItem("D3 C", 48),
            new ChartItem("D4 O", 48), new ChartItem("D4 H", 54), new ChartItem("D4 L", 46), new ChartItem("D4 C", 53),
            new ChartItem("D5 O", 53), new ChartItem("D5 H", 58), new ChartItem("D5 L", 50), new ChartItem("D5 C", 51),
            new ChartItem("D6 O", 51), new ChartItem("D6 H", 57), new ChartItem("D6 L", 49), new ChartItem("D6 C", 56)
        };

        // Multi-series data (kèm nhãn hạng mục T1..T6 cho trục X)
        var catLabels = new[] { "T1", "T2", "T3", "T4", "T5", "T6" };
        var seriesData = new ChartSeriesCollection
        {
            new ChartSeries("Product A", new[] { 45.0, 62.0, 84.0, 78.0, 95.0, 110.0 }, TryFindResource("AccentBrush") as Brush, catLabels),
            new ChartSeries("Product B", new[] { 38.0, 55.0, 70.0, 65.0, 82.0, 98.0 }, TryFindResource("SuccessBrush") as Brush),
            new ChartSeries("Product C", new[] { 52.0, 48.0, 78.0, 85.0, 90.0, 105.0 }, TryFindResource("WarningBrush") as Brush)
        };

        // Radar/Parallel coordinates data
        var radarSeries = new ChartSeriesCollection
        {
            new ChartSeries("Team Alpha", new[] { 90.0, 60.0, 75.0, 50.0, 80.0, 65.0 }, TryFindResource("AccentBrush") as Brush),
            new ChartSeries("Team Beta", new[] { 55.0, 85.0, 50.0, 75.0, 45.0, 90.0 }, TryFindResource("SuccessBrush") as Brush)
        };

        // Scatter/bubble data: Label dạng "x,y" để vẽ đúng trục 2 chiều.
        var scatterData = new[]
        {
            new ChartItem("12, 28", 28),
            new ChartItem("24, 45", 45),
            new ChartItem("30, 36", 36),
            new ChartItem("42, 65", 65),
            new ChartItem("48, 52", 52),
            new ChartItem("60, 78", 78),
            new ChartItem("72, 92", 92),
            new ChartItem("80, 70", 85),
            new ChartItem("92, 115", 115)
        };

        // Pareto data (already sorted descending)
        var paretoData = new[]
        {
            new ChartItem("Defect A", 90),
            new ChartItem("Defect B", 60),
            new ChartItem("Defect C", 40),
            new ChartItem("Defect D", 25),
            new ChartItem("Defect E", 15),
            new ChartItem("Defect F", 10),
            new ChartItem("Defect G", 6)
        };

        // Funnel data
        var funnelData = new[]
        {
            new ChartItem("Visitors", 100),
            new ChartItem("Signups", 74),
            new ChartItem("Trials", 50),
            new ChartItem("Purchases", 32),
            new ChartItem("Renewals", 20)
        };

        // Distribution data (larger sample for histogram/density)
        var distributionData = new List<ChartItem>();
        var rand = new Random(42);
        for (int i = 0; i < 200; i++)
        {
            double val = rand.NextGaussian(50, 15);
            distributionData.Add(new ChartItem($"V{i}", Math.Max(0, val)));
        }

        // Box plot / violin data (multiple groups)
        var boxPlotSeries = new ChartSeriesCollection
        {
            new ChartSeries("Group A", new[] { 15.0, 30.0, 48.0, 62.0, 85.0 }, TryFindResource("AccentBrush") as Brush),
            new ChartSeries("Group B", new[] { 25.0, 45.0, 55.0, 72.0, 90.0 }, TryFindResource("SuccessBrush") as Brush),
            new ChartSeries("Group C", new[] { 10.0, 22.0, 35.0, 50.0, 70.0 }, TryFindResource("WarningBrush") as Brush),
            new ChartSeries("Group D", new[] { 35.0, 55.0, 68.0, 80.0, 95.0 }, TryFindResource("DangerBrush") as Brush)
        };
        var boxPlotValues = boxPlotSeries.SelectMany(s => s.Values ?? Array.Empty<double>()).ToList();

        // Heatmap/Calendar data
        var heatmapData = new List<ChartItem>();
        for (int y = 0; y < 10; y++)
        {
            for (int x = 0; x < 10; x++)
            {
                heatmapData.Add(new ChartItem($"{x},{y}", rand.NextDouble() * 100));
            }
        }

        // Calendar heatmap (365 days)
        var calendarData = new List<ChartItem>();
        for (int i = 0; i < 365; i++)
        {
            calendarData.Add(new ChartItem($"Day {i+1}", rand.NextDouble() * 100));
        }

        // Correlation matrix (6x6)
        var corrData = new List<ChartItem>();
        var vars = new[] { "A", "B", "C", "D", "E", "F" };
        for (int i = 0; i < 6; i++)
        {
            for (int j = 0; j < 6; j++)
            {
                double val = i == j ? 1.0 : (rand.NextDouble() * 2 - 1) * 0.8;
                corrData.Add(new ChartItem($"{vars[i]}{vars[j]}", val));
            }
        }

        // Population pyramid
        var pyramidData = new[]
        {
            new ChartItem("0-4", 25) { Brush = TryFindResource("AccentBrush") as Brush },
            new ChartItem("5-9", 45) { Brush = TryFindResource("AccentBrush") as Brush },
            new ChartItem("10-14", 70) { Brush = TryFindResource("AccentBrush") as Brush },
            new ChartItem("15-19", 90) { Brush = TryFindResource("AccentBrush") as Brush },
            new ChartItem("20-24", 75) { Brush = TryFindResource("AccentBrush") as Brush },
            new ChartItem("25-29", 60) { Brush = TryFindResource("AccentBrush") as Brush },
            new ChartItem("30-34", 40) { Brush = TryFindResource("AccentBrush") as Brush }
        };

        // Network/Tree hierarchical data
        var treeData = new List<ChartItem>
        {
            new ChartItem("Root", 100),
            new ChartItem("Child 1", 60),
            new ChartItem("Child 2", 40),
            new ChartItem("Grandchild 1", 30),
            new ChartItem("Grandchild 2", 30),
            new ChartItem("Grandchild 3", 25),
            new ChartItem("Grandchild 4", 15)
        };

        // Gauge/KPI single value
        var gaugeData = new[] { new ChartItem("CPU", 68) };
        var statCardData = new[] { new ChartItem("Downloads", 12480) };

        // Word cloud data
        var wordCloudData = new[]
        {
            new ChartItem("WPF", 115),
            new ChartItem("C#", 60),
            new ChartItem("XAML", 55),
            new ChartItem("Chart", 50),
            new ChartItem("Binding", 45),
            new ChartItem("Render", 40),
            new ChartItem("Brush", 35),
            new ChartItem("MVVM", 30),
            new ChartItem("Pen", 25),
            new ChartItem("Path", 20)
        };

        // Spiral data
        var spiralData = new List<ChartItem>();
        for (int i = 0; i < 90; i++)
        {
            spiralData.Add(new ChartItem($"Point {i}", rand.NextDouble() * 100));
        }

        // Assign to all charts
        // Group 1: Comparison
        ChartColumn.ItemsSource = basicData;
        ChartBar.ItemsSource = basicData;
        ChartGroupedColumn.Series = seriesData;
        ChartStackedColumn.Series = seriesData;
        ChartStackedColumn100.Series = seriesData;
        ChartStackedBar.Series = seriesData;
        ChartLollipop.ItemsSource = basicData;
        ChartDotPlot.ItemsSource = basicData;
        ChartDumbbell.ItemsSource = divergingData;
        ChartBullet.ItemsSource = basicData;
        ChartDivergingBar.ItemsSource = divergingData;
        ChartWaterfall.ItemsSource = waterfallData;
        ChartPareto.ItemsSource = paretoData;
        ChartRadialBar.ItemsSource = basicData;
        ChartPolarArea.ItemsSource = basicData;
        ChartRadar.Series = radarSeries;
        ChartParallelCoordinates.Series = radarSeries;
        ChartPictogram.ItemsSource = basicData;
        ChartSlope.ItemsSource = basicData;

        // Group 2: Trends & Time
        ChartLine.ItemsSource = basicData;
        ChartSpline.ItemsSource = basicData;
        ChartStepLine.ItemsSource = basicData;
        ChartMultiLine.Series = seriesData;
        ChartArea.ItemsSource = basicData;
        ChartStackedArea.Series = seriesData;
        ChartArea100.Series = seriesData;
        ChartStreamgraph.Series = seriesData;
        ChartRangeArea.ItemsSource = basicData;
        ChartSparkline.ItemsSource = basicData;
        ChartBump.Series = seriesData;
        ChartHorizon.Series = seriesData;
        ChartCandlestick.ItemsSource = candleData;
        ChartOHLC.ItemsSource = candleData;
        ChartRenko.ItemsSource = basicData;
        ChartGantt.ItemsSource = basicData;
        ChartTimeline.ItemsSource = basicData;

        // Group 3: Proportion & Hierarchy
        ChartPie.ItemsSource = basicData;
        ChartExplodedPie.ItemsSource = basicData;
        ChartDonut.ItemsSource = basicData;
        ChartSemiDonut.ItemsSource = basicData;
        ChartRoundedDonut.ItemsSource = basicData;
        ChartSunburst.ItemsSource = treeData;
        ChartTreemap.ItemsSource = treeData;
        ChartWaffle.ItemsSource = basicData;
        ChartMarimekko.Series = seriesData;
        ChartFunnel.ItemsSource = funnelData;
        ChartPyramid.ItemsSource = basicData;
        ChartIcicle.ItemsSource = treeData;
        ChartCirclePacking.ItemsSource = treeData;
        ChartVenn.ItemsSource = basicData;

        // Group 4: Distribution
        ChartHistogram.ItemsSource = distributionData;
        ChartDensity.ItemsSource = distributionData;
        ChartRidgeline.Series = boxPlotSeries;
        ChartBoxPlot.ItemsSource = boxPlotValues;
        ChartViolin.ItemsSource = boxPlotValues;
        ChartStripPlot.ItemsSource = distributionData;
        ChartBeeswarm.ItemsSource = distributionData;
        ChartPopulationPyramid.ItemsSource = pyramidData;
        ChartHexbin.ItemsSource = distributionData;
        ChartContour.ItemsSource = distributionData;

        // Group 5: Correlation & Matrix
        ChartScatter.ItemsSource = scatterData;
        ChartScatterTrendline.ItemsSource = scatterData;
        ChartBubble.ItemsSource = scatterData;
        ChartConnectedScatter.ItemsSource = scatterData;
        ChartQuadrant.ItemsSource = scatterData;
        ChartHeatmap.ItemsSource = heatmapData;
        ChartCalendarHeatmap.ItemsSource = calendarData;
        ChartCorrelationMatrix.ItemsSource = corrData;
        ChartRadialHeatmap.ItemsSource = heatmapData;
        ChartErrorBars.ItemsSource = basicData;
        ChartControlChart.ItemsSource = basicData;

        // Group 6: Flow & Relationships
        ChartSankey.ItemsSource = basicData;
        ChartAlluvial.ItemsSource = basicData;
        ChartChord.ItemsSource = basicData;
        ChartNetworkGraph.ItemsSource = basicData;
        ChartArcDiagram.ItemsSource = basicData;
        ChartTree.ItemsSource = treeData;
        ChartDendrogram.ItemsSource = basicData;

        // Group 7: KPI, Gauges & Widgets
        ChartGauge.ItemsSource = gaugeData;
        ChartSpeedometer.ItemsSource = gaugeData;
        ChartRingProgress.ItemsSource = gaugeData;
        ChartActivityRings.ItemsSource = new[]
        {
            new ChartItem("Move", 80),
            new ChartItem("Exercise", 65),
            new ChartItem("Stand", 90)
        };
        ChartProgressBars.ItemsSource = basicData;
        ChartSegmentedProgress.ItemsSource = basicData;
        ChartLiquidFill.ItemsSource = gaugeData;
        ChartThermometer.ItemsSource = new[] { new ChartItem("Temp", 64) };
        ChartBattery.ItemsSource = gaugeData;
        ChartStatCard.ItemsSource = statCardData;
        ChartEqualizerVU.ItemsSource = basicData;
        ChartLiveMonitor.ItemsSource = basicData;
        ChartTileMap.ItemsSource = basicData;
        ChartWordCloud.ItemsSource = wordCloudData;
        ChartSpiral.ItemsSource = spiralData;
    }
}

// Extension for Gaussian random
internal static class RandomExtensions
{
    public static double NextGaussian(this Random rand, double mean = 0, double stdDev = 1)
    {
        double u1 = 1.0 - rand.NextDouble();
        double u2 = 1.0 - rand.NextDouble();
        double randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
        return mean + stdDev * randStdNormal;
    }
}