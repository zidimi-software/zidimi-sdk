namespace Zidimi.UI.Wpf.Controls.Chart;

/// <summary>
/// Danh sách đầy đủ các loại biểu đồ từ template (docs/ui_template/charts).
/// Gom theo 7 nhóm để dễ quản lý và phân phối logic vẽ.
/// 
/// NOTE: Các loại có [Dedicated] có implementation riêng (ZidimiLineChart, ZidimiPieChart, ZidimiBarChart, ZidimiGauge)
/// với UX tốt hơn (animations, interactions, tooltips). ZidimiChart (unified) chỉ hỗ trợ các loại còn lại.
/// </summary>
public enum ChartType
{
    // Nhóm 1: So sánh
    /// <summary>[Dedicated] Use ZidimiBarChart (Orientation.Vertical) for hover, staggered animations, tooltips.</summary>
    Column,
    /// <summary>[Dedicated] Use ZidimiBarChart (Orientation.Horizontal) for hover, staggered animations, tooltips.</summary>
    Bar,
    GroupedColumn,
    StackedColumn,
    StackedColumn100,
    StackedBar,
    Lollipop,
    DotPlot,
    Dumbbell,
    Bullet,
    DivergingBar,
    Waterfall,
    Pareto,
    RadialBar,
    PolarArea,
    Radar,
    ParallelCoordinates,
    Pictogram,
    Slope,

    // Nhóm 2: Xu hướng & thời gian
    /// <summary>[Dedicated] Use ZidimiLineChart for curved lines, clip reveal animation, interactive data points, tooltips.</summary>
    Line,
    /// <summary>[Dedicated] Use ZidimiLineChart (IsCurved=true) for Catmull-Rom splines.</summary>
    Spline,
    /// <summary>[Dedicated] Use ZidimiLineChart (IsAreaFilled=true) for area fill with gradient.</summary>
    SplineArea,
    /// <summary>[Dedicated] Use ZidimiLineChart (IsCurved=false) for step interpolation.</summary>
    StepLine,
    /// <summary>[Dedicated] Use ZidimiLineChart for multi-series support.</summary>
    MultiLine,
    /// <summary>[Dedicated] Use ZidimiLineChart (IsAreaFilled=true).</summary>
    Area,
    /// <summary>[Dedicated] Use ZidimiLineChart for stacked area.</summary>
    StackedArea,
    /// <summary>[Dedicated] Use ZidimiLineChart for 100% stacked area.</summary>
    Area100,
    /// <summary>[Dedicated] Use ZidimiLineChart for streamgraph.</summary>
    Streamgraph,
    /// <summary>[Dedicated] Use ZidimiLineChart for range area (min/max band).</summary>
    RangeArea,
    /// <summary>[Dedicated] Use ZidimiLineChart for compact sparklines.</summary>
    Sparkline,
    /// <summary>[Dedicated] Use ZidimiLineChart for bump chart (rank over time).</summary>
    Bump,
    /// <summary>[Dedicated] Use ZidimiLineChart for horizon chart (compressed area).</summary>
    Horizon,
    /// <summary>[Dedicated] Use ZidimiLineChart for financial candlesticks.</summary>
    Candlestick,
    /// <summary>[Dedicated] Use ZidimiLineChart for OHLC bars.</summary>
    OHLC,
    /// <summary>[Dedicated] Use ZidimiLineChart for Renko bricks.</summary>
    Renko,
    /// <summary>[Dedicated] Use ZidimiLineChart for Gantt timeline.</summary>
    Gantt,
    /// <summary>[Dedicated] Use ZidimiLineChart for timeline events.</summary>
    Timeline,

    // Nhóm 3: Tỷ trọng & phân cấp
    /// <summary>[Dedicated] Use ZidimiPieChart for legend, center content, hover highlight, slice aggregation.</summary>
    Pie,
    /// <summary>[Dedicated] Use ZidimiPieChart for exploded slices.</summary>
    ExplodedPie,
    /// <summary>[Dedicated] Use ZidimiPieChart (HoleRatio > 0) for donut with center content.</summary>
    Donut,
    /// <summary>[Dedicated] Use ZidimiPieChart for semi-donut.</summary>
    SemiDonut,
    /// <summary>[Dedicated] Use ZidimiPieChart for rounded donut segments.</summary>
    RoundedDonut,
    Sunburst,
    Treemap,
    Waffle,
    Marimekko,
    Funnel,
    Pyramid,
    Icicle,
    CirclePacking,
    Venn,

    // Nhóm 4: Phân bố
    Histogram,
    Density,
    Ridgeline,
    BoxPlot,
    Violin,
    StripPlot,
    Beeswarm,
    PopulationPyramid,
    Hexbin,
    Contour,

    // Nhóm 5: Tương quan & ma trận
    Scatter,
    ScatterTrendline,
    Bubble,
    ConnectedScatter,
    Quadrant,
    Heatmap,
    CalendarHeatmap,
    CorrelationMatrix,
    RadialHeatmap,
    ErrorBars,
    ControlChart,

    // Nhóm 6: Luồng & quan hệ
    Sankey,
    Alluvial,
    Chord,
    NetworkGraph,
    ArcDiagram,
    Tree,
    Dendrogram,

    // Nhóm 7: KPI, đồng hồ & widget
    /// <summary>[Dedicated] Use ZidimiGauge for animated sweep, glow effect, center value display, tooltip.</summary>
    Gauge,
    /// <summary>[Dedicated] Use ZidimiGauge for speedometer style.</summary>
    Speedometer,
    /// <summary>[Dedicated] Use ZidimiGauge for ring progress.</summary>
    RingProgress,
    /// <summary>[Dedicated] Use ZidimiGauge for activity rings (Apple Watch style).</summary>
    ActivityRings,
    /// <summary>[Dedicated] Use ZidimiGauge for progress bars.</summary>
    ProgressBars,
    /// <summary>[Dedicated] Use ZidimiGauge for segmented progress.</summary>
    SegmentedProgress,
    /// <summary>[Dedicated] Use ZidimiGauge for liquid fill gauge.</summary>
    LiquidFill,
    /// <summary>[Dedicated] Use ZidimiGauge for thermometer gauge.</summary>
    Thermometer,
    /// <summary>[Dedicated] Use ZidimiGauge for battery indicator.</summary>
    Battery,
    StatCard,
    EqualizerVU,
    LiveMonitor,
    TileMap,
    WordCloud,
    Spiral
}
