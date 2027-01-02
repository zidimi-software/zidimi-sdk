using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using Zidimi.UI.Wpf.Helpers;

namespace Zidimi.UI.Wpf.Controls.Chart;

/// <summary>
/// Các phương thức vẽ lại dùng chung cho biểu đồ trên Canvas.
/// </summary>
internal static class ChartGeometry
{
    public static Line DrawLine(double x1, double y1, double x2, double y2, Brush stroke, double thickness = 1,
        DoubleCollection? dashArray = null, bool isHitTestVisible = false)
    {
        var line = new Line
        {
            X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
            Stroke = stroke,
            StrokeThickness = thickness,
            StrokeDashArray = dashArray,
            IsHitTestVisible = isHitTestVisible,
            SnapsToDevicePixels = true
        };
        return line;
    }

    public static Rectangle DrawRect(double x, double y, double width, double height, Brush fill,
        CornerRadius? cornerRadius = null, Brush? stroke = null, double strokeThickness = 0,
        bool isHitTestVisible = false)
    {
        var rect = new Rectangle
        {
            Width = Math.Max(0, width),
            Height = Math.Max(0, height),
            Fill = fill,
            RadiusX = cornerRadius?.TopLeft ?? 0,
            RadiusY = cornerRadius?.TopLeft ?? 0,
            Stroke = stroke,
            StrokeThickness = strokeThickness,
            IsHitTestVisible = isHitTestVisible,
            SnapsToDevicePixels = true
        };
        Canvas.SetLeft(rect, x);
        Canvas.SetTop(rect, y);
        return rect;
    }

    public static Path DrawArc(Point center, double radius, double startAngleDeg, double sweepAngleDeg,
        Brush stroke, double thickness, bool isHitTestVisible = false)
    {
        double start = startAngleDeg * Math.PI / 180.0;
        double end = (startAngleDeg + sweepAngleDeg) * Math.PI / 180.0;
        bool large = Math.Abs(sweepAngleDeg) > 180.0;

        Point pStart = new(center.X + radius * Math.Cos(start), center.Y + radius * Math.Sin(start));
        Point pEnd = new(center.X + radius * Math.Cos(end), center.Y + radius * Math.Sin(end));

        var figure = new PathFigure { StartPoint = pStart, IsClosed = false, IsFilled = false };
        figure.Segments.Add(new ArcSegment(pEnd, new Size(radius, radius), 0, large, SweepDirection.Clockwise, true));

        var geom = new PathGeometry();
        geom.Figures.Add(figure);

        return new Path
        {
            Data = geom,
            Stroke = stroke,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            IsHitTestVisible = isHitTestVisible,
            SnapsToDevicePixels = true
        };
    }

    /// <summary>Tính danh sách tọa độ điểm trên trục X đều đặn.</summary>
    public static List<Point> EvenlySpacedPoints(int count, double width, double leftPadding = 0, double rightPadding = 0)
    {
        var points = new List<Point>(count);
        double usable = width - leftPadding - rightPadding;
        if (count <= 1)
        {
            points.Add(new Point(leftPadding + usable / 2.0, 0));
            return points;
        }
        double step = usable / (count - 1);
        for (int i = 0; i < count; i++)
            points.Add(new Point(leftPadding + i * step, 0));
        return points;
    }
}
