namespace Zidimi.Gallery.WinForms;

partial class MainForm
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

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        this._sidebar = new Zidimi.UI.WinForms.Controls.Panel.ZPanel();
        this._contentArea = new System.Windows.Forms.Panel();
        this._toolbar = new Zidimi.UI.WinForms.Controls.Panel.ZPanel();
        this.SuspendLayout();
        // 
        // _sidebar
        // 
        this._sidebar.Dock = System.Windows.Forms.DockStyle.Left;
        this._sidebar.Width = 260;
        this._sidebar.Style = Zidimi.UI.WinForms.Controls.Panel.PanelStyle.Card;
        this._sidebar.ShowBorder = true;
        this._sidebar.Padding = new System.Windows.Forms.Padding(0);
        this._sidebar.Name = "_sidebar";
        // 
        // _contentArea
        // 
        this._contentArea.Dock = System.Windows.Forms.DockStyle.Fill;
        this._contentArea.BackColor = Zidimi.UI.WinForms.Themes.ZidimiStyle.Background;
        this._contentArea.AutoScroll = true;
        this._contentArea.Padding = new System.Windows.Forms.Padding(0);
        this._contentArea.Name = "_contentArea";
        // 
        // _toolbar
        // 
        this._toolbar.Dock = System.Windows.Forms.DockStyle.Top;
        this._toolbar.Height = 56;
        this._toolbar.Style = Zidimi.UI.WinForms.Controls.Panel.PanelStyle.Card;
        this._toolbar.ShowBorder = true;
        this._toolbar.Padding = new System.Windows.Forms.Padding(16, 8, 16, 8);
        this._toolbar.Name = "_toolbar";
        // 
        // MainForm
        // 
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(1360, 840);
        this.Controls.Add(this._contentArea);
        this.Controls.Add(this._sidebar);
        this.MinimumSize = new System.Drawing.Size(900, 600);
        this.Name = "MainForm";
        this.Text = "Zidimi UI WinForms Gallery";
        this.ResumeLayout(false);
    }

    #endregion

    private Zidimi.UI.WinForms.Controls.Panel.ZPanel _sidebar;
    private System.Windows.Forms.Panel _contentArea;
    private Zidimi.UI.WinForms.Controls.Panel.ZPanel _toolbar;

    // State fields
    private readonly System.Collections.Generic.Dictionary<string, System.Windows.Forms.Control> _pages = new();
    private readonly System.Collections.Generic.Dictionary<string, Zidimi.UI.WinForms.Controls.Button.ZButton> _navButtons = new();

    private string _currentPage = "Welcome";
    private bool _sidebarCollapsed = false;
    private int _sidebarWidth = 260;
    private int _collapsedSidebarWidth = 60;

    // Demo state
    private System.Windows.Forms.Timer? _seekBarTimer;
    private System.Windows.Forms.Timer? _progressTimer;
    private Zidimi.UI.WinForms.Controls.SeekBar.ZSeekBar? _demoSeekBar;
    private bool _isPlaying = false;
}