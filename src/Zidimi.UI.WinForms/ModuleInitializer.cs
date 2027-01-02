using System.ComponentModel;
using System.Runtime.CompilerServices;
using Zidimi.UI.WinForms.Controls.Button;
using Zidimi.UI.WinForms.Controls.Card;
using Zidimi.UI.WinForms.Controls.Label;
using Zidimi.UI.WinForms.Controls.Panel;
using Zidimi.UI.WinForms.Controls.Progress;
using Zidimi.UI.WinForms.Controls.TextBox;
using Zidimi.UI.WinForms.Controls.Toggle;
using Zidimi.UI.WinForms.Controls.Visualizer;
using Zidimi.UI.WinForms.Themes;

[assembly: InternalsVisibleTo("Zidimi.UI.WinForms.Tests")]
[assembly: InternalsVisibleTo("DynamicProxyGenAssembly2")]

namespace Zidimi.UI.WinForms;

/// <summary>
/// Module initializer for Zidimi UI WinForms.
/// Registers toolbox items and performs one-time initialization.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ModuleInitializer
{
    private static bool _initialized;

    /// <summary>
    /// Initializes the module. Called automatically by the runtime.
    /// </summary>
    [ModuleInitializer]
    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        // Register default font fallback
        RegisterFontFallbacks();

        // Warm up theme system
        _ = ZidimiStyle.Current;

        // Register design-time metadata
        RegisterDesignTimeMetadata();
    }

    private static void RegisterFontFallbacks()
    {
        // Ensure Segoe UI is available, fallback to system fonts
        try
        {
            using var testFont = new System.Drawing.Font("Segoe UI", 8f);
            _ = testFont.Name;
        }
        catch
        {
            // Font not available, will use system default
        }
    }

    private static void RegisterDesignTimeMetadata()
    {
        // Toolbox category registration happens via ToolboxBitmap attributes
        // Additional design-time metadata can be registered here
    }

    /// <summary>
    /// Gets the version of the Zidimi UI WinForms library.
    /// </summary>
    public static string Version => typeof(ModuleInitializer).Assembly.GetName().Version?.ToString() ?? "1.0.0";

    /// <summary>
    /// Gets the library name.
    /// </summary>
    public static string LibraryName => "Zidimi UI WinForms";

    /// <summary>
    /// Gets the library description.
    /// </summary>
    public static string Description => "Modern, high-performance WinForms UI control library with theme system and animations.";
}