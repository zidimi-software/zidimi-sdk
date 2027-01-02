using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Chart;

/// <summary>
/// Vertical bar chart with value labels, grid lines and optional item colors.
/// </summary>
[ToolboxBitmap(typeof(ProgressBar))]
public class ZBarChart : ZChartBase
{
    private float _barSpacing = 0.35f;

    /// <summary>Gets the chart items.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ChartItem> Items { get; } = new();

    /// <summary>Gets or sets whether the value is drawn above each bar.</summary>
    [Category("Appearance"), DefaultValue(true)]
    public bool ShowValues { get; set; } = true;

    /// <summary>Gets or sets whether horizontal grid lines and value labels are shown.</summary>
    [Category("Appearance"), DefaultValue(true)]
    public bool ShowGrid { get; set; } = true;

    /// <summary>Gets or sets the gap between bars as a fraction of the slot width (0 to 0.8).</summary>
    [Category("Appearance"), DefaultValue(0.35f)]
    public float BarSpacing
    {
        get => _barSpacing;
        set { _barSpacing = Net48PolyfillsClamp(value, 0f, 0.8f); Invalidate(); }
    }

    /// <summary>
    /// Adds a bar item to the chart.
    /// </summary>
    public void AddItem(string label, double value, Color? color = null)
    {
        Items.Add(new ChartItem(label, value, color));
        Invalidate();
    }

    /// <summary>
    /// Clears all chart items.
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

        double maxValue = 0;
        foreach (ChartItem item in Items)
        {
            if (item.Value > maxValue) maxValue = item.Value;
        }
        if (maxValue <= 0) maxValue = 1;

        using var labelFont = new Font(Font.FontFamily, Math.Max(7f, Font.Size - 1f), FontStyle.Regular, GraphicsUnit.Point);
        float left = ShowGrid ? 40f : 10f;
        float right = Width - 10f;
        float bottom = Height - 24f;
        var plot = new RectangleF(left, top + 10f, Math.Max(10f, right - left), Math.Max(10f, bottom - top - 10f));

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
                double value = maxValue * i / gridLines;
                string label = value.ToString("0.#", CultureInfo.CurrentCulture);
                g.DrawString(label, labelFont, axisBrush, new RectangleF(0, y - 8, left - 6, 16), axisFormat);
            }
        }

        float slot = plot.Width / Items.Count;
        float barWidth = Math.Max(2f, slot * (1f - _barSpacing));

        using var valueFont = new Font(Font.FontFamily, Math.Max(7f, Font.Size - 1.5f), FontStyle.Regular, GraphicsUnit.Point);
        using var valueBrush = new SolidBrush(ZidimiStyle.TextSecondary);
        using var labelBrush = new SolidBrush(ZidimiStyle.TextSecondary);
        using var centerFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };

        for (int i = 0; i < Items.Count; i++)
        {
            ChartItem item = Items[i];
            float ratio = (float)(Math.Max(0, item.Value) / maxValue);
            float barHeight = plot.Height * ratio;
            float x = plot.Left + slot * i + (slot - barWidth) / 2f;
            var barRect = new RectangleF(x, plot.Bottom - barHeight, barWidth, barHeight);
            if (barRect.Height < 1f) barRect.Height = 1f;

            Color color = item.Color ?? PaletteColor(i);
            using GraphicsPath barPath = DrawHelper.CreateRoundedPath(barRect, new CornerRadius((int)Math.Min(4f, barWidth / 3f)));
            using (var fill = new LinearGradientBrush(new RectangleF(barRect.X, barRect.Y - 1, barRect.Width, Math.Max(2f, barRect.Height + 2)),
                ColorHelper.Lighten(color, 0.15f), color, LinearGradientMode.Vertical))
            {
                g.FillPath(fill, barPath);
            }

            if (ShowValues)
            {
                string text = item.Value.ToString("0.##", CultureInfo.CurrentCulture);
                g.DrawString(text, valueFont, valueBrush, new RectangleF(plot.Left + slot * i, barRect.Y - 16, slot, 14), centerFormat);
            }

            if (!string.IsNullOrEmpty(item.Label))
            {
                g.DrawString(item.Label, labelFont, labelBrush, new RectangleF(plot.Left + slot * i, plot.Bottom + 3, slot, 18), centerFormat);
            }
        }
    }
}
