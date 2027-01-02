using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Chart;

/// <summary>
/// Funnel chart: centered tapered stages, each labeled with its value and share of the first stage.
/// </summary>
[ToolboxBitmap(typeof(ProgressBar))]
public class ZFunnelChart : ZChartBase
{
    /// <summary>Gets the funnel stages from top to bottom.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ChartItem> Items { get; } = new();

    /// <summary>Gets or sets whether stage percentages are drawn.</summary>
    [Category("Appearance"), DefaultValue(true)]
    public bool ShowPercentages { get; set; } = true;

    /// <summary>
    /// Adds a stage to the funnel.
    /// </summary>
    public void AddItem(string label, double value, Color? color = null)
    {
        Items.Add(new ChartItem(label, value, color));
        Invalidate();
    }

    /// <summary>
    /// Clears all stages.
    /// </summary>
    public void ClearItems()
    {
        Items.Clear();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;

        float top = DrawTitle(g) ? 28f : 8f;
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

        float areaHeight = Math.Max(10f, Height - top - 8f);
        float gap = 4f;
        float stageHeight = (areaHeight - gap * (Items.Count - 1)) / Items.Count;
        float centerX = Width / 2f;
        float maxWidth = Width - 24f;
        float minWidth = maxWidth * 0.25f;

        using var titleFont = new Font(Font.FontFamily, Math.Max(8f, Font.Size - 0.5f), FontStyle.Bold, GraphicsUnit.Point);
        using var centerFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };

        float previousHalf = 0f;
        for (int i = 0; i < Items.Count; i++)
        {
            ChartItem item = Items[i];
            double value = Math.Max(0, item.Value);
            float ratio = (float)(value / maxValue);
            float half = Math.Max(minWidth, maxWidth * ratio) / 2f;
            float nextRatio = i + 1 < Items.Count ? (float)(Math.Max(0, Items[i + 1].Value) / maxValue) : ratio * 0.8f;
            float nextHalf = Math.Max(minWidth, maxWidth * nextRatio) / 2f;

            if (i == 0) previousHalf = half;
            float topHalf = i == 0 ? half : Math.Min(previousHalf, half);
            float y = top + i * (stageHeight + gap);
            float bottomHalf = Math.Max(minWidth / 2f, nextHalf);

            var points = new[]
            {
                new PointF(centerX - topHalf, y),
                new PointF(centerX + topHalf, y),
                new PointF(centerX + bottomHalf, y + stageHeight),
                new PointF(centerX - bottomHalf, y + stageHeight)
            };

            Color color = item.Color ?? PaletteColor(i);
            using (var fill = new SolidBrush(color))
            {
                g.FillPolygon(fill, points);
            }

            string text = item.Label;
            if (ShowPercentages)
            {
                double percentage = item.Value / maxValue * 100.0;
                string percentText = percentage.ToString("0", CultureInfo.CurrentCulture) + "%";
                text = string.IsNullOrEmpty(text) ? percentText : text + "  " + percentText;
            }

            using var textBrush = new SolidBrush(ColorHelper.GetContrastColor(color));
            g.DrawString(text, titleFont, textBrush, new RectangleF(centerX - maxWidth / 2f, y, maxWidth, stageHeight), centerFormat);

            previousHalf = half;
        }
    }
}
