using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Zidimi.UI.Wpf.Controls.Chart;

namespace Zidimi.UI.Wpf.Tests;

/// <summary>
/// Smoke test vẽ mọi ChartType và kiểm tra hình học: không phần tử nào
/// được đặt tràn ra ngoài biên canvas (nguyên nhân gây "khuyết" nội dung
/// khi ClipToBounds = True). Chạy hoàn toàn bằng code, không cần màn hình.
/// </summary>
public sealed class ChartBoundsSmokeTests
{
    private const double CanvasW = 480;
    private const double CanvasH = 240;
    private const double Tolerance = 1.5;

    [Fact]
    public async Task EveryChartType_RendersInsideCanvasBounds()
    {
        var problems = new List<string>();

        await StaTestHost.RunAsync(() =>
        {
            foreach (ChartType type in Enum.GetValues<ChartType>())
            {
                try
                {
                    VerifyType(type, problems);
                }
                catch (Exception ex)
                {
                    problems.Add($"{type}: EXCEPTION {ex.Message}");
                }
            }
        });

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems.Take(40)));
    }

    private static void VerifyType(ChartType type, List<string> problems)
    {
        var chart = new ZidimiChart
        {
            Type = type,
            Width = CanvasW,
            Height = CanvasH,
            AnimationDuration = 0
        };
        chart.ItemsSource = BuildItems();
        chart.Series = BuildSeries();

        var root = new Canvas { Width = CanvasW + 40, Height = CanvasH + 40 };
        root.Children.Add(chart);
        root.Measure(new Size(CanvasW + 40, CanvasH + 40));
        root.Arrange(new Rect(0, 0, CanvasW + 40, CanvasH + 40));
        root.UpdateLayout();

        var canvas = FindByName(chart, "PART_Canvas") as Canvas;
        Assert.NotNull(canvas);
        Assert.NotEmpty(canvas!.Children);

        foreach (var child in canvas.Children.OfType<UIElement>())
        {
            double left = Canvas.GetLeft(child);
            double top = Canvas.GetTop(child);
            if (double.IsNaN(left)) left = 0;
            if (double.IsNaN(top)) top = 0;

            var (w, h) = ChildSize(child);
            if (double.IsNaN(w) || double.IsNaN(h))
            {
                problems.Add($"{type}: NaN geometry on {Describe(child)}");
                continue;
            }
            if (left < -Tolerance || top < -Tolerance || left + w > CanvasW + Tolerance || top + h > CanvasH + Tolerance)
            {
                problems.Add($"{type}: {Describe(child)} out of bounds L={left:0.#} T={top:0.#} R={left + w:0.#} B={top + h:0.#}");
            }
        }
    }

    private static DependencyObject? FindByName(DependencyObject root, string name)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement fe && fe.Name == name) return child;
            var found = FindByName(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private static (double W, double H) ChildSize(UIElement ui)
    {
        switch (ui)
        {
            case TextBlock tb:
                tb.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                return (tb.DesiredSize.Width, tb.DesiredSize.Height);
            case FrameworkElement fe when fe.ActualWidth > 0 || fe.ActualHeight > 0:
                return (fe.ActualWidth, fe.ActualHeight);
            case Line line:
                return (Math.Abs(line.X2 - line.X1), Math.Abs(line.Y2 - line.Y1));
            case Path path when path.Data is PathGeometry geo:
                var bounds = geo.Bounds;
                return bounds.IsEmpty || double.IsInfinity(bounds.Width) ? (0, 0) : (bounds.Width, bounds.Height);
            case FrameworkElement fixedSize:
                return (fixedSize.Width, fixedSize.Height);
            default:
                return (0, 0);
        }
    }

    private static string Describe(UIElement ui) => ui switch
    {
        TextBlock tb => $"Text \"{tb.Text}\"",
        Rectangle => "Rectangle",
        Ellipse => "Ellipse",
        Line => "Line",
        Path => "Path",
        _ => ui.GetType().Name
    };

    private static List<ChartItem> BuildItems() => new()
    {
        new("Jan", 45), new("Feb", 62), new("Mar", 84), new("Apr", 78),
        new("May", 95), new("Jun", 110), new("Q4", -20), new("Q5", -45)
    };

    private static ChartSeriesCollection BuildSeries() => new()
    {
        new("Product A", new[] { 45.0, 62.0, 84.0, 78.0, 95.0, 110.0 }, null, new[] { "T1", "T2", "T3", "T4", "T5", "T6" }),
        new("Product B", new[] { 38.0, 55.0, 70.0, 65.0, 82.0, 98.0 }),
        new("Product C", new[] { 52.0, 48.0, 78.0, 85.0, 90.0, 105.0 })
    };
}