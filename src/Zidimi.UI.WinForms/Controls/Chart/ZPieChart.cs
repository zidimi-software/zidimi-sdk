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
/// Pie chart with optional donut hole, percentages and legend. Set <see cref="DonutRatio"/> to add a hole.
/// </summary>
[ToolboxBitmap(typeof(ProgressBar))]
public class ZPieChart : ZChartBase
{
    private float _donutRatio;

    /// <summary>Gets the chart items.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ChartItem> Items { get; } = new();

    /// <summary>Gets or sets the hole radius as a fraction of the outer radius (0 = pie, 0.6 = donut).</summary>
    [Category("Appearance"), DefaultValue(0f)]
    public float DonutRatio
    {
        get => _donutRatio;
        set { _donutRatio = Net48PolyfillsClamp(value, 0f, 0.9f); Invalidate(); }
    }

    /// <summary>Gets or sets whether percentage labels are drawn on slices.</summary>
    [Category("Appearance"), DefaultValue(true)]
    public bool ShowPercentages { get; set; } = true;

    /// <summary>
    /// Adds a slice to the chart.
    /// </summary>
    public void AddItem(string label, double value, Color? color = null)
    {
        Items.Add(new ChartItem(label, value, color));
        Invalidate();
    }

    /// <summary>
    /// Clears all slices.
    /// </summary>
    public void ClearItems()
    {
        Items.Clear();
        Invalidate();
    }

    private static float Net48PolyfillsClamp(float value, float min, float max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;

        float top = DrawTitle(g) ? 28f : 6f;
        if (Items.Count == 0)
        {
            DrawEmptyState(g);
            return;
        }

        double total = 0;
        foreach (ChartItem item in Items) total += Math.Max(0, item.Value);
        if (total <= 0)
        {
            DrawEmptyState(g);
            return;
        }

        var legendEntries = new List<KeyValuePair<string, Color>>();
        for (int i = 0; i < Items.Count; i++)
        {
            ChartItem item = Items[i];
            legendEntries.Add(new KeyValuePair<string, Color>(
                string.IsNullOrEmpty(item.Label) ? "Item " + (i + 1) : item.Label,
                item.Color ?? PaletteColor(i)));
        }

        bool legendOnSide = ShowLegend && Width >= Height + 120;
        RectangleF legendArea = legendOnSide
            ? new RectangleF(Width * 0.66f, top + 8, Width * 0.33f, Height - top - 8)
            : new RectangleF(4, top, Width - 8, 22);

        float legendHeight = legendOnSide ? 0f : MeasureLegendHeight(g, legendEntries);
        if (!legendOnSide) DrawLegend(g, legendEntries, legendArea);

        float availableWidth = legendOnSide ? Width * 0.64f : Width;
        float topOffset = top + (legendOnSide ? 0f : legendHeight);
        float size = Math.Min(availableWidth - 16f, Height - topOffset - 12f);
        if (size < 20f) return;

        float cx = 8f + availableWidth / 2f;
        float cy = topOffset + (Height - topOffset) / 2f;
        float outer = size / 2f;
        float inner = outer * _donutRatio;

        float startAngle = -90f;
        using var sliceFont = new Font(Font.FontFamily, Math.Max(7.5f, Font.Size - 0.5f), FontStyle.Bold, GraphicsUnit.Point);
        using var sliceFormat = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        for (int i = 0; i < Items.Count; i++)
        {
            ChartItem item = Items[i];
            double value = Math.Max(0, item.Value);
            if (value <= 0) continue;

            float sweep = (float)(value / total * 360.0);
            Color color = item.Color ?? PaletteColor(i);
            var outerRect = new RectangleF(cx - outer, cy - outer, outer * 2f, outer * 2f);

            using (var path = new GraphicsPath())
            {
                if (inner <= 0.5f)
                {
                    path.AddPie(outerRect.X, outerRect.Y, outerRect.Width, outerRect.Height, startAngle, sweep);
                }
                else
                {
                    path.AddArc(outerRect, startAngle, sweep);
                    var innerRect = new RectangleF(cx - inner, cy - inner, inner * 2f, inner * 2f);
                    path.AddArc(innerRect, startAngle + sweep, -sweep);
                    path.CloseFigure();
                }

                using var fill = new SolidBrush(color);
                g.FillPath(fill, path);
                using var outline = new Pen(ZidimiStyle.CardBackground, 1.5f);
                g.DrawPath(outline, path);
            }

            if (ShowPercentages && sweep >= 22f)
            {
                double midAngle = (startAngle + sweep / 2f) * Math.PI / 180.0;
                float labelRadius = inner > 0.5f ? (outer + inner) / 2f : outer * 0.62f;
                float lx = cx + (float)Math.Cos(midAngle) * labelRadius;
                float ly = cy + (float)Math.Sin(midAngle) * labelRadius;
                string text = (value / total * 100.0).ToString("0", CultureInfo.CurrentCulture) + "%";
                using var textBrush = new SolidBrush(ColorHelper.GetContrastColor(color));
                g.DrawString(text, sliceFont, textBrush, new PointF(lx, ly), sliceFormat);
            }

            startAngle += sweep;
        }

        if (legendOnSide && ShowLegend)
        {
            float y = legendArea.Top;
            using var legendFont = new Font(Font.FontFamily, Math.Max(7.5f, Font.Size - 1f), FontStyle.Regular, GraphicsUnit.Point);
            float rowHeight = legendFont.GetHeight(g) + 6f;
            using var format = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
            for (int i = 0; i < legendEntries.Count && y + rowHeight <= legendArea.Bottom + 1f; i++)
            {
                KeyValuePair<string, Color> entry = legendEntries[i];
                using (var dot = new SolidBrush(entry.Value))
                {
                    g.FillEllipse(dot, legendArea.Left, y + (rowHeight - 9) / 2f, 9, 9);
                }
                using var textBrush = new SolidBrush(ZidimiStyle.TextSecondary);
                g.DrawString(entry.Key, legendFont, textBrush, new RectangleF(legendArea.Left + 14, y, legendArea.Width - 14, rowHeight), format);
                y += rowHeight;
            }
        }
    }
}

/// <summary>
/// Pie chart with a hole in the center. Same API as <see cref="ZPieChart"/>.
/// </summary>
[ToolboxBitmap(typeof(ProgressBar))]
public class ZDonutChart : ZPieChart
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ZDonutChart"/> class.
    /// </summary>
    public ZDonutChart()
    {
        DonutRatio = 0.62f;
    }
}
