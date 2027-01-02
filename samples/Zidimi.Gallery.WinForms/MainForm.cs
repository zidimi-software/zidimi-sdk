using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using WinFormsTimer = System.Windows.Forms.Timer;
using Zidimi.UI.WinForms.Controls.Button;
using Zidimi.UI.WinForms.Controls.Calendar;
using Zidimi.UI.WinForms.Controls.Card;
using Zidimi.UI.WinForms.Controls.Chart;
using Zidimi.UI.WinForms.Controls.Clock;
using Zidimi.UI.WinForms.Controls.ComboBox;
using Zidimi.UI.WinForms.Controls.Gauge;
using Zidimi.UI.WinForms.Controls.Input;
using Zidimi.UI.WinForms.Controls.Label;
using Zidimi.UI.WinForms.Controls.ListBox;
using Zidimi.UI.WinForms.Controls.Panel;
using Zidimi.UI.WinForms.Controls.Progress;
using Zidimi.UI.WinForms.Controls.ScrollBar;
using Zidimi.UI.WinForms.Controls.SeekBar;
using Zidimi.UI.WinForms.Controls.TabControl;
using Zidimi.UI.WinForms.Controls.Toggle;
using Zidimi.UI.WinForms.Controls.TreeView;
using Zidimi.UI.WinForms.Controls.Visualizer;
using Zidimi.UI.WinForms.Controls.Visualizer.Effects;
using Zidimi.UI.WinForms.Controls.Toast;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Forms;
using Zidimi.UI.WinForms.Themes;

// Aliases to resolve ambiguities
using ZComboBoxControl = Zidimi.UI.WinForms.Controls.ComboBox.ZComboBox;
using ZComboBoxItem = Zidimi.UI.WinForms.Controls.ComboBox.ZComboBoxItem;
using ZComboBoxStyle = Zidimi.UI.WinForms.Controls.ComboBox.ComboBoxStyle;
using ZListBoxControl = Zidimi.UI.WinForms.Controls.ListBox.ZListBox;
using ZListBoxItem = Zidimi.UI.WinForms.Controls.ListBox.ZListBoxItem;
using ZBarsVisualizerBase = Zidimi.UI.WinForms.Controls.Visualizer.ZBarsVisualizer;
using ZWaveformVisualizerBase = Zidimi.UI.WinForms.Controls.Visualizer.ZWaveformVisualizer;
using ZCircularVisualizerBase = Zidimi.UI.WinForms.Controls.Visualizer.ZCircularVisualizer;
using ZSpectrumVisualizerEffect = Zidimi.UI.WinForms.Controls.Visualizer.Effects.ZSpectrumVisualizer;
using ZLiquidVisualizerEffect = Zidimi.UI.WinForms.Controls.Visualizer.Effects.ZLiquidVisualizer;
using ZClassicVisualizerEffect = Zidimi.UI.WinForms.Controls.Visualizer.Effects.ZClassicVisualizer;
using ZBarsVisualizerEffect = Zidimi.UI.WinForms.Controls.Visualizer.Effects.ZBarsVisualizer;
using ZWaveformVisualizerEffect = Zidimi.UI.WinForms.Controls.Visualizer.Effects.ZWaveformVisualizer;
using ZScrollOrientation = Zidimi.UI.WinForms.Controls.ScrollBar.ScrollOrientation;
using ZProgressBarStyle = Zidimi.UI.WinForms.Controls.Progress.ProgressBarStyle;

namespace Zidimi.Gallery.WinForms;

/// <summary>
/// Main form for the Zidimi UI WinForms Gallery.
/// Features sidebar navigation, theme switching, and dynamic page loading.
/// Pages are implemented as separate UserControls in the Pages folder.
/// </summary>
public partial class MainForm : ZForm
{
    public static MainForm? Instance { get; private set; }

    // Page definitions using the actual page classes
    // Only includes pages that are implemented; others will show a placeholder
    private readonly SidebarSection[] _sections = new[]
    {
        new SidebarSection("Getting Started", new (string Key, string Icon, Type? PageType)[] 
        { 
            ("Welcome", "▪", typeof(Pages.WelcomePage)), 
            ("QuickStart", "▸", typeof(Pages.QuickStartPage)), 
            ("Theming", "◆", typeof(Pages.ThemingPage)) 
        }),
        new SidebarSection("Controls", new (string Key, string Icon, Type? PageType)[] 
        { 
            ("Buttons", "●", typeof(Pages.ButtonsPage)), 
            ("CheckboxesRadios", "☑", null), 
            ("Toggles", "◉", null),
            ("TextInputs", "✎", null),
            ("SelectInputs", "☰", null),
            ("RangeInputs", "≡", null),
            ("AdvancedInputs", "⚙", null)
        }),
        new SidebarSection("Data Display", new (string Key, string Icon, Type? PageType)[] 
        { 
            ("ListsTrees", "≡", null), 
            ("DataGrid", "▦", null), 
            ("Cards", "□", null) 
        }),
        new SidebarSection("Progress & Status", new (string Key, string Icon, Type? PageType)[] 
        { 
            ("ProgressBars", "▬", null), 
            ("LoadingIndicators", "◌", null), 
            ("StepIndicator", "⋯", null), 
            ("Sliders", "─", null) 
        }),
        new SidebarSection("Charts", new (string Key, string Icon, Type? PageType)[] 
        { 
            ("BarLineCharts", "▤", null), 
            ("PieDonutCharts", "◔", null), 
            ("AdvancedCharts", "△", null) 
        }),
        new SidebarSection("Widgets", new (string Key, string Icon, Type? PageType)[] 
        { 
            ("CalendarClock", "◷", null), 
            ("Gauges", "◠", null) 
        }),
        new SidebarSection("Panels & Layout", new (string Key, string Icon, Type? PageType)[] 
        { 
            ("Panels", "▣", null), 
            ("Cards", "□", null) 
        }),
        new SidebarSection("Media & Visualization", new (string Key, string Icon, Type? PageType)[] 
        { 
            ("SeekBars", "♪", null), 
            ("Visualizers", "ılı", null), 
            ("VisualizerEffects", "✦", null) 
        }),
        new SidebarSection("Notifications", new (string Key, string Icon, Type? PageType)[] 
        { 
            ("Toasts", "◈", null) 
        }),
        new SidebarSection("Forms & Windows", new (string Key, string Icon, Type? PageType)[] 
        { 
            ("ZFormFeatures", "❐", null) 
        })
    };

    public MainForm()
    {
        Instance = this;
        InitializeComponent(); // Designer-generated
        InitializeForm();
        BuildSidebar();
        BuildToolbar();
        LoadAllPages();
        ShowPage("Welcome");
        StartDemoAnimations();
    }

    #region Form Initialization

    private void InitializeForm()
    {
        Text = "Zidimi UI WinForms Gallery";
        Size = new Size(1360, 840);
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;
        ShowTitleBar = true;
        ShowMinimizeButton = true;
        ShowMaximizeButton = true;
        ShowCloseButton = true;
        Radius = 8;
        UseMica = true;
        UseRoundedCorners = true;
        BackColor = ZidimiStyle.Background;
        Padding = new Padding(0, 36, 0, 0);

        _contentArea.Controls.Add(_toolbar);
    }

    #endregion

    #region Toolbar

    private void BuildToolbar()
    {
        var titleLabel = new ZLabel
        {
            Text = "Zidimi UI Gallery",
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = ZidimiStyle.TextPrimary,
            AutoSize = true,
            Location = new Point(16, 14)
        };

        var lightBtn = new ZButton 
        { 
            Text = "Light", 
            Style = ZidimiStyle.Mode == ThemeMode.Light ? ButtonStyle.Primary : ButtonStyle.Outline, 
            Size = new Size(100, 36), 
            Location = new Point(_toolbar.Width - 220, 10) 
        };
        var darkBtn = new ZButton 
        { 
            Text = "Dark", 
            Style = ZidimiStyle.Mode == ThemeMode.Dark ? ButtonStyle.Primary : ButtonStyle.Outline, 
            Size = new Size(100, 36), 
            Location = new Point(_toolbar.Width - 110, 10) 
        };
        lightBtn.Click += (_, _) => { ZidimiStyle.Mode = ThemeMode.Light; UpdateThemeButtons(); RefreshAllPages(); };
        darkBtn.Click += (_, _) => { ZidimiStyle.Mode = ThemeMode.Dark; UpdateThemeButtons(); RefreshAllPages(); };

        var collapseBtn = new ZButton { Text = "◀", Style = ButtonStyle.Ghost, Size = new Size(36, 36), Location = new Point(_sidebarWidth - 46, 10) };
        collapseBtn.Click += (_, _) => ToggleSidebar();

        var versionLabel = new ZLabel
        {
            Text = $"v{Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0"}",
            Font = new Font("Segoe UI", 8f),
            ForeColor = ZidimiStyle.TextDisabled,
            AutoSize = true,
            Location = new Point(_toolbar.Width - 300, 30)
        };

        _toolbar.Controls.AddRange(new Control[] { titleLabel, lightBtn, darkBtn, collapseBtn, versionLabel });
        _toolbar.Resize += (_, _) =>
        {
            lightBtn.Location = new Point(_toolbar.Width - 220, 10);
            darkBtn.Location = new Point(_toolbar.Width - 110, 10);
            versionLabel.Location = new Point(_toolbar.Width - 300, 30);
            collapseBtn.Location = new Point(Math.Min(_sidebarWidth, _collapsedSidebarWidth) - 46, 10);
        };
    }

    private void UpdateThemeButtons()
    {
        foreach (var ctrl in _toolbar.Controls)
        {
            if (ctrl is ZButton btn)
            {
                if (btn.Text.Contains("Light")) btn.Style = ZidimiStyle.Mode == ThemeMode.Light ? ButtonStyle.Primary : ButtonStyle.Outline;
                if (btn.Text.Contains("Dark")) btn.Style = ZidimiStyle.Mode == ThemeMode.Dark ? ButtonStyle.Primary : ButtonStyle.Outline;
            }
        }
    }

    #endregion

    #region Sidebar Navigation

    private void BuildSidebar()
    {
        var scrollPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.Transparent
        };

        var footerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 36,
            BackColor = Color.Transparent
        };

        var footer = new ZLabel
        {
            Text = "Zidimi.UI.WinForms • Open Source",
            Font = new Font("Segoe UI", 7.5f),
            ForeColor = ZidimiStyle.TextDisabled,
            AutoSize = true,
            Location = new Point(16, 10)
        };
        footerPanel.Controls.Add(footer);

        int y = 8;
        foreach (var section in _sections)
        {
            var header = new ZLabel
            {
                Text = section.Title.ToUpper(),
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = ZidimiStyle.TextDisabled,
                AutoSize = true,
                Location = new Point(16, y),
                Margin = new Padding(0, 4, 0, 2)
            };
            scrollPanel.Controls.Add(header);
            y += 22;

            foreach (var (pageKey, icon, pageType) in section.Pages)
            {
                var btn = CreateNavButton(pageKey, icon, y);
                _navButtons[pageKey] = btn;
                scrollPanel.Controls.Add(btn);
                y += 40;
            }
            y += 8;
        }

        _sidebar.Controls.Add(scrollPanel);
        _sidebar.Controls.Add(footerPanel);
    }

    private ZButton CreateNavButton(string key, string icon, int y)
    {
        var btn = new ZButton
        {
            Text = $"  {GetPageTitle(key)}",
            Style = ButtonStyle.Text,
            TextAlign = ContentAlignment.MiddleLeft,
            Size = new Size(_sidebarWidth - 24, 36),
            Location = new Point(8, y),
            Tag = key
        };

        btn.Click += (_, _) => ShowPage(key);
        btn.MouseEnter += (_, _) => { if (_currentPage != key) btn.Style = ButtonStyle.Ghost; };
        btn.MouseLeave += (_, _) => { if (_currentPage != key) btn.Style = ButtonStyle.Text; };

        return btn;
    }

    private string GetPageTitle(string key) => key switch
    {
        "Welcome" => "Welcome",
        "QuickStart" => "Quick Start",
        "Theming" => "Theming",
        "Buttons" => "Buttons",
        "CheckboxesRadios" => "Checkboxes & Radios",
        "Toggles" => "Toggles",
        "TextInputs" => "Text Inputs",
        "SelectInputs" => "Select Inputs",
        "RangeInputs" => "Range Inputs",
        "AdvancedInputs" => "Advanced Inputs",
        "ListsTrees" => "Lists & Trees",
        "DataGrid" => "Data Grid",
        "Cards" => "Cards",
        "ProgressBars" => "Progress Bars",
        "LoadingIndicators" => "Loading Indicators",
        "StepIndicator" => "Step Indicator",
        "Sliders" => "Sliders",
        "BarLineCharts" => "Bar & Line Charts",
        "PieDonutCharts" => "Pie & Donut Charts",
        "AdvancedCharts" => "Advanced Charts",
        "CalendarClock" => "Calendar & Clock",
        "Gauges" => "Gauges",
        "Panels" => "Panels",
        "SeekBars" => "Seek Bars",
        "Visualizers" => "Visualizers",
        "VisualizerEffects" => "Visualizer Effects",
        "Toasts" => "Toasts",
        "ZFormFeatures" => "ZForm Features",
        _ => key
    };

    private void ToggleSidebar()
    {
        _sidebarCollapsed = !_sidebarCollapsed;
        _sidebar.Width = _sidebarCollapsed ? _collapsedSidebarWidth : _sidebarWidth;

        foreach (var btn in _navButtons.Values)
        {
            btn.Width = _sidebar.Width - 16;
            if (_sidebarCollapsed)
            {
                btn.Text = GetIconForPage(btn.Tag as string ?? "");
                btn.TextAlign = ContentAlignment.MiddleCenter;
            }
            else
            {
                btn.Text = $"  {GetIconForPage(btn.Tag as string ?? "")}  {GetPageTitle(btn.Tag as string ?? "")}";
                btn.TextAlign = ContentAlignment.MiddleLeft;
            }
        }
    }

    private string GetIconForPage(string key) => key switch
    {
        "Welcome" => "🏠",
        "QuickStart" => "🚀",
        "Theming" => "🎨",
        "Buttons" => "🔘",
        "CheckboxesRadios" => "☑",
        "Toggles" => "🔄",
        "TextInputs" => "⌨",
        "SelectInputs" => "📋",
        "RangeInputs" => "📊",
        "AdvancedInputs" => "🔧",
        "ListsTrees" => "📑",
        "DataGrid" => "📊",
        "Cards" => "🃏",
        "ProgressBars" => "📈",
        "LoadingIndicators" => "⏳",
        "StepIndicator" => "👣",
        "Sliders" => "🎚",
        "BarLineCharts" => "📊",
        "PieDonutCharts" => "🥧",
        "AdvancedCharts" => "Advanced Charts",
        "CalendarClock" => "Calendar & Clock",
        "Gauges" => "Gauges",
        "Panels" => "Panels",
        "SeekBars" => "Seek Bars",
        "Visualizers" => "Visualizers",
        "VisualizerEffects" => "Visualizer Effects",
        "Toasts" => "Toasts",
        "ZFormFeatures" => "ZForm Features",
        _ => "•"
    };

    #endregion

    #region Page Management

    private void LoadAllPages()
    {
        foreach (var section in _sections)
        {
            foreach (var (pageKey, icon, pageType) in section.Pages)
            {
                Control page;
                if (pageType != null)
                {
                    try
                    {
                        page = (Control)Activator.CreateInstance(pageType)!;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to load page {pageKey}: {ex.Message}");
                        page = CreatePlaceholderPage(pageKey);
                    }
                }
                else
                {
                    page = CreatePlaceholderPage(pageKey);
                }

                page.Dock = DockStyle.Fill;
                page.Visible = false;
                _pages[pageKey] = page;
                _contentArea.Controls.Add(page);
            }
        }
    }

    private Control CreatePlaceholderPage(string pageKey)
    {
        var placeholder = new ZPanel { Style = PanelStyle.Card, Padding = new Padding(24), Dock = DockStyle.Fill };
        placeholder.Controls.Add(new ZLabel { Text = $"Page '{pageKey}' - Coming Soon", ForeColor = ZidimiStyle.TextSecondary, AutoSize = true, Location = new Point(24, 24) });
        return placeholder;
    }

    public void ShowPage(string key)
    {
        if (!_pages.ContainsKey(key)) return;

        if (_pages.ContainsKey(_currentPage))
            _pages[_currentPage].Visible = false;

        if (_navButtons.ContainsKey(_currentPage))
            UpdateNavButtonStyle(_currentPage, false);

        _pages[key].Visible = true;
        _pages[key].BringToFront();
        _currentPage = key;

        UpdateNavButtonStyle(key, true);
    }

    private void UpdateNavButtonStyle(string key, bool active)
    {
        if (!_navButtons.ContainsKey(key)) return;
        var btn = _navButtons[key];
        btn.Style = active ? ButtonStyle.Primary : ButtonStyle.Text;
        btn.ForeColor = active ? ZidimiStyle.TextOnPrimary : ZidimiStyle.TextPrimary;
    }

    public void RefreshAllPages()
    {
        foreach (var page in _pages.Values)
            page.Invalidate(true);
        
        UpdateThemeButtons();
    }

    #endregion

    #region Demo Animations (from original GalleryForm)

    private void StartDemoAnimations()
    {
        _seekBarTimer = new WinFormsTimer { Interval = 50 };
        _seekBarTimer.Tick += (_, _) => UpdateSeekBarDemo();
        _seekBarTimer.Start();

        _progressTimer = new WinFormsTimer { Interval = 100 };
        _progressTimer.Tick += (_, _) => UpdateProgressDemo();
        _progressTimer.Start();
    }

    private void UpdateSeekBarDemo()
    {
        if (_demoSeekBar != null && _isPlaying)
        {
            _demoSeekBar.Value = Math.Min(1.0, _demoSeekBar.Value + 0.005);
            if (_demoSeekBar.Value >= 1.0)
            {
                _demoSeekBar.Value = 0;
            }
        }
    }

    private void UpdateProgressDemo()
    {
        // Update any animated progress bars on visible pages
    }

    #endregion

}

/// <summary>
/// Represents a sidebar section with pages.
/// </summary>
internal record SidebarSection(string Title, (string Key, string Icon, Type? PageType)[] Pages);