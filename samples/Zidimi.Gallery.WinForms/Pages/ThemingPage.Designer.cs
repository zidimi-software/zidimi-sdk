namespace Zidimi.Gallery.WinForms.Pages;

partial class ThemingPage
{
    /// <summary> 
    /// Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary> 
    /// Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Component Designer generated code

    /// <summary> 
    /// Required method for Designer support - do not modify 
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        this.Dock = System.Windows.Forms.DockStyle.Fill;
        this.BackColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.Background;
        this.AutoScroll = true;

        var content = new System.Windows.Forms.Panel
        {
            Dock = System.Windows.Forms.DockStyle.Fill,
            AutoScroll = true,
            BackColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.Background,
            Padding = new System.Windows.Forms.Padding(0)
        };
        this.Controls.Add(content);

        AddSectionHeader(content, "Theming System", "Complete control over appearance with runtime theme switching");

        // Theme Switcher Demo
        var themeDemo = new Zidimi.UI.WinForms.Controls.Panel.ZPanel 
        { 
            Style = Zidimi.UI.WinForms.Controls.Panel.PanelStyle.Card, 
            Padding = new System.Windows.Forms.Padding(24), 
            Margin = new System.Windows.Forms.Padding(24, 0, 24, 16), 
            Height = 100 
        };
        var themeLabel = new Zidimi.UI.WinForms.Controls.Label.ZLabel 
        { 
            Text = "Theme Mode:", 
            Font = new System.Drawing.Font("Segoe UI", 11f, System.Drawing.FontStyle.Bold), 
            Location = new System.Drawing.Point(24, 30), 
            AutoSize = true 
        };
        var lightBtn = new Zidimi.UI.WinForms.Controls.Button.ZButton 
        { 
            Text = "☀ Light", 
            Style = Zidimi.UI.WinForms.Themes.ZidimiStyle.Mode == Zidimi.UI.WinForms.Themes.ThemeMode.Light ? Zidimi.UI.WinForms.Enums.ButtonStyle.Primary : Zidimi.UI.WinForms.Enums.ButtonStyle.Outline, 
            Size = new System.Drawing.Size(100, 36), 
            Location = new System.Drawing.Point(150, 24) 
        };
        var darkBtn = new Zidimi.UI.WinForms.Controls.Button.ZButton 
        { 
            Text = "🌙 Dark", 
            Style = Zidimi.UI.WinForms.Themes.ZidimiStyle.Mode == Zidimi.UI.WinForms.Themes.ThemeMode.Dark ? Zidimi.UI.WinForms.Enums.ButtonStyle.Primary : Zidimi.UI.WinForms.Enums.ButtonStyle.Outline, 
            Size = new System.Drawing.Size(100, 36), 
            Location = new System.Drawing.Point(260, 24) 
        };
        lightBtn.Click += (_, _) => { Zidimi.UI.WinForms.Themes.ZidimiStyle.Mode = Zidimi.UI.WinForms.Themes.ThemeMode.Light; MainForm.Instance?.RefreshAllPages(); };
        darkBtn.Click += (_, _) => { Zidimi.UI.WinForms.Themes.ZidimiStyle.Mode = Zidimi.UI.WinForms.Themes.ThemeMode.Dark; MainForm.Instance?.RefreshAllPages(); };
        themeDemo.Controls.AddRange(new System.Windows.Forms.Control[] { themeLabel, lightBtn, darkBtn });
        AddCard(content, themeDemo);

        AddSectionHeader(content, "Color Palette", "Semantic color tokens used across all controls", 16);

        var palettePanel = new System.Windows.Forms.FlowLayoutPanel { Dock = System.Windows.Forms.DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new System.Windows.Forms.Padding(24, 0, 24, 16), BackColor = System.Drawing.Color.Transparent };

        var colorGroups = new System.Collections.Generic.Dictionary<string, (string Name, System.Drawing.Color Light, System.Drawing.Color Dark)[]>
        {
            ["Primary"] = new[] {
                ("Primary", Zidimi.UI.WinForms.Themes.ZidimiStyle.Primary, Zidimi.UI.WinForms.Themes.ZidimiStyle.Primary),
                ("PrimaryHover", Zidimi.UI.WinForms.Themes.ZidimiStyle.PrimaryHover, Zidimi.UI.WinForms.Themes.ZidimiStyle.PrimaryHover),
                ("PrimaryPress", Zidimi.UI.WinForms.Themes.ZidimiStyle.PrimaryPress, Zidimi.UI.WinForms.Themes.ZidimiStyle.PrimaryPress),
                ("PrimaryAlt", Zidimi.UI.WinForms.Themes.ZidimiStyle.PrimaryAlt, Zidimi.UI.WinForms.Themes.ZidimiStyle.PrimaryAlt)
            },
            ["Semantic"] = new[] {
                ("Success", Zidimi.UI.WinForms.Themes.ZidimiStyle.Success, Zidimi.UI.WinForms.Themes.ZidimiStyle.Success),
                ("SuccessHover", Zidimi.UI.WinForms.Themes.ZidimiStyle.SuccessHover, Zidimi.UI.WinForms.Themes.ZidimiStyle.SuccessHover),
                ("Warning", Zidimi.UI.WinForms.Themes.ZidimiStyle.Warning, Zidimi.UI.WinForms.Themes.ZidimiStyle.Warning),
                ("WarningHover", Zidimi.UI.WinForms.Themes.ZidimiStyle.WarningHover, Zidimi.UI.WinForms.Themes.ZidimiStyle.WarningHover),
                ("Error", Zidimi.UI.WinForms.Themes.ZidimiStyle.Error, Zidimi.UI.WinForms.Themes.ZidimiStyle.Error),
                ("ErrorHover", Zidimi.UI.WinForms.Themes.ZidimiStyle.ErrorHover, Zidimi.UI.WinForms.Themes.ZidimiStyle.ErrorHover),
                ("Info", Zidimi.UI.WinForms.Themes.ZidimiStyle.Info, Zidimi.UI.WinForms.Themes.ZidimiStyle.Info),
                ("InfoHover", Zidimi.UI.WinForms.Themes.ZidimiStyle.InfoHover, Zidimi.UI.WinForms.Themes.ZidimiStyle.InfoHover)
            },
            ["Background"] = new[] {
                ("Background", Zidimi.UI.WinForms.Themes.ZidimiStyle.Background, Zidimi.UI.WinForms.Themes.ZidimiStyle.Background),
                ("BackgroundSecondary", Zidimi.UI.WinForms.Themes.ZidimiStyle.BackgroundSecondary, Zidimi.UI.WinForms.Themes.ZidimiStyle.BackgroundSecondary),
                ("BackgroundTertiary", Zidimi.UI.WinForms.Themes.ZidimiStyle.BackgroundTertiary, Zidimi.UI.WinForms.Themes.ZidimiStyle.BackgroundTertiary),
                ("BackgroundHover", Zidimi.UI.WinForms.Themes.ZidimiStyle.BackgroundHover, Zidimi.UI.WinForms.Themes.ZidimiStyle.BackgroundHover)
            },
            ["Text"] = new[] {
                ("TextPrimary", Zidimi.UI.WinForms.Themes.ZidimiStyle.TextPrimary, Zidimi.UI.WinForms.Themes.ZidimiStyle.TextPrimary),
                ("TextSecondary", Zidimi.UI.WinForms.Themes.ZidimiStyle.TextSecondary, Zidimi.UI.WinForms.Themes.ZidimiStyle.TextSecondary),
                ("TextDisabled", Zidimi.UI.WinForms.Themes.ZidimiStyle.TextDisabled, Zidimi.UI.WinForms.Themes.ZidimiStyle.TextDisabled),
                ("TextOnPrimary", Zidimi.UI.WinForms.Themes.ZidimiStyle.TextOnPrimary, Zidimi.UI.WinForms.Themes.ZidimiStyle.TextOnPrimary)
            },
            ["Borders"] = new[] {
                ("Border", Zidimi.UI.WinForms.Themes.ZidimiStyle.Border, Zidimi.UI.WinForms.Themes.ZidimiStyle.Border),
                ("BorderHover", Zidimi.UI.WinForms.Themes.ZidimiStyle.BorderHover, Zidimi.UI.WinForms.Themes.ZidimiStyle.BorderHover),
                ("BorderPress", Zidimi.UI.WinForms.Themes.ZidimiStyle.BorderPress, Zidimi.UI.WinForms.Themes.ZidimiStyle.BorderPress),
                ("FocusRing", Zidimi.UI.WinForms.Themes.ZidimiStyle.FocusRing, Zidimi.UI.WinForms.Themes.ZidimiStyle.FocusRing)
            }
        };

        foreach (var group in colorGroups)
        {
            var groupPanel = new Zidimi.UI.WinForms.Controls.Panel.ZPanel 
            { 
                Style = Zidimi.UI.WinForms.Controls.Panel.PanelStyle.Card, 
                Padding = new System.Windows.Forms.Padding(16), 
                Margin = new System.Windows.Forms.Padding(0, 0, 16, 16), 
                MinimumSize = new System.Drawing.Size(300, 0), 
                MaximumSize = new System.Drawing.Size(380, 0) 
            };
            var groupTitle = new Zidimi.UI.WinForms.Controls.Label.ZLabel 
            { 
                Text = group.Key, 
                Font = new System.Drawing.Font("Segoe UI", 10f, System.Drawing.FontStyle.Bold), 
                ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextPrimary, 
                AutoSize = true, 
                Location = new System.Drawing.Point(16, 12) 
            };
            groupPanel.Controls.Add(groupTitle);

            int y = 40;
            foreach (var (name, light, dark) in group.Value)
            {
                var swatch = CreateColorSwatch(name, light, dark, new System.Drawing.Point(16, y));
                groupPanel.Controls.Add(swatch);
                y += 32;
            }
            groupPanel.Height = y + 16;
            palettePanel.Controls.Add(groupPanel);
        }
        AddCard(content, palettePanel);

        this.ResumeLayout(false);
    }

    #endregion

    private void AddSectionHeader(System.Windows.Forms.Panel parent, string title, string? description = null, int titleFontSize = 18, int topMargin = 24)
    {
        var headerPanel = new System.Windows.Forms.Panel
        {
            Dock = System.Windows.Forms.DockStyle.Top,
            AutoSize = true,
            Padding = new System.Windows.Forms.Padding(24, topMargin, 24, 8),
            BackColor = System.Drawing.Color.Transparent
        };

        var titleLabel = new Zidimi.UI.WinForms.Controls.Label.ZLabel
        {
            Text = title,
            Font = new System.Drawing.Font("Segoe UI", titleFontSize, System.Drawing.FontStyle.Bold),
            ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextPrimary,
            AutoSize = true,
            Dock = System.Windows.Forms.DockStyle.Top
        };
        headerPanel.Controls.Add(titleLabel);

        if (!string.IsNullOrEmpty(description))
        {
            var descLabel = new Zidimi.UI.WinForms.Controls.Label.ZLabel
            {
                Text = description,
                Font = new System.Drawing.Font("Segoe UI", 10f),
                ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextSecondary,
                AutoSize = true,
                Dock = System.Windows.Forms.DockStyle.Top,
                Margin = new System.Windows.Forms.Padding(0, 4, 0, 0)
            };
            headerPanel.Controls.Add(descLabel);
        }

        parent.Controls.Add(headerPanel);
        parent.Controls.SetChildIndex(headerPanel, 0);
    }

    private void AddCard(System.Windows.Forms.Panel parent, System.Windows.Forms.Control card)
    {
        parent.Controls.Add(card);
        parent.Controls.SetChildIndex(card, 0);
    }

    private System.Windows.Forms.Control CreateColorSwatch(string name, System.Drawing.Color light, System.Drawing.Color dark, System.Drawing.Point location)
    {
        var panel = new System.Windows.Forms.Panel { Size = new System.Drawing.Size(300, 28), Location = location, BackColor = System.Drawing.Color.Transparent };
        
        var swatchLight = new System.Windows.Forms.Panel { Size = new System.Drawing.Size(24, 24), Location = new System.Drawing.Point(0, 2), BackColor = light, BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle };
        var swatchDark = new System.Windows.Forms.Panel { Size = new System.Drawing.Size(24, 24), Location = new System.Drawing.Point(30, 2), BackColor = dark, BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle };
        
        var label = new System.Windows.Forms.Label 
        { 
            Text = $"{name}  |  #{light.R:X2}{light.G:X2}{light.B:X2} / #{dark.R:X2}{dark.G:X2}{dark.B:X2}",
            Font = new System.Drawing.Font("Segoe UI", 8f), 
            ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextSecondary,
            AutoSize = true,
            Location = new System.Drawing.Point(60, 4)
        };

        panel.Controls.AddRange(new System.Windows.Forms.Control[] { swatchLight, swatchDark, label });
        return panel;
    }
}