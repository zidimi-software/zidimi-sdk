using System;
using System.Drawing;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Controls.Button;
using Zidimi.UI.WinForms.Controls.Label;
using Zidimi.UI.WinForms.Controls.Panel;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.Gallery.WinForms.Pages;

/// <summary>
/// Base class for all gallery pages. Provides common functionality like scrollable content area,
/// section headers, code blocks, and consistent styling.
/// </summary>
public abstract class GalleryPageBase : UserControl
{
    protected ZPanel _mainPanel = null!;
    protected Panel _scrollableContent = null!;

    protected GalleryPageBase()
    {
        InitializeBase();
        BuildPage();
    }

    private void InitializeBase()
    {
        Dock = DockStyle.Fill;
        BackColor = ZidimiStyle.Background;

        _mainPanel = new ZPanel
        {
            Dock = DockStyle.Fill,
            Style = PanelStyle.Default,
            Padding = new Padding(0),
            BackColor = ZidimiStyle.Background
        };

        _scrollableContent = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = ZidimiStyle.Background,
            Padding = new Padding(0)
        };

        _mainPanel.Controls.Add(_scrollableContent);
        Controls.Add(_mainPanel);
    }

    /// <summary>
    /// Override to build the page content. Called from constructor.
    /// </summary>
    protected abstract void BuildPage();

    #region Helper Methods

    /// <summary>
    /// Creates a section header with title and optional description.
    /// </summary>
    protected void AddSectionHeader(string title, string? description = null, int titleFontSize = 18, int topMargin = 24)
    {
        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(24, topMargin, 24, 8),
            BackColor = Color.Transparent
        };

        var titleLabel = new Zidimi.UI.WinForms.Controls.Label.ZLabel
        {
            Text = title,
            Font = new Font("Segoe UI", titleFontSize, FontStyle.Bold),
            ForeColor = ZidimiStyle.TextPrimary,
            AutoSize = true,
            Dock = DockStyle.Top
        };
        headerPanel.Controls.Add(titleLabel);

        if (!string.IsNullOrEmpty(description))
        {
            var descLabel = new Zidimi.UI.WinForms.Controls.Label.ZLabel
            {
                Text = description,
                Font = new Font("Segoe UI", 10f),
                ForeColor = ZidimiStyle.TextSecondary,
                AutoSize = true,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 4, 0, 0)
            };
            headerPanel.Controls.Add(descLabel);
        }

        // Add to top of scrollable content (reverse order to maintain correct stacking)
        _scrollableContent.Controls.Add(headerPanel);
        _scrollableContent.Controls.SetChildIndex(headerPanel, 0);
    }

    /// <summary>
    /// Creates a card-style panel with consistent styling.
    /// </summary>
    protected ZPanel CreateCard(int? height = null, Padding? padding = null)
    {
        var card = new ZPanel
        {
            Dock = DockStyle.Top,
            Style = PanelStyle.Card,
            Padding = padding ?? new Padding(24),
            Margin = new Padding(24, 0, 24, 16),
            BackColor = Color.Transparent
        };
        if (height.HasValue) card.Height = height.Value;
        return card;
    }

    /// <summary>
    /// Creates a flow layout panel for arranging controls horizontally with wrapping.
    /// </summary>
    protected FlowLayoutPanel CreateFlowLayout(FlowDirection direction = FlowDirection.LeftToRight, bool wrapContents = true, Padding? padding = null)
    {
        return new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = direction,
            WrapContents = wrapContents,
            Padding = padding ?? new Padding(0),
            BackColor = Color.Transparent
        };
    }

    /// <summary>
    /// Adds a code block with syntax highlighting appearance.
    /// </summary>
    protected void AddCodeBlock(string title, string code, string language = "csharp")
    {
        var card = CreateCard();
        card.Dock = DockStyle.Top;

        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 32,
            BackColor = Color.FromArgb(0x1e, 0x1e, 0x1e),
            Padding = new Padding(12, 4, 12, 4)
        };

        var langLabel = new Label
        {
            Text = language,
            Font = new Font("Consolas", 8f),
            ForeColor = Color.FromArgb(0x9c, 0xa3, 0xaf),
            AutoSize = true,
            Location = new Point(12, 8)
        };

        var titleLabel = new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = Color.FromArgb(0xd4, 0xd4, 0xd4),
            AutoSize = true,
            Location = new Point(80, 8)
        };

        var copyBtn = new ZButton
        {
            Text = "Copy",
            Style = ButtonStyle.Ghost,
            Size = new Size(60, 24),
            Location = new Point(card.Width - 80, 4),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        copyBtn.Click += (_, _) => Clipboard.SetText(code);

        headerPanel.Controls.AddRange(new Control[] { langLabel, titleLabel, copyBtn });

        var codeTextBox = new TextBox
        {
            Text = code,
            Multiline = true,
            ReadOnly = true,
            Font = new Font("Consolas", 9f),
            ForeColor = Color.FromArgb(0xd4, 0xd4, 0xd4),
            BackColor = Color.FromArgb(0x1e, 0x1e, 0x1e),
            BorderStyle = BorderStyle.None,
            Dock = DockStyle.Fill,
            ScrollBars = ScrollBars.Both,
            Margin = new Padding(0)
        };
        codeTextBox.Multiline = true;
        codeTextBox.WordWrap = false;

        // Adjust height based on line count
        int lines = code.Split('\n').Length;
        codeTextBox.Height = Math.Min(lines * 20 + 16, 400);

        var codePanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(0x1e, 0x1e, 0x1e),
            Padding = new Padding(12)
        };
        codePanel.Controls.Add(codeTextBox);

        card.Controls.Add(codePanel);
        card.Controls.Add(headerPanel);
        card.Controls.SetChildIndex(headerPanel, 0);

        _scrollableContent.Controls.Add(card);
        _scrollableContent.Controls.SetChildIndex(card, 0);
    }

    /// <summary>
    /// Adds a card panel to the page content.
    /// </summary>
    protected void AddCard(ZPanel card)
    {
        _scrollableContent.Controls.Add(card);
        _scrollableContent.Controls.SetChildIndex(card, 0);
    }

    #endregion
}