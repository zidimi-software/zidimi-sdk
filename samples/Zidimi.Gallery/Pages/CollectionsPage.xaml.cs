using System.Windows.Controls;

namespace Zidimi.Gallery.Pages;

public partial class CollectionsPage : UserControl
{
    public CollectionsPage()
    {
        InitializeComponent();

        DemoDataGrid.ItemsSource = new[]
        {
            new { Id = "01", Name = "Auth Gateway Service", Category = "Security", Latency = "12ms" },
            new { Id = "02", Name = "SQL Replication Node", Category = "Database", Latency = "4ms" },
            new { Id = "03", Name = "Blob Storage Worker", Category = "Storage", Latency = "28ms" },
            new { Id = "04", Name = "WebSocket Event Broker", Category = "Realtime", Latency = "2ms" }
        };
    }
}
