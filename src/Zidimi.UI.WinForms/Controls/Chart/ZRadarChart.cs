using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Chart;

/// <summary>
/// Radar (spider) chart: polygon grid with one axis per category and one outline per series.
/// </summary>
[ToolboxBitmap(typeof(ProgressBar))]
public class ZRadarChart : ZChartBase
{
    /// <summary>Gets the axis labels.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<string> Categories { get; } = new();

    /// <summary>Gets the data series.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ChartSeries> Series { get; } = new();

    /// <summary>Gets or sets whether the fill under each series polygon is drawn.</summary>
    [Category("Appearance"), DefaultValue(true)]
    public bool ShowFill { get; set; } = true;

    /// <summary>
    /// Adds an axis label.
    /// </summary>
    public void AddCategory(string label)
    {
        Categories.Add(label ?? "");
        Invalidate();
    }

    /// <summary>
    /// Adds a series to the chart.
    /// </summary>
    public void AddSeries(ChartSeries series)
    {
        if (series == null) throw new ArgumentNullException(nameof(series));
        Series.Add(series);
        Invalidate();
    }

    /// <summary>
    /// Clears all categories and series.
    /// </summary>
    public void Clear()
    {
        Categories.Clear();
        Series.Clear();
        Invalidate();
    }

    private Color SeriesColor(int index)
    {
        Color color = Series[index].Color;
        return color.IsEmpty ? PaletteColor(index) : color;
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;

        float top = DrawTitle(g) ? 28f : 6f;

        var legendEntries = new List<KeyValuePair<string, Color>>();
        for (int i = 0; i < Series.Count; i++)
        {
            legendEntries.Add(new KeyValuePair<string, Color>(
                string.IsNullOrEmpty(Series[i].Name) ? "Series " + (i + 1) : Series[i].Name,
                SeriesColor(i)));
        }

        float legendHeight = MeasureLegendHeight(g, legendEntries);
        DrawLegend(g, legendEntries, new RectangleF(4, top, Width - 8, legendHeight));
        top += legendHeight;

        int axisCount = Categories.Count;
        foreach (ChartSeries s in Series)
        {
            if (s.Values.Count > axisCount) axisCount = s.Values.Count;
        }

        if (axisCount < 3 || Series.Count == 0)
        {
            DrawEmptyState(g);
            return;
        }

        double maxValue = MaxOfSeries(Series);
        if (maxValue <= 0) maxValue = 1;

        float size = Math.Min(Width - 90f, Height - top - 30f);
        if (size < 40f) return;

        float cx = Width / 2f;
        float cy = top + (Height - top) / 2f;
        float radius = size / 2f;

        using var gridPen = new Pen(ZidimiStyle.Divider, 1f);
        using var gridBrush = new SolidBrush(Color.FromArgb(18, ZidimiStyle.Primary));
        using var axisPen = new Pen(ZidimiStyle.Divider, 1f);
        using var labelFont = new Font(Font.FontFamily, Math.Max(7f, Font.Size - 1f), FontStyle.Regular, GraphicsUnit.Point);
        using var labelBrush = new SolidBrush(ZidimiStyle.TextSecondary);

        PointF AxisPoint(int axis, float scale)
        {
            double angle = -Math.PI / 2.0 + axis * 2.0 * Math.PI / axisCount;
            return new PointF(cx + (float)Math.Cos(angle) * radius * scale, cy + (float)Math.Sin(angle) * radius * scale);
        }

        // Grid rings
        for (int ring = 1; ring <= 4; ring++)
        {
            float scale = ring / 4f;
            var points = new PointF[axisCount];
            for (int a = 0; a < axisCount; a++) points[a] = AxisPoint(a, scale);
            using var path = new GraphicsPath();
            path.AddPolygon(points);
            if (ring == 4)
            {
                using var fill = new SolidBrush(Color.FromArgb(12, ZidimiStyle.TextPrimary));
                g.FillPath(fill, path);
            }
            g.DrawPath(gridPen, path);
        }

        // Axes and labels
        for (int a = 0; a < axisCount; a++)
        {
            PointF end = AxisPoint(a, 1f);
            g.DrawLine(axisPen, cx, cy, end.X, end.Y);

            string label = a < Categories.Count ? Categories[a] : (a + 1).ToString(CultureInfo.CurrentCulture);
            if (string.IsNullOrEmpty(label)) continue;
            PointF labelPos = AxisPoint(a, 1.16f);
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(label, labelFont, labelBrush, labelPos, format);
        }

        // Series polygons
        for (int s = 0; s < Series.Count; s++)
        {
            ChartSeries series = Series[s];
            Color color = SeriesColor(s);
            var points = new PointF[axisCount];
            for (int a = 0; a < axisCount; a++)
            {
                double value = a < series.Values.Count ? Math.Max(0, series.Values[a]) : 0;
                points[a] = AxisPoint(a, (float)(value / maxValue));
            }

            using var path = new GraphicsPath();
            path.AddPolygon(points);
            if (ShowFill)
            {
                using var fill = new SolidBrush(Color.FromArgb(55, color));
                g.FillPath(fill, path);
            }

            using var pen = new Pen(color, 2f) { LineJoin = LineJoin.Round };
            g.DrawPath(pen, path);

            using var pointBrush = new SolidBrush(color);
            foreach (PointF p in points)
            {
                g.FillEllipse(pointBrush, p.X - 3f, p.Y - 3f, 6f, 6f);
            }
        }
    }
}
