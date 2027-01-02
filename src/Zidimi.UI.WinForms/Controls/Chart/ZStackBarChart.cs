using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Chart;

/// <summary>
/// Stacked bar chart: one bar per category, each bar split into colored series segments.
/// </summary>
[ToolboxBitmap(typeof(ProgressBar))]
public class ZStackBarChart : ZChartBase
{
    /// <summary>Gets the category labels shown on the horizontal axis.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<string> Categories { get; } = new();

    /// <summary>Gets the stacked series.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ChartSeries> Series { get; } = new();

    /// <summary>Gets or sets the gap between bars as a fraction of the slot width (0 to 0.8).</summary>
    [Category("Appearance"), DefaultValue(0.35f)]
    public float BarSpacing { get; set; } = 0.35f;

    private Color SeriesColor(int index)
    {
        Color color = Series[index].Color;
        return color.IsEmpty ? PaletteColor(index) : color;
    }

    /// <summary>
    /// Adds a category label.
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

        int categoryCount = Categories.Count;
        foreach (ChartSeries s in Series)
        {
            if (s.Values.Count > categoryCount) categoryCount = s.Values.Count;
        }

        if (Series.Count == 0 || categoryCount == 0)
        {
            DrawEmptyState(g);
            return;
        }

        double maxStack = 0;
        for (int c = 0; c < categoryCount; c++)
        {
            double sum = 0;
            foreach (ChartSeries s in Series)
            {
                if (c < s.Values.Count) sum += Math.Max(0, s.Values[c]);
            }
            if (sum > maxStack) maxStack = sum;
        }
        if (maxStack <= 0) maxStack = 1;

        using var labelFont = new Font(Font.FontFamily, Math.Max(7f, Font.Size - 1f), FontStyle.Regular, GraphicsUnit.Point);
        float left = 40f;
        float right = Width - 10f;
        float bottom = Height - 24f;
        var plot = new RectangleF(left, top + 8f, Math.Max(10f, right - left), Math.Max(10f, bottom - top - 8f));

        using (var gridPen = new Pen(ZidimiStyle.Divider, 1f) { DashStyle = DashStyle.Dash })
        using (var axisBrush = new SolidBrush(ZidimiStyle.TextSecondary))
        using (var axisFormat = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
        {
            const int gridLines = 4;
            for (int i = 0; i <= gridLines; i++)
            {
                float y = plot.Bottom - plot.Height * i / gridLines;
                g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                string label = (maxStack * i / gridLines).ToString("0.#", CultureInfo.CurrentCulture);
                g.DrawString(label, labelFont, axisBrush, new RectangleF(0, y - 8, left - 6, 16), axisFormat);
            }
        }

        float slot = plot.Width / categoryCount;
        float barWidth = Math.Max(4f, slot * (1f - BarSpacing));
        using var centerFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        using var categoryBrush = new SolidBrush(ZidimiStyle.TextSecondary);

        for (int c = 0; c < categoryCount; c++)
        {
            float x = plot.Left + slot * c + (slot - barWidth) / 2f;
            float currentBottom = plot.Bottom;

            for (int s = 0; s < Series.Count; s++)
            {
                if (c >= Series[s].Values.Count) continue;
                double value = Math.Max(0, Series[s].Values[c]);
                if (value <= 0) continue;

                float segmentHeight = plot.Height * (float)(value / maxStack);
                var segment = new RectangleF(x, currentBottom - segmentHeight, barWidth, segmentHeight);
                using var fill = new SolidBrush(SeriesColor(s));
                g.FillRectangle(fill, segment);
                currentBottom -= segmentHeight;
            }

            string category = c < Categories.Count ? Categories[c] : (c + 1).ToString(CultureInfo.CurrentCulture);
            if (!string.IsNullOrEmpty(category))
            {
                g.DrawString(category, labelFont, categoryBrush, new RectangleF(plot.Left + slot * c, plot.Bottom + 3, slot, 18), centerFormat);
            }
        }
    }
}
