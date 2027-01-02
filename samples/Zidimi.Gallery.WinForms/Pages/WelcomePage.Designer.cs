namespace Zidimi.Gallery.WinForms.Pages;

partial class WelcomePage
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

        var mainPanel = new Zidimi.UI.WinForms.Controls.Panel.ZPanel
        {
            Dock = System.Windows.Forms.DockStyle.Fill,
            Style = Zidimi.UI.WinForms.Controls.Panel.PanelStyle.Default,
            Padding = new System.Windows.Forms.Padding(0)
        };

        var content = new System.Windows.Forms.Panel
        {
            Dock = System.Windows.Forms.DockStyle.Fill,
            AutoScroll = true,
            BackColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.Background,
            Padding = new System.Windows.Forms.Padding(0)
        };

        mainPanel.Controls.Add(content);
        this.Controls.Add(mainPanel);

        // Hero Section
        var hero = new Zidimi.UI.WinForms.Controls.Panel.ZPanel
        {
            Dock = System.Windows.Forms.DockStyle.Top,
            Height = 280,
            Style = Zidimi.UI.WinForms.Controls.Panel.PanelStyle.Elevated,
            Margin = new System.Windows.Forms.Padding(24, 24, 24, 16),
            Padding = new System.Windows.Forms.Padding(40)
        };

        var title = new Zidimi.UI.WinForms.Controls.Label.ZLabel
        {
            Text = "Welcome to Zidimi UI WinForms",
            Font = new System.Drawing.Font("Segoe UI", 28f, System.Drawing.FontStyle.Bold),
            ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextPrimary,
            AutoSize = true,
            Location = new System.Drawing.Point(40, 40)
        };

        var subtitle = new Zidimi.UI.WinForms.Controls.Label.ZLabel
        {
            Text = "A modern, themeable, high-performance UI control library for Windows Forms.\nBuilt with \u2764\ufe0f for developers who care about craft.",
            Font = new System.Drawing.Font("Segoe UI", 12f),
            ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextSecondary,
            AutoSize = true,
            MaximumSize = new System.Drawing.Size(600, 0),
            Location = new System.Drawing.Point(40, 100)
        };

        var ctaPanel = new System.Windows.Forms.FlowLayoutPanel
        {
            FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight,
            AutoSize = true,
            Location = new System.Drawing.Point(40, 170),
            BackColor = System.Drawing.Color.Transparent
        };

        var exploreBtn = new Zidimi.UI.WinForms.Controls.Button.ZButton { Text = "🚀  Explore Controls", Style = Zidimi.UI.WinForms.Enums.ButtonStyle.Primary, Size = new System.Drawing.Size(180, 44), Margin = new System.Windows.Forms.Padding(0, 0, 12, 0) };
        exploreBtn.Click += (_, _) => MainForm.Instance?.ShowPage("QuickStart");
        var githubBtn = new Zidimi.UI.WinForms.Controls.Button.ZButton { Text = "📖  View Docs", Style = Zidimi.UI.WinForms.Enums.ButtonStyle.Outline, Size = new System.Drawing.Size(140, 44), Margin = new System.Windows.Forms.Padding(0, 0, 12, 0) };
        githubBtn.Click += (_, _) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://github.com/zidimi/zidimi-sdk") { UseShellExecute = true });
        var themeBtn = new Zidimi.UI.WinForms.Controls.Button.ZButton { Text = "🎨  Try Theming", Style = Zidimi.UI.WinForms.Enums.ButtonStyle.Ghost, Size = new System.Drawing.Size(140, 44) };
        themeBtn.Click += (_, _) => MainForm.Instance?.ShowPage("Theming");

        ctaPanel.Controls.AddRange(new System.Windows.Forms.Control[] { exploreBtn, githubBtn, themeBtn });
        hero.Controls.AddRange(new System.Windows.Forms.Control[] { title, subtitle, ctaPanel });
        content.Controls.Add(hero);
        content.Controls.SetChildIndex(hero, 0);

        // Stats Cards
        var statsPanel = new System.Windows.Forms.FlowLayoutPanel
        {
            Dock = System.Windows.Forms.DockStyle.Top,
            Height = 140,
            AutoScroll = false,
            WrapContents = true,
            Padding = new System.Windows.Forms.Padding(24, 0, 24, 16),
            BackColor = System.Drawing.Color.Transparent
        };

        var stats = new[]
        {
            ("40+", "Controls", "Buttons, Inputs, Charts, Visualizers & more"),
            ("100%", "Themeable", "Light/Dark modes with full color customization"),
            ("⚡", "High Performance", "Optimized rendering with animation support"),
            ("🎯", "Production Ready", "Used in real applications")
        };

        foreach (var (value, label, desc) in stats)
        {
            var card = CreateStatCard(value, label, desc);
            card.Margin = new System.Windows.Forms.Padding(0, 0, 16, 0);
            statsPanel.Controls.Add(card);
        }
        content.Controls.Add(statsPanel);
        content.Controls.SetChildIndex(statsPanel, 0);

        // Feature Highlights
        var featuresLabel = new Zidimi.UI.WinForms.Controls.Label.ZLabel
        {
            Text = "Key Features",
            Font = new System.Drawing.Font("Segoe UI", 18f, System.Drawing.FontStyle.Bold),
            ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextPrimary,
            AutoSize = true,
            Location = new System.Drawing.Point(24, 450)
        };
        content.Controls.Add(featuresLabel);
        content.Controls.SetChildIndex(featuresLabel, 0);

        var featuresPanel = new System.Windows.Forms.FlowLayoutPanel
        {
            Location = new System.Drawing.Point(24, 490),
            Size = new System.Drawing.Size(1200, 500),
            AutoScroll = false,
            WrapContents = true,
            Padding = new System.Windows.Forms.Padding(24, 0, 24, 24),
            BackColor = System.Drawing.Color.Transparent
        };
        featuresPanel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;

        var features = new[]
        {
            ("🎨", "Complete Theming", "Light/Dark modes, custom color schemes, CSS-like variables, runtime switching"),
            ("🔘", "Rich Button System", "10 styles: Primary, Default, Outline, Text, Danger, Success, Warning, Info, Ghost, Link"),
            ("⌨️", "Modern Inputs", "TextBox, NumericUpDown, ComboBox (with search), ListBox, TreeView, Markdown, RichTextBox"),
            ("📊", "Data Visualization", "7 chart types: Bar, Line, Pie, Donut, Stacked, Radar, Funnel"),
            ("🎵", "Audio Visualizers", "Bars, Circular, Waveform, Spectrum, Liquid, Classic effects"),
            ("🔔", "Toast Notifications", "Queue management, 4 types, actions, 7 positions, animations"),
            ("📈", "Progress & Loading", "Linear, Circular, Gradient, StepIndicator, 10+ loading styles"),
            ("🎚", "Seek Bars & Sliders", "11 seek effects, range sliders, animated thumbs"),
            ("🃏", "Cards & Panels", "6 panel styles, elevated cards with actions, glassmorphism"),
            ("🪟", "Modern Forms", "Mica/Acrylic backdrop, rounded corners, custom title bar, DPI aware")
        };

        foreach (var (icon, ftitle, desc) in features)
        {
            var card = CreateFeatureCard(icon, ftitle, desc);
            card.Margin = new System.Windows.Forms.Padding(0, 0, 20, 20);
            featuresPanel.Controls.Add(card);
        }
        content.Controls.Add(featuresPanel);
        content.Controls.SetChildIndex(featuresPanel, 0);

        this.ResumeLayout(false);
    }

    #endregion

    private Zidimi.UI.WinForms.Controls.Panel.ZPanel CreateStatCard(string value, string label, string desc)
    {
        var card = new Zidimi.UI.WinForms.Controls.Panel.ZPanel
        {
            Style = Zidimi.UI.WinForms.Controls.Panel.PanelStyle.Card,
            Size = new System.Drawing.Size(240, 110),
            Padding = new System.Windows.Forms.Padding(20)
        };

        var v = new Zidimi.UI.WinForms.Controls.Label.ZLabel { Text = value, Font = new System.Drawing.Font("Segoe UI", 24f, System.Drawing.FontStyle.Bold), ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.Primary, AutoSize = true, Location = new System.Drawing.Point(20, 12) };
        var l = new Zidimi.UI.WinForms.Controls.Label.ZLabel { Text = label, Font = new System.Drawing.Font("Segoe UI", 11f, System.Drawing.FontStyle.Bold), ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextPrimary, AutoSize = true, Location = new System.Drawing.Point(20, 52) };
        var d = new Zidimi.UI.WinForms.Controls.Label.ZLabel { Text = desc, Font = new System.Drawing.Font("Segoe UI", 8.5f), ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextDisabled, AutoSize = true, MaximumSize = new System.Drawing.Size(200, 0), Location = new System.Drawing.Point(20, 76) };

        card.Controls.AddRange(new System.Windows.Forms.Control[] { v, l, d });
        return card;
    }

    private Zidimi.UI.WinForms.Controls.Panel.ZPanel CreateFeatureCard(string icon, string title, string desc)
    {
        var card = new Zidimi.UI.WinForms.Controls.Panel.ZPanel
        {
            Style = Zidimi.UI.WinForms.Controls.Panel.PanelStyle.Card,
            Size = new System.Drawing.Size(360, 120),
            Padding = new System.Windows.Forms.Padding(20)
        };

        var i = new Zidimi.UI.WinForms.Controls.Label.ZLabel { Text = icon, Font = new System.Drawing.Font("Segoe UI", 24f), AutoSize = true, Location = new System.Drawing.Point(20, 16) };
        var t = new Zidimi.UI.WinForms.Controls.Label.ZLabel { Text = title, Font = new System.Drawing.Font("Segoe UI", 12f, System.Drawing.FontStyle.Bold), ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextPrimary, AutoSize = true, Location = new System.Drawing.Point(60, 18) };
        var d = new Zidimi.UI.WinForms.Controls.Label.ZLabel { Text = desc, Font = new System.Drawing.Font("Segoe UI", 9f), ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextSecondary, AutoSize = true, MaximumSize = new System.Drawing.Size(280, 0), Location = new System.Drawing.Point(60, 48) };

        card.Controls.AddRange(new System.Windows.Forms.Control[] { i, t, d });
        return card;
    }
}