using System.Windows.Media;

namespace Zidimi.Gallery.Models;

public class GalleryItem
{
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Type? PageType { get; set; }
    public Geometry? Icon { get; set; }
    public string? Badge { get; set; }
    public string Keywords { get; set; } = string.Empty;

    public override string ToString() => Title;
}

public class GalleryGroup
{
    public string Name { get; set; } = string.Empty;
    public Geometry? Icon { get; set; }
    public List<GalleryItem> Items { get; set; } = [];
}
