namespace Zidimi.UI.Wpf.Controls.ImageView;

/// <summary>Blur kernel used by <see cref="ZidimiImageView"/>.</summary>
public enum ImageBlurMode
{
    /// <summary>Smooth separable Gaussian convolution.</summary>
    Gaussian,

    /// <summary>Fast uniform box convolution.</summary>
    Box,

    /// <summary>Multi-pass sliding box approximation of Gaussian blur (Mario Klingemann Stack Blur).</summary>
    Stack,

    /// <summary>Iterative offset corner-sampling blur (game &amp; frosted glass style).</summary>
    Kawase,

    /// <summary>Two-pass orthogonal and diagonal Kawase blur for rich frosted glass diffusion.</summary>
    DualKawase,

    /// <summary>Directional motion blur along an angle.</summary>
    Motion,

    /// <summary>Zoom blur radiating outward from the center.</summary>
    Radial,

    /// <summary>Edge-preserving bilateral smoothing combining spatial and range distance.</summary>
    Bilateral,

    /// <summary>Threshold-based edge-preserving surface blur.</summary>
    Surface,

    /// <summary>Noise-reduction median filter.</summary>
    Median
}
