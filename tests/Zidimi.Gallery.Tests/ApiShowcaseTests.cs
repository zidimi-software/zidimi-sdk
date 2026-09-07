using Zidimi.Gallery.Models;

namespace Zidimi.Gallery.Tests;

public sealed class ApiShowcaseTests
{
    [Fact]
    public void ControlApiCatalog_DiscoversPublicControlsAndDependencyProperties()
    {
        var controls = ControlApiCatalog.Discover();

        Assert.NotEmpty(controls);
        Assert.Contains(controls, item => item.Name == "ZidimiButton");
        Assert.Contains(controls, item => item.Name == "ZidimiImageView");
        Assert.Contains(controls, item => item.Name == "ZidimiGauge");
        Assert.All(controls, item => Assert.False(string.IsNullOrWhiteSpace(item.Namespace)));
    }

    [Fact]
    public void ControlApiCatalog_ImageViewExposesToolkitSurface()
    {
        var image = Assert.Single(ControlApiCatalog.Discover(), item => item.Name == "ZidimiImageView");

        Assert.Contains(nameof(Zidimi.UI.Wpf.Controls.ImageView.ZidimiImageView.SourceProperty), image.DependencyProperties);
        Assert.Contains(nameof(Zidimi.UI.Wpf.Controls.ImageView.ZidimiImageView.CornerRadiusProperty), image.DependencyProperties);
        Assert.Contains(nameof(Zidimi.UI.Wpf.Controls.ImageView.ZidimiImageView.ImageBlurProperty), image.DependencyProperties);
        Assert.Contains(nameof(Zidimi.UI.Wpf.Controls.ImageView.ZidimiImageView.BrightnessProperty), image.DependencyProperties);
        Assert.Contains(nameof(Zidimi.UI.Wpf.Controls.ImageView.ZidimiImageView.ContrastProperty), image.DependencyProperties);
        Assert.Contains(nameof(Zidimi.UI.Wpf.Controls.ImageView.ZidimiImageView.SaturationProperty), image.DependencyProperties);
        Assert.Contains(nameof(Zidimi.UI.Wpf.Controls.ImageView.ZidimiImageView.GrayscaleProperty), image.DependencyProperties);
    }
}
