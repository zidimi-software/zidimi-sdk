using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Xml;

namespace Zidimi.UI.WinForms.Themes;

/// <summary>
/// Loads color schemes from embedded XML theme files.
/// </summary>
public static class XmlThemeLoader
{
    private static readonly Dictionary<string, IColorScheme> _cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Loads a theme from an embedded XML resource.
    /// </summary>
    /// <param name="themeName">The theme name (e.g., "LightTheme", "DarkTheme").</param>
    /// <returns>The loaded color scheme.</returns>
    public static IColorScheme LoadTheme(string themeName)
    {
        if (_cache.TryGetValue(themeName, out var cached))
        {
            return cached;
        }

        var assembly = Assembly.GetExecutingAssembly();
        string resourceName = $"Zidimi.UI.WinForms.Themes.Xml.{themeName}.xml";

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
        {
            throw new InvalidOperationException($"Theme resource '{resourceName}' not found.");
        }

        var scheme = ParseTheme(stream);
        _cache[themeName] = scheme;
        return scheme;
    }

    /// <summary>
    /// Loads a theme from an XML file path.
    /// </summary>
    public static IColorScheme LoadThemeFromFile(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return ParseTheme(stream);
    }

    /// <summary>
    /// Gets all available embedded theme names.
    /// </summary>
    public static string[] GetAvailableThemes()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var names = assembly.GetManifestResourceNames();
        var themes = new List<string>();

        foreach (var name in names)
        {
            if (name.StartsWith("Zidimi.UI.WinForms.Themes.Xml.", StringComparison.Ordinal) &&
                name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            {
                string themeName = name["Zidimi.UI.WinForms.Themes.Xml.".Length..^4];
                themes.Add(themeName);
            }
        }

        return themes.ToArray();
    }

    /// <summary>
    /// Clears the theme cache.
    /// </summary>
    public static void ClearCache()
    {
        _cache.Clear();
    }

    private static IColorScheme ParseTheme(Stream stream)
    {
        var colors = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase);

        var settings = new XmlReaderSettings
        {
            IgnoreWhitespace = true,
            IgnoreComments = true
        };

        using var reader = XmlReader.Create(stream, settings);

        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element && reader.Name == "Color")
            {
                string? name = reader.GetAttribute("Name");
                string? value = reader.GetAttribute("Value");

                if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(value))
                {
                    try
                    {
                        colors[name] = ColorTranslator.FromHtml(value);
                    }
                    catch
                    {
                        // Ignore invalid colors
                    }
                }
            }
        }

        return new XmlColorScheme(colors);
    }

    /// <summary>
    /// Color scheme implementation backed by a dictionary from XML.
    /// </summary>
    private sealed class XmlColorScheme : IColorScheme
    {
        private readonly Dictionary<string, Color> _colors;

        public XmlColorScheme(Dictionary<string, Color> colors)
        {
            _colors = colors;
        }

        public Color Resolve(Colour colour)
        {
            return _colors.TryGetValue(colour.ToString(), out var c) ? c : Color.Magenta;
        }

        // Primary
        public Color Primary => Get("Primary");
        public Color PrimaryHover => Get("PrimaryHover");
        public Color PrimaryPress => Get("PrimaryPress");
        public Color PrimaryAlt => Get("PrimaryAlt");
        public Color PrimaryAltHover => Get("PrimaryAltHover");
        public Color PrimaryAltPress => Get("PrimaryAltPress");

        // Foreground
        public Color Foreground => Get("Foreground");
        public Color ForegroundHover => Get("ForegroundHover");
        public Color ForegroundPress => Get("ForegroundPress");
        public Color ForegroundPressMuted => Get("ForegroundPressMuted");

        // Border
        public Color Border => Get("Border");
        public Color BorderHover => Get("BorderHover");
        public Color BorderPress => Get("BorderPress");

        // Background
        public Color Background => Get("Background");
        public Color BackgroundSecondary => Get("BackgroundSecondary");
        public Color BackgroundTertiary => Get("BackgroundTertiary");
        public Color BackgroundHover => Get("BackgroundHover");
        public Color BackgroundPress => Get("BackgroundPress");

        // Text
        public Color TextPrimary => Get("TextPrimary");
        public Color TextSecondary => Get("TextSecondary");
        public Color TextDisabled => Get("TextDisabled");
        public Color TextOnPrimary => Get("TextOnPrimary");

        // Semantic
        public Color Success => Get("Success");
        public Color SuccessHover => Get("SuccessHover");
        public Color SuccessPress => Get("SuccessPress");
        public Color Warning => Get("Warning");
        public Color WarningHover => Get("WarningHover");
        public Color WarningPress => Get("WarningPress");
        public Color Error => Get("Error");
        public Color ErrorHover => Get("ErrorHover");
        public Color ErrorPress => Get("ErrorPress");
        public Color Info => Get("Info");
        public Color InfoHover => Get("InfoHover");
        public Color InfoPress => Get("InfoPress");

        // Progress
        public Color ProgressBar => Get("ProgressBar");
        public Color ProgressBarBase => Get("ProgressBarBase");
        public Color ProgressBarBorder => Get("ProgressBarBorder");

        // Toggle
        public Color ToggleOn => Get("ToggleOn");
        public Color ToggleOff => Get("ToggleOff");
        public Color ToggleLever => Get("ToggleLever");
        public Color ToggleTrackOn => Get("ToggleTrackOn");
        public Color ToggleTrackOff => Get("ToggleTrackOff");

        // Gauge
        public Color GaugeBar => Get("GaugeBar");
        public Color GaugeBase => Get("GaugeBase");
        public Color GaugeBackground => Get("GaugeBackground");

        // Form
        public Color FormTitleBar => Get("FormTitleBar");
        public Color FormTitleText => Get("FormTitleText");
        public Color FormBorder => Get("FormBorder");
        public Color FormAccent => Get("FormAccent");
        public Color FormCaptionButtonHover => Get("FormCaptionButtonHover");
        public Color FormCloseButtonHover => Get("FormCloseButtonHover");
        public Color FormBackground => Get("FormBackground");

        // Scrollbar
        public Color ScrollBarThumb => Get("ScrollBarThumb");
        public Color ScrollBarThumbHover => Get("ScrollBarThumbHover");
        public Color ScrollBarThumbPress => Get("ScrollBarThumbPress");
        public Color ScrollBarTrack => Get("ScrollBarTrack");

        // Card
        public Color CardBackground => Get("CardBackground");
        public Color CardBorder => Get("CardBorder");
        public Color CardShadow => Get("CardShadow");

        // Divider
        public Color Divider => Get("Divider");

        // Focus
        public Color FocusRing => Get("FocusRing");
        public Color FocusRingSecondary => Get("FocusRingSecondary");

        // Disabled
        public Color DisabledBackground => Get("DisabledBackground");
        public Color DisabledText => Get("DisabledText");
        public Color DisabledBorder => Get("DisabledBorder");

        private Color Get(string name)
        {
            return _colors.TryGetValue(name, out var c) ? c : Color.Magenta;
        }
    }
}