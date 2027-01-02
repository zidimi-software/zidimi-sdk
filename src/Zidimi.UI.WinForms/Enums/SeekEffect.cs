namespace Zidimi.UI.WinForms.Enums;

/// <summary>
/// Visual effect drawn by <see cref="Controls.SeekBar.ZSeekBar"/>.
/// </summary>
public enum SeekEffect
{
    /// <summary>Gradient fill with a soft glow at the playhead.</summary>
    Classic,

    /// <summary>Three glowing waves that pulse with the audio level.</summary>
    Aurora,

    /// <summary>Neon tube along the top edge that flickers and casts light down.</summary>
    NeonTube,

    /// <summary>Blurred light spots; each spot pulses with one frequency band.</summary>
    Bokeh,

    /// <summary>SoundCloud-style waveform bars built from peak data or simulated peaks.</summary>
    Waveform,

    /// <summary>Blurred cover image drifting slowly like a film scene.</summary>
    Cinema,

    /// <summary>Cover image split into colored stripes revealed by playback progress.</summary>
    CoverStripes,

    /// <summary>Large cover palette blobs that drift, blend and breathe with the audio.</summary>
    ColorMesh,

    /// <summary>Iridescent metal foil with rainbow sheen and a moving highlight.</summary>
    Holographic,

    /// <summary>Watercolor ink drops blooming behind the playhead.</summary>
    InkBloom,

    /// <summary>Grid of LED cells that shimmer with the cover palette.</summary>
    LedGrid,

    /// <summary>Wavy liquid edge with bubbles rising inside the played area.</summary>
    Liquid,

    /// <summary>Threads of silk twisting together at the playhead.</summary>
    Silk,

    /// <summary>Colored spectrum bars with falling peak markers.</summary>
    Spectrum
}
