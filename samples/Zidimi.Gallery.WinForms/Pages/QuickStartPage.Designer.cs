namespace Zidimi.Gallery.WinForms.Pages;

partial class QuickStartPage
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

        AddSectionHeader(content, "Quick Start", "Get up and running in minutes");

        AddCodeBlock(content, "Installation", @"// Via NuGet Package Manager
Install-Package Zidimi.UI.WinForms

// Or .NET CLI
dotnet add package Zidimi.UI.WinForms", "powershell");

        AddCodeBlock(content, "Basic Usage (Program.cs)", @"using System.Windows.Forms;
using Zidimi.UI.WinForms.Forms;
using Zidimi.UI.WinForms.Controls.Button;

namespace MyApp
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public class MainForm : ZForm
    {
        public MainForm()
        {
            Text = ""My Zidimi App"";
            Size = new Size(800, 600);
            UseMica = true;
            UseRoundedCorners = true;
            
            var btn = new ZButton 
            { 
                Text = ""Click Me"", 
                Style = ButtonStyle.Primary,
                Location = new Point(50, 50)
            };
            btn.Click += (_, _) => ZToast.Show(""Hello Zidimi!"", ToastType.Success);
            Controls.Add(btn);
        }
    }
}", "csharp");

        AddCodeBlock(content, "Theme Switching", @"// Switch at runtime
ZidimiStyle.Mode = ThemeMode.Dark;  // or ThemeMode.Light

// Listen for changes
ZidimiStyle.ThemeChanged += (s, e) => 
{
    // Your custom theme logic
};", "csharp");

        AddCodeBlock(content, "Custom Color Scheme", @"// Override specific colors
ZidimiStyle.Primary = Color.FromArgb(0x6366f1);
ZidimiStyle.PrimaryHover = Color.FromArgb(0x4f46e5);
ZidimiStyle.Success = Color.FromArgb(0x10b981);
ZidimiStyle.Error = Color.FromArgb(0xef4444);
ZidimiStyle.Warning = Color.FromArgb(0xf59e0b);
ZidimiStyle.Info = Color.FromArgb(0x3b82f6);

// Background tones
ZidimiStyle.Background = Color.FromArgb(0xf8fafc);
ZidimiStyle.BackgroundSecondary = Color.White;
ZidimiStyle.BackgroundTertiary = Color.FromArgb(0xf1f5f9);

// Text
ZidimiStyle.TextPrimary = Color.FromArgb(0x0f172a);
ZidimiStyle.TextSecondary = Color.FromArgb(0x475569);

// Borders & Focus
ZidimiStyle.Border = Color.FromArgb(0xe2e8f0);
ZidimiStyle.BorderHover = Color.FromArgb(0xcbd5e1);

// Apply to all existing controls
foreach (Control c in this.Controls)
    if (c is Zidimi.UI.WinForms.Controls.Core.ZControl zc)
        zc.RefreshPalette();", "csharp");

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

    private void AddCodeBlock(System.Windows.Forms.Panel parent, string title, string code, string language = "csharp")
    {
        var card = new Zidimi.UI.WinForms.Controls.Panel.ZPanel
        {
            Dock = System.Windows.Forms.DockStyle.Top,
            Style = Zidimi.UI.WinForms.Controls.Panel.PanelStyle.Card,
            Padding = new System.Windows.Forms.Padding(0),
            Margin = new System.Windows.Forms.Padding(24, 0, 24, 16),
            BackColor = System.Drawing.Color.Transparent
        };

        var headerPanel = new System.Windows.Forms.Panel
        {
            Dock = System.Windows.Forms.DockStyle.Top,
            Height = 32,
            BackColor = System.Drawing.Color.FromArgb(0x1e, 0x1e, 0x1e),
            Padding = new System.Windows.Forms.Padding(12, 4, 12, 4)
        };

        var langLabel = new System.Windows.Forms.Label
        {
            Text = language,
            Font = new System.Drawing.Font("Consolas", 8f),
            ForeColor = System.Drawing.Color.FromArgb(0x9c, 0xa3, 0xaf),
            AutoSize = true,
            Location = new System.Drawing.Point(12, 8)
        };

        var titleLabel = new System.Windows.Forms.Label
        {
            Text = title,
            Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.FromArgb(0xd4, 0xd4, 0xd4),
            AutoSize = true,
            Location = new System.Drawing.Point(80, 8)
        };

        var copyBtn = new Zidimi.UI.WinForms.Controls.Button.ZButton
        {
            Text = "Copy",
            Style = Zidimi.UI.WinForms.Enums.ButtonStyle.Ghost,
            Size = new System.Drawing.Size(60, 24),
            Location = new System.Drawing.Point(card.Width - 80, 4),
            Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right
        };
        copyBtn.Click += (_, _) => Clipboard.SetText(code);

        headerPanel.Controls.AddRange(new System.Windows.Forms.Control[] { langLabel, titleLabel, copyBtn });

        var codeTextBox = new System.Windows.Forms.TextBox
        {
            Text = code,
            Multiline = true,
            ReadOnly = true,
            Font = new System.Drawing.Font("Consolas", 9f),
            ForeColor = System.Drawing.Color.FromArgb(0xd4, 0xd4, 0xd4),
            BackColor = System.Drawing.Color.FromArgb(0x1e, 0x1e, 0x1e),
            BorderStyle = System.Windows.Forms.BorderStyle.None,
            Dock = System.Windows.Forms.DockStyle.Fill,
            ScrollBars = System.Windows.Forms.ScrollBars.Both,
            Margin = new System.Windows.Forms.Padding(0)
        };
        codeTextBox.WordWrap = false;

        int lines = code.Split('\n').Length;
        codeTextBox.Height = Math.Min(lines * 20 + 16, 400);

        var codePanel = new System.Windows.Forms.Panel
        {
            Dock = System.Windows.Forms.DockStyle.Fill,
            BackColor = System.Drawing.Color.FromArgb(0x1e, 0x1e, 0x1e),
            Padding = new System.Windows.Forms.Padding(12)
        };
        codePanel.Controls.Add(codeTextBox);

        card.Controls.Add(codePanel);
        card.Controls.Add(headerPanel);
        card.Controls.SetChildIndex(headerPanel, 0);

        parent.Controls.Add(card);
        parent.Controls.SetChildIndex(card, 0);
    }
}