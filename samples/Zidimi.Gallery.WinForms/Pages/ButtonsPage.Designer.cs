namespace Zidimi.Gallery.WinForms.Pages;

partial class ButtonsPage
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

        AddSectionHeader(content, "ZButton", "10 built-in styles with hover, press, and disabled states");

        // Style Gallery
        var styles = System.Enum.GetValues(typeof(Zidimi.UI.WinForms.Enums.ButtonStyle)).Cast<Zidimi.UI.WinForms.Enums.ButtonStyle>().ToArray();
        var stylePanel = new System.Windows.Forms.FlowLayoutPanel { Padding = new System.Windows.Forms.Padding(24), AutoSize = true, WrapContents = true, BackColor = System.Drawing.Color.Transparent };
        
        foreach (var style in styles)
        {
            var card = new Zidimi.UI.WinForms.Controls.Panel.ZPanel { Style = Zidimi.UI.WinForms.Controls.Panel.PanelStyle.Card, Size = new System.Drawing.Size(160, 100), Padding = new System.Windows.Forms.Padding(16), Margin = new System.Windows.Forms.Padding(8) };
            var btn = new Zidimi.UI.WinForms.Controls.Button.ZButton { Text = style.ToString(), Style = style, Size = new System.Drawing.Size(120, 40), Location = new System.Drawing.Point(20, 16) };
            var label = new Zidimi.UI.WinForms.Controls.Label.ZLabel { Text = style.ToString(), Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold), ForeColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.TextPrimary, AutoSize = true, Location = new System.Drawing.Point(20, 64) };
            card.Controls.AddRange(new System.Windows.Forms.Control[] { btn, label });
            stylePanel.Controls.Add(card);
        }
        AddCard(content, stylePanel);

        AddSectionHeader(content, "Interactive Demo", "Click buttons to see state transitions", 16);
        var demoPanel = new Zidimi.UI.WinForms.Controls.Panel.ZPanel { Style = Zidimi.UI.WinForms.Controls.Panel.PanelStyle.Card, Padding = new System.Windows.Forms.Padding(24), Margin = new System.Windows.Forms.Padding(24, 0, 24, 16), Height = 200 };
        
        var flow = new System.Windows.Forms.FlowLayoutPanel { Location = new System.Drawing.Point(24, 24), AutoSize = true, WrapContents = true, BackColor = System.Drawing.Color.Transparent };
        
        foreach (var style in new[] { Zidimi.UI.WinForms.Enums.ButtonStyle.Primary, Zidimi.UI.WinForms.Enums.ButtonStyle.Default, Zidimi.UI.WinForms.Enums.ButtonStyle.Outline, Zidimi.UI.WinForms.Enums.ButtonStyle.Text, Zidimi.UI.WinForms.Enums.ButtonStyle.Ghost, Zidimi.UI.WinForms.Enums.ButtonStyle.Link, Zidimi.UI.WinForms.Enums.ButtonStyle.Danger, Zidimi.UI.WinForms.Enums.ButtonStyle.Success, Zidimi.UI.WinForms.Enums.ButtonStyle.Warning, Zidimi.UI.WinForms.Enums.ButtonStyle.Info })
        {
            var btn = new Zidimi.UI.WinForms.Controls.Button.ZButton { Text = style.ToString(), Style = style, Size = new System.Drawing.Size(110, 38), Margin = new System.Windows.Forms.Padding(0, 0, 12, 12) };
            btn.Click += (_, _) => Zidimi.UI.WinForms.Controls.Toast.ZToast.Show($"{style} button clicked!", Zidimi.UI.WinForms.Controls.Toast.ToastType.Info);
            flow.Controls.Add(btn);
        }

        var disabledBtn = new Zidimi.UI.WinForms.Controls.Button.ZButton { Text = "Disabled", Style = Zidimi.UI.WinForms.Enums.ButtonStyle.Primary, Size = new System.Drawing.Size(110, 38), Enabled = false, Margin = new System.Windows.Forms.Padding(0, 0, 12, 12) };
        flow.Controls.Add(disabledBtn);

        demoPanel.Controls.Add(flow);
        AddCard(content, demoPanel);

        AddCodeBlock(content, "Key Properties", @"var btn = new ZButton
{
    Text = ""Click Me"",
    Style = ButtonStyle.Primary,
    Size = new Size(120, 40),
    
    AnimationMode = AnimationMode.ColorTransition,
    CornerRadius = new CornerRadius(8),
    BorderThickness = 1,
    ShowBorder = true
};

btn.Click += (s, e) => { /* handle click */ };
btn.MouseEnter += (s, e) => { /* hover */ };
btn.MouseLeave += (s, e) => { /* leave */ };", "csharp");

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

        // Need to find the content panel - we'll add to the parent's parent
        var contentPanel = this.Controls[0] as System.Windows.Forms.Panel;
        if (contentPanel != null)
        {
            contentPanel.Controls.Add(card);
            contentPanel.Controls.SetChildIndex(card, 0);
        }
    }
}