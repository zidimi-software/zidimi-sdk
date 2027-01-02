using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.Chart;

/// <summary>
/// Base class for Zidimi charts: title, legend, empty state and theme-aware palette helpers.
/// </summary>
public abstract class ZChartBase : ZControl
{
    private string _title = "";

    /// <summary>Gets or sets the chart title shown at the top left.</summary>
    [Category("Appearance"), DefaultValue("")]
    public string Title
    {
        get => _title;
        set { _title = value ?? ""; Invalidate(); }
    }

    /// <summary>Gets or sets whether the chart legend is shown.</summary>
    [Category("Appearance"), DefaultValue(true)]
    public bool ShowLegend { get; set; } = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="ZChartBase"/> class.
    /// </summary>
    protected ZChartBase()
    {
        Size = new Size(360, 240);
        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
    }

    /// <summary>
    /// Returns the theme palette color for the given series index.
    /// </summary>
    protected static Color PaletteColor(int index)
    {
        int slot = ((index % 8) + 8) % 8;
        switch (slot)
        {
            case 0: return ZidimiStyle.Primary;
            case 1: return ZidimiStyle.PrimaryAlt;
            case 2: return ZidimiStyle.Success;
            case 3: return ZidimiStyle.Warning;
            case 4: return ZidimiStyle.Error;
            case 5: return ZidimiStyle.Info;
            case 6: return ColorHelper.Lighten(ZidimiStyle.Primary, 0.35f);
            default: return ColorHelper.Darken(ZidimiStyle.PrimaryAlt, 0.2f);
        }
    }

    /// <summary>
    /// Draws the chart title when set. Returns true when a title was drawn.
    /// </summary>
    protected bool DrawTitle(Graphics g)
    {
        if (string.IsNullOrEmpty(_title)) return false;

        using var titleFont = new Font(Font.FontFamily, Font.Size + 1.5f, FontStyle.Bold, GraphicsUnit.Point);
        using var brush = new SolidBrush(ZidimiStyle.TextPrimary);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        g.DrawString(_title, titleFont, brush, new RectangleF(4, 2, Width - 8, 24), format);
        return true;
    }

    /// <summary>
    /// Draws a row of legend entries at the top right or bottom. Returns the height used.
    /// </summary>
    protected void DrawLegend(Graphics g, IList<KeyValuePair<string, Color>> entries, RectangleF area)
    {
        if (!ShowLegend || entries == null || entries.Count == 0) return;

        using var legendFont = new Font(Font.FontFamily, Math.Max(7.5f, Font.Size - 1f), FontStyle.Regular, GraphicsUnit.Point);
        float x = area.Left;
        float y = area.Top;
        float height = legendFont.GetHeight(g) + 4f;

        using var format = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };

        foreach (KeyValuePair<string, Color> entry in entries)
        {
            SizeF textSize = g.MeasureString(entry.Key ?? "", legendFont);
            float itemWidth = 14f + textSize.Width + 14f;
            if (x + itemWidth > area.Right && x > area.Left)
            {
                x = area.Left;
                y += height;
            }

            using (var dot = new SolidBrush(entry.Value))
            {
                g.FillEllipse(dot, x, y + (height - 8) / 2f, 8, 8);
            }

            using var textBrush = new SolidBrush(ZidimiStyle.TextSecondary);
            g.DrawString(entry.Key ?? "", legendFont, textBrush, new RectangleF(x + 12, y, textSize.Width + 4, height), format);
            x += itemWidth;
        }
    }

    /// <summary>
    /// Measures the height needed by the legend for the given entries.
    /// </summary>
    protected float MeasureLegendHeight(Graphics g, IList<KeyValuePair<string, Color>> entries)
    {
        if (!ShowLegend || entries == null || entries.Count == 0) return 0f;

        using var legendFont = new Font(Font.FontFamily, Math.Max(7.5f, Font.Size - 1f), FontStyle.Regular, GraphicsUnit.Point);
        float height = legendFont.GetHeight(g) + 4f;
        float x = 4f;
        float rows = 1f;
        float available = Math.Max(40f, Width - 8f);

        foreach (KeyValuePair<string, Color> entry in entries)
        {
            SizeF size = g.MeasureString(entry.Key ?? "", legendFont);
            float itemWidth = 14f + size.Width + 14f;
            if (x + itemWidth > available + 4f && x > 4f)
            {
                x = 4f;
                rows += 1f;
            }
            x += itemWidth;
        }

        return rows * height;
    }

    /// <summary>
    /// Draws a centered placeholder text when the chart has no data.
    /// </summary>
    protected void DrawEmptyState(Graphics g)
    {
        using var brush = new SolidBrush(ZidimiStyle.TextDisabled);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("No data", Font, brush, new RectangleF(0, 0, Width, Height), format);
    }

    /// <summary>
    /// Creates a vertical gradient from a color to a transparent version of the same color.
    /// </summary>
    protected static LinearGradientBrush CreateAreaGradient(RectangleF rect, Color color)
    {
        return new LinearGradientBrush(rect, Color.FromArgb(110, color), Color.FromArgb(0, color), LinearGradientMode.Vertical);
    }

    /// <summary>
    /// Finds the maximum value across a list of series. Returns 0 when all values are 0 or negative.
    /// </summary>
    protected static double MaxOfSeries(IList<ChartSeries> series)
    {
        double max = 0;
        foreach (ChartSeries s in series)
        {
            foreach (double v in s.Values)
            {
                if (v > max) max = v;
            }
        }
        return max;
    }

    /// <summary>
    /// Base paint: clears the background to transparent so the parent shows through.
    /// </summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        ApplyQualityGraphics(e.Graphics);
    }
}

/// <summary>
/// Chart data structures for series-based charts (Line, Radar, StackedBar).
/// </summary>
public class ChartSeries
{
    public string Name { get; set; } = "";
    public string Label { get; set; } = "";
    public Color Color { get; set; } = Color.Empty;
    public float Value { get; set; } = 0;
    public List<double> Values { get; } = new();
    public List<ChartPoint> Points { get; } = new();
}

/// <summary>
/// Chart data point.
/// </summary>
public class ChartPoint
{
    public string Label { get; set; } = "";
    public float Value { get; set; } = 0;
}

/// <summary>
/// Chart legend settings.
/// </summary>
public class ChartLegend
{
    public bool Visible { get; set; } = true;
    public DockStyle Dock { get; set; } = DockStyle.Right;
}

/// <summary>
/// Chart axis settings.
/// </summary>
public class ChartAxis
{
    public string Title { get; set; } = "";
    public float Min { get; set; } = 0;
    public float Max { get; set; } = 100;
    public float Interval { get; set; } = 10;
}

/// <summary>
/// Chart item for item-based charts (Bar, Pie, Funnel).
/// </summary>
public class ChartItem
{
    public string Label { get; }
    public double Value { get; }
    public Color? Color { get; }

    public ChartItem(string label, double value, Color? color = null)
    {
        Label = label ?? "";
        Value = value;
        Color = color;
    }
}