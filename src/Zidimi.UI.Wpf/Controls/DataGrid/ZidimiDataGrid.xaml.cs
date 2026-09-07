namespace Zidimi.UI.Wpf.Controls.DataGrid;

/// <summary>
/// Semantic subtype DataGrid styled for Zidimi modern theme.
/// </summary>
public class ZidimiDataGrid : System.Windows.Controls.DataGrid
{
    static ZidimiDataGrid()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiDataGrid), new FrameworkPropertyMetadata(typeof(ZidimiDataGrid)));
    }
}
