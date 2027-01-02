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
/// Multi-series line chart with optional area fill and point markers.
/// </summary>
[ToolboxBitmap(typeof(ProgressBar))]
public class ZLineChart : ZChartBase
{
    /// <summary>Gets the data series.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ChartSeries> Series { get; } = new();

    /// <summary>Gets or sets the optional category labels shown on the horizontal axis.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<string> Categories { get; } = new();

    /// <summary>Gets or sets whether point markers are drawn.</summary>
    [Category("Appearance"), DefaultValue(true)]
    public bool ShowPoints { get; set; } = true;

    /// <summary>Gets or sets whether the area under the lines is filled.</summary>
    [Category("Appearance"), DefaultValue(false)]
    public bool ShowArea { get; set; }

    /// <summary>Gets or sets whether grid lines are drawn.</summary>
    [Category("Appearance"), DefaultValue(true)]
    public bool ShowGrid { get; set; } = true;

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
    /// Clears all series and categories.
    /// </summary>
    public void ClearSeries()
    {
        Series.Clear();
        Categories.Clear();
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

        if (Series.Count == 0)
        {
            DrawEmptyState(g);
            return;
        }

        int pointCount = 0;
        foreach (ChartSeries s in Series)
        {
            if (s.Values.Count > pointCount) pointCount = s.Values.Count;
        }
        if (pointCount == 0)
        {
            DrawEmptyState(g);
            return;
        }

        double maxValue = MaxOfSeries(Series);
        if (maxValue <= 0) maxValue = 1;

        using var labelFont = new Font(Font.FontFamily, Math.Max(7f, Font.Size - 1f), FontStyle.Regular, GraphicsUnit.Point);
        float left = ShowGrid ? 40f : 10f;
        float right = Width - 12f;
        float bottom = Height - 22f;
        var plot = new RectangleF(left, top + 8f, Math.Max(10f, right - left), Math.Max(10f, bottom - top - 8f));

        if (ShowGrid)
        {
            const int gridLines = 4;
            using var gridPen = new Pen(ZidimiStyle.Divider, 1f) { DashStyle = DashStyle.Dash };
            using var axisBrush = new SolidBrush(ZidimiStyle.TextSecondary);
            using var axisFormat = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

            for (int i = 0; i <= gridLines; i++)
            {
                float y = plot.Bottom - plot.Height * i / gridLines;
                g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                string label = (maxValue * i / gridLines).ToString("0.#", CultureInfo.CurrentCulture);
                g.DrawString(label, labelFont, axisBrush, new RectangleF(0, y - 8, left - 6, 16), axisFormat);
            }
        }

        using var centerFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Near,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        using var categoryBrush = new SolidBrush(ZidimiStyle.TextSecondary);

        for (int i = 0; i < pointCount; i++)
        {
            float x = pointCount == 1 ? plot.Left + plot.Width / 2f : plot.Left + plot.Width * i / (pointCount - 1);
            string label = i < Categories.Count ? Categories[i] : (i + 1).ToString(CultureInfo.CurrentCulture);
            float slot = pointCount == 1 ? plot.Width : plot.Width / (pointCount - 1);
            g.DrawString(label, labelFont, categoryBrush, new RectangleF(x - slot / 2f, plot.Bottom + 3, slot, 18), centerFormat);
        }

        for (int s = 0; s < Series.Count; s++)
        {
            ChartSeries series = Series[s];
            if (series.Values.Count == 0) continue;

            Color color = SeriesColor(s);
            var points = new PointF[series.Values.Count];
            for (int i = 0; i < series.Values.Count; i++)
            {
                float x = series.Values.Count == 1
                    ? plot.Left + plot.Width / 2f
                    : plot.Left + plot.Width * i / (series.Values.Count - 1);
                float ratio = (float)(Math.Max(0, series.Values[i]) / maxValue);
                float y = plot.Bottom - plot.Height * ratio;
                points[i] = new PointF(x, y);
            }

            if (ShowArea && points.Length > 1)
            {
                using var areaPath = new GraphicsPath();
                areaPath.AddPolygon(BuildAreaPolygon(points, plot.Bottom));
                using var areaBrush = CreateAreaGradient(plot, color);
                g.FillPath(areaBrush, areaPath);
            }

            if (points.Length > 1)
            {
                using var pen = new Pen(color, 2.2f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLines(pen, points);
            }

            if (ShowPoints)
            {
                using var fill = new SolidBrush(ZidimiStyle.CardBackground);
                using var pen = new Pen(color, 2f);
                foreach (PointF p in points)
                {
                    g.FillEllipse(fill, p.X - 3.5f, p.Y - 3.5f, 7f, 7f);
                    g.DrawEllipse(pen, p.X - 3.5f, p.Y - 3.5f, 7f, 7f);
                }
            }
        }
    }

    private static PointF[] BuildAreaPolygon(PointF[] points, float baseline)
    {
        var polygon = new PointF[points.Length + 2];
        Array.Copy(points, polygon, points.Length);
        polygon[points.Length] = new PointF(points[points.Length - 1].X, baseline);
        polygon[points.Length + 1] = new PointF(points[0].X, baseline);
        return polygon;
    }
}
