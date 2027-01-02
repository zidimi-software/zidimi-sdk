using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using WinFormsTabControl = System.Windows.Forms.TabControl;
using WinFormsTabPage = System.Windows.Forms.TabPage;
using WinFormsPanel = System.Windows.Forms.Panel;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.TabControl;

/// <summary>
/// Modern tab control with animated transitions, close buttons, drag-reorder,
/// and theme-aware styling.
/// </summary>
[ToolboxBitmap(typeof(WinFormsTabControl))]
[DefaultEvent("SelectedIndexChanged")]
[DesignerCategory("Code")]
public class ZTabControl : ZControl
{
    #region Fields

    private readonly List<ZTabPage> _pages = new();
    private int _selectedIndex = -1;
    private TabAlignment _alignment = TabAlignment.Top;
    private TabStyle _style = TabStyle.Modern;
    private bool _showCloseButtons = false;
    private bool _allowReorder = false;
    private bool _multiline = false;
    private int _tabHeight = 40;
    private int _tabWidth = 0; // 0 = auto
    private int _iconSize = 16;
    private int _iconSpacing = 6;
    private int _closeButtonSize = 16;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _backNormal;
    private Color _tabBackNormal, _tabBackHover, _tabBackSelected, _tabBackDisabled;
    private Color _tabBorderNormal, _tabBorderHover, _tabBorderSelected;
    private Color _tabTextNormal, _tabTextHover, _tabTextSelected, _tabTextDisabled;
    private Color _closeButtonNormal, _closeButtonHover, _closeButtonPress;
    private Color _contentBack, _contentBorder;

    // Animation
    private float _selectionProgress = 0f;
    private int _animatingFromIndex = -1;
    private int _animatingToIndex = -1;
    private int _hoveredTabIndex = -1;
    private int _hotCloseButtonIndex = -1;
    private Rectangle[] _tabRects = Array.Empty<Rectangle>();

    // Drag reorder
    private int _dragStartIndex = -1;
    private Point _dragStartPoint;
    private bool _isDragging = false;

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    [Category("Action")] public event EventHandler? SelectedIndexChanged;
    [Category("Action")] public event EventHandler<ZTabControlEventArgs>? SelectedIndexChanging;
    [Category("Action")] public event EventHandler<ZTabPageEventArgs>? TabClosed;
    [Category("Action")] public event EventHandler<ZTabPageEventArgs>? TabClosing;
    [Category("Action")] public event EventHandler<ZTabPageEventArgs>? TabReordered;

    #endregion

    #region Constructor

    public ZTabControl()
    {
        Size = new Size(400, 300);
        MinimumSize = new Size(100, 50);
        TabStop = true;

        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        Padding = new Padding(0);
        BorderThickness = 1;
        CornerRadius = new CornerRadius(8);

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.15;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += OnAnimationProgress;

        RefreshPalette();
    }

    #endregion

    #region Properties - Pages

    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ZTabPage> Pages => _pages;

    [Category("Appearance"), DefaultValue(-1), Browsable(false)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_selectedIndex == value) return;
            if (value < -1 || value >= _pages.Count) return;

            var e = new ZTabControlEventArgs(_selectedIndex, value, false);
            SelectedIndexChanging?.Invoke(this, e);
            if (e.Cancel) return;

            _animatingFromIndex = _selectedIndex;
            _animatingToIndex = value;
            _selectionProgress = 0f;
            _selectedIndex = value;
            AnimationManager.StartAnimation(AnimationDirection.In);

            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    [Category("Appearance"), Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ZTabPage? SelectedPage
    {
        get => _selectedIndex >= 0 && _selectedIndex < _pages.Count ? _pages[_selectedIndex] : null;
        set
        {
            int index = _pages.IndexOf(value);
            SelectedIndex = index;
        }
    }

    [Category("Layout"), DefaultValue(TabAlignment.Top)]
    public TabAlignment Alignment
    {
        get => _alignment;
        set { if (_alignment == value) return; _alignment = value; UpdateLayout(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(TabStyle.Modern)]
    public TabStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ShowCloseButtons
    {
        get => _showCloseButtons;
        set { _showCloseButtons = value; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool AllowReorder
    {
        get => _allowReorder;
        set { _allowReorder = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(false)]
    public bool Multiline
    {
        get => _multiline;
        set { _multiline = value; UpdateLayout(); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(40)]
    public int TabHeight
    {
        get => _tabHeight;
        set { _tabHeight = Math.Max(24, value); UpdateLayout(); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(0)]
    public int TabWidth
    {
        get => _tabWidth;
        set { _tabWidth = Math.Max(0, value); UpdateLayout(); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(16)]
    public int IconSize
    {
        get => _iconSize;
        set { _iconSize = Math.Max(0, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(6)]
    public int IconSpacing
    {
        get => _iconSpacing;
        set { _iconSpacing = Math.Max(0, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(16)]
    public int CloseButtonSize
    {
        get => _closeButtonSize;
        set { _closeButtonSize = Math.Max(12, value); Invalidate(); }
    }

    [Category("Appearance")]
    [AllowNull]
    public override Font Font
    {
        get => base.Font;
        set { base.Font = value; UpdateLayout(); Invalidate(); }
    }

    #endregion

    #region Properties - Custom Colors

    [Category("Colors")] public Color BackNormalColor { get => _backNormal; set { _backNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TabBackNormalColor { get => _tabBackNormal; set { _tabBackNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TabBackHoverColor { get => _tabBackHover; set { _tabBackHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TabBackSelectedColor { get => _tabBackSelected; set { _tabBackSelected = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TabBackDisabledColor { get => _tabBackDisabled; set { _tabBackDisabled = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color TabBorderNormalColor { get => _tabBorderNormal; set { _tabBorderNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TabBorderHoverColor { get => _tabBorderHover; set { _tabBorderHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TabBorderSelectedColor { get => _tabBorderSelected; set { _tabBorderSelected = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color TabTextNormalColor { get => _tabTextNormal; set { _tabTextNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TabTextHoverColor { get => _tabTextHover; set { _tabTextHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TabTextSelectedColor { get => _tabTextSelected; set { _tabTextSelected = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TabTextDisabledColor { get => _tabTextDisabled; set { _tabTextDisabled = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color CloseButtonNormalColor { get => _closeButtonNormal; set { _closeButtonNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color CloseButtonHoverColor { get => _closeButtonHover; set { _closeButtonHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color CloseButtonPressColor { get => _closeButtonPress; set { _closeButtonPress = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color ContentBackColor { get => _contentBack; set { _contentBack = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ContentBorderColor { get => _contentBorder; set { _contentBorder = value; _customColors = true; Invalidate(); } }

    #endregion

    #region Properties - Animation

    [Category("Behavior"), DefaultValue(AnimationMode.Slide)]
    public new AnimationMode AnimationMode
    {
        get => base.AnimationMode;
        set => base.AnimationMode = value;
    }

    #endregion

    #region Core Overrides

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { using var g = CreateGraphics(); _dpiScale = g.DpiX / 96f; } catch { _dpiScale = 1f; }
        RefreshPalette();
        UpdateLayout();
    }

    protected override void OnRefreshTheme()
    {
        if (!_customColors) RefreshPalette();
    }

    protected override void OnThemeChanged(ThemeChangedEventArgs e)
    {
        if (!_customColors) RefreshPalette();
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is ZTabPage page)
        {
            AddPage(page);
        }
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control is ZTabPage page)
        {
            RemovePage(page);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            int tabIndex = HitTestTab(e.Location);
            if (tabIndex >= 0)
            {
                if (_hotCloseButtonIndex == tabIndex)
                {
                    CloseTab(tabIndex);
                }
                else
                {
                    SelectedIndex = tabIndex;
                    if (_allowReorder)
                    {
                        _dragStartIndex = tabIndex;
                        _dragStartPoint = e.Location;
                    }
                }
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _hoveredTabIndex = HitTestTab(e.Location);

        // Check close button hover
        int prevHotClose = _hotCloseButtonIndex;
        _hotCloseButtonIndex = -1;
        if (_showCloseButtons && _hoveredTabIndex >= 0)
        {
            var tabRect = _tabRects[_hoveredTabIndex];
            var closeRect = GetCloseButtonRect(tabRect);
            if (closeRect.Contains(e.Location))
                _hotCloseButtonIndex = _hoveredTabIndex;
        }

        if (prevHotClose != _hotCloseButtonIndex)
            Invalidate();

        // Drag reorder
        if (_allowReorder && _dragStartIndex >= 0 && !_isDragging)
        {
            if (Math.Abs(e.X - _dragStartPoint.X) > SystemInformation.DragSize.Width ||
                Math.Abs(e.Y - _dragStartPoint.Y) > SystemInformation.DragSize.Height)
            {
                _isDragging = true;
                DoDragDrop(_dragStartIndex, DragDropEffects.Move);
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_isDragging)
        {
            _isDragging = false;
            int dropIndex = HitTestTab(e.Location);
            if (dropIndex >= 0 && dropIndex != _dragStartIndex)
            {
                ReorderTab(_dragStartIndex, dropIndex);
            }
            _dragStartIndex = -1;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoveredTabIndex = -1;
        _hotCloseButtonIndex = -1;
        Invalidate();
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        if (_allowReorder && e.Data?.GetDataPresent(typeof(int)) == true)
        {
            e.Effect = DragDropEffects.Move;
            Point clientPt = PointToClient(new Point(e.X, e.Y));
            int dropIndex = HitTestTab(clientPt);
            if (dropIndex >= 0)
            {
                // Visual feedback during drag
                Invalidate();
            }
        }
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        if (_allowReorder && e.Data?.GetDataPresent(typeof(int)) == true)
        {
            int dragIndex = (int)e.Data.GetData(typeof(int))!;
            Point clientPt = PointToClient(new Point(e.X, e.Y));
            int dropIndex = HitTestTab(clientPt);
            if (dropIndex >= 0 && dropIndex != dragIndex)
            {
                ReorderTab(dragIndex, dropIndex);
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled || _pages.Count == 0) return;

        bool handled = true;
        switch (e.KeyCode)
        {
            case Keys.Left:
            case Keys.Up:
                if (e.Control)
                {
                    SelectedIndex = Math.Max(0, SelectedIndex - 1);
                }
                else
                {
                    handled = false;
                }
                break;
            case Keys.Right:
            case Keys.Down:
                if (e.Control)
                {
                    SelectedIndex = Math.Min(_pages.Count - 1, SelectedIndex + 1);
                }
                else
                {
                    handled = false;
                }
                break;
            case Keys.Home:
                if (e.Control)
                    SelectedIndex = 0;
                else
                    handled = false;
                break;
            case Keys.End:
                if (e.Control)
                    SelectedIndex = _pages.Count - 1;
                else
                    handled = false;
                break;
            case Keys.W:
                if (e.Control && _showCloseButtons && SelectedIndex >= 0)
                {
                    CloseTab(SelectedIndex);
                    handled = true;
                }
                else handled = false;
                break;
            default:
                handled = false;
                break;
        }
        if (handled) e.Handled = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        var (back, tabBackNormal, tabBackHover, tabBackSelected, tabBorderNormal,
             tabBorderHover, tabBorderSelected, tabTextNormal, tabTextHover,
             tabTextSelected, closeNormal, closeHover, closePress,
             contentBack, contentBorder) = GetCurrentColors();

        // Draw tab strip
        DrawTabStrip(g, tabBackNormal, tabBackHover, tabBackSelected,
            tabBorderNormal, tabBorderHover, tabBorderSelected,
            tabTextNormal, tabTextHover, tabTextSelected,
            closeNormal, closeHover, closePress);

        // Draw content area
        DrawContentArea(g, contentBack, contentBorder);

        // Focus ring
        if (Focused)
        {
            using var focusPath = BuildInnerPath();
            DrawFocusRing(g, focusPath, ZidimiStyle.FocusRing, 2, 3, DashStyle.Dot);
        }
    }

    #endregion

    #region Layout & Hit Testing

    private void UpdateLayout()
    {
        // Force recalculation on next paint
        Invalidate();
    }

    private Rectangle GetTabStripBounds()
    {
        var client = ClientRectangle;
        int tabStripSize = _tabHeight;

        return _alignment switch
        {
            TabAlignment.Top => new Rectangle(client.Left, client.Top, client.Width, tabStripSize),
            TabAlignment.Bottom => new Rectangle(client.Left, client.Bottom - tabStripSize, client.Width, tabStripSize),
            TabAlignment.Left => new Rectangle(client.Left, client.Top, tabStripSize, client.Height),
            TabAlignment.Right => new Rectangle(client.Right - tabStripSize, client.Top, tabStripSize, client.Height),
            _ => new Rectangle(client.Left, client.Top, client.Width, tabStripSize)
        };
    }

    private Rectangle GetContentBounds()
    {
        var client = ClientRectangle;
        var tabStrip = GetTabStripBounds();

        return _alignment switch
        {
            TabAlignment.Top => new Rectangle(client.Left, tabStrip.Bottom, client.Width, client.Height - tabStrip.Height),
            TabAlignment.Bottom => new Rectangle(client.Left, client.Top, client.Width, tabStrip.Top - client.Top),
            TabAlignment.Left => new Rectangle(tabStrip.Right, client.Top, client.Width - tabStrip.Width, client.Height),
            TabAlignment.Right => new Rectangle(client.Left, client.Top, tabStrip.Left - client.Left, client.Height),
            _ => new Rectangle(client.Left, tabStrip.Bottom, client.Width, client.Height - tabStrip.Height)
        };
    }

    private Rectangle[] CalculateTabRects()
    {
        var tabStrip = GetTabStripBounds();
        var rects = new List<Rectangle>();

        int x = tabStrip.X + 4;
        int y = tabStrip.Y + (_multiline ? 4 : 0);

        for (int i = 0; i < _pages.Count; i++)
        {
            var page = _pages[i];
            if (!page.Visible) { rects.Add(Rectangle.Empty); continue; }

            Size textSize = TextRenderer.MeasureText(page.Text, Font);
            int tabWidth = _tabWidth > 0 ? _tabWidth : 
                Math.Max(80, textSize.Width + 24 + (page.Image != null ? _iconSize + _iconSpacing : 0) + (_showCloseButtons ? _closeButtonSize + 8 : 0));
            int tabHeight = _tabHeight;

            Rectangle rect;
            if (_alignment == TabAlignment.Top || _alignment == TabAlignment.Bottom)
            {
                rect = new Rectangle(x, y, tabWidth, tabHeight);
                x += tabWidth + 2;
                
                // Multiline wrapping
                if (_multiline && x + tabWidth > tabStrip.Right - 4)
                {
                    x = tabStrip.X + 4;
                    y += tabHeight + 2;
                    rect = new Rectangle(x, y, tabWidth, tabHeight);
                    x += tabWidth + 2;
                }
            }
            else // Left/Right
            {
                rect = new Rectangle(x, y, tabHeight, tabWidth); // Swapped for vertical
                y += tabHeight + 2;
            }

            rects.Add(rect);
        }

        return rects.ToArray();
    }

    private int HitTestTab(Point pt)
    {
        for (int i = 0; i < _tabRects.Length; i++)
        {
            if (_tabRects[i].Contains(pt) && _pages[i].Visible)
                return i;
        }
        return -1;
    }

    private Rectangle GetCloseButtonRect(Rectangle tabRect)
    {
        int size = _closeButtonSize;
        int padding = 4;

        if (_alignment == TabAlignment.Top || _alignment == TabAlignment.Bottom)
        {
            return new Rectangle(tabRect.Right - size - padding, tabRect.Y + (tabRect.Height - size) / 2, size, size);
        }
        else
        {
            return new Rectangle(tabRect.X + (tabRect.Width - size) / 2, tabRect.Bottom - size - padding, size, size);
        }
    }

    #endregion

    #region Page Management

    public void AddPage(ZTabPage page)
    {
        if (page == null || _pages.Contains(page)) return;

        _pages.Add(page);
        page.Parent = this;
        page.Visible = false;

        if (_selectedIndex == -1)
            SelectedIndex = 0;

        Invalidate();
    }

    public void InsertPage(int index, ZTabPage page)
    {
        if (page == null || _pages.Contains(page)) return;

        _pages.Insert(Math.Max(0, Math.Min(index, _pages.Count)), page);
        page.Parent = this;
        page.Visible = false;

        if (_selectedIndex >= index)
            _selectedIndex++;

        if (_selectedIndex == -1 && _pages.Count > 0)
            SelectedIndex = 0;

        Invalidate();
    }

    public void RemovePage(ZTabPage page)
    {
        int index = _pages.IndexOf(page);
        if (index >= 0)
        {
            CloseTab(index);
        }
    }

    public void CloseTab(int index)
    {
        if (index < 0 || index >= _pages.Count) return;

        var page = _pages[index];
        var e = new ZTabPageEventArgs(page, index, false);
        TabClosing?.Invoke(this, e);
        if (e.Cancel) return;

        // Remove from controls
        Controls.Remove(page);

        // Remove from pages
        _pages.RemoveAt(index);

        // Adjust selected index
        if (_selectedIndex >= index)
        {
            _selectedIndex = Math.Max(0, _selectedIndex - 1);
        }

        if (_pages.Count > 0 && _selectedIndex >= 0)
        {
            _pages[_selectedIndex].Visible = true;
        }
        else
        {
            _selectedIndex = -1;
        }

        TabClosed?.Invoke(this, new ZTabPageEventArgs(page, index, false));
        Invalidate();
    }

    public void ReorderTab(int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || fromIndex >= _pages.Count || toIndex < 0 || toIndex >= _pages.Count) return;

        var page = _pages[fromIndex];
        _pages.RemoveAt(fromIndex);
        _pages.Insert(toIndex, page);

        // Adjust selected index
        if (_selectedIndex == fromIndex)
            _selectedIndex = toIndex;
        else if (_selectedIndex > fromIndex && _selectedIndex <= toIndex)
            _selectedIndex--;
        else if (_selectedIndex < fromIndex && _selectedIndex >= toIndex)
            _selectedIndex++;

        TabReordered?.Invoke(this, new ZTabPageEventArgs(page, toIndex, false));
        Invalidate();
    }

    public ZTabPage? GetPage(int index) => (index >= 0 && index < _pages.Count) ? _pages[index] : null;

    public int GetPageIndex(ZTabPage page) => _pages.IndexOf(page);

    #endregion

    #region Drawing

    private void DrawTabStrip(Graphics g,
        Color tabBackNormal, Color tabBackHover, Color tabBackSelected,
        Color tabBorderNormal, Color tabBorderHover, Color tabBorderSelected,
        Color tabTextNormal, Color tabTextHover, Color tabTextSelected,
        Color closeNormal, Color closeHover, Color closePress)
    {
        _tabRects = CalculateTabRects();
        var tabStrip = GetTabStripBounds();

        // Tab strip background
        using (var brush = new SolidBrush(tabBackNormal))
            g.FillRectangle(brush, tabStrip);

        // Draw tabs
        for (int i = 0; i < _pages.Count; i++)
        {
            var rect = _tabRects[i];
            if (rect.IsEmpty) continue;

            var page = _pages[i];
            bool isSelected = i == _selectedIndex;
            bool isHovered = i == _hoveredTabIndex && !page.Enabled;
            bool isAnimating = _animatingFromIndex == i || _animatingToIndex == i;
            bool disabled = !page.Enabled;

            // Determine colors
            Color backColor, borderColor, textColor;

            if (disabled)
            {
                backColor = _tabBackDisabled;
                borderColor = _tabBorderNormal;
                textColor = _tabTextDisabled;
            }
            else if (isSelected)
            {
                backColor = tabBackSelected;
                borderColor = tabBorderSelected;
                textColor = tabTextSelected;
            }
            else if (isHovered)
            {
                backColor = tabBackHover;
                borderColor = tabBorderHover;
                textColor = tabTextHover;
            }
            else
            {
                backColor = tabBackNormal;
                borderColor = tabBorderNormal;
                textColor = tabTextNormal;
            }

            // Draw tab background
            DrawTabBackground(g, rect, backColor, borderColor, isSelected);

            // Draw icon
            float contentX = rect.X + 12;
            if (page.Image != null)
            {
                float cy = rect.Y + (rect.Height - _iconSize) / 2f;
                var iconRect = new RectangleF(contentX, cy, _iconSize, _iconSize);
                g.DrawImage(page.Image, Rectangle.Round(iconRect));
                contentX += _iconSize + _iconSpacing;
            }

            // Draw text
            float textWidth = rect.Width - (contentX - rect.X) - 12 - (_showCloseButtons ? _closeButtonSize + 8 : 0);
            var textRect = new RectangleF(contentX, rect.Y, textWidth, rect.Height);

            using (var brush = new SolidBrush(textColor))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString(page.Text, Font, brush, textRect, sf);
            }

            // Draw close button
            if (_showCloseButtons && !disabled)
            {
                var closeRect = GetCloseButtonRect(rect);
                bool isCloseHover = i == _hotCloseButtonIndex;
                
                Color closeColor = isCloseHover ? closeHover : closeNormal;
                if (isCloseHover && (MouseButtons & MouseButtons.Left) != 0)
                    closeColor = closePress;

                DrawCloseButton(g, closeRect, closeColor);
            }

            // Selection indicator (for Modern style)
            if (_style == TabStyle.Modern && isSelected)
            {
                DrawSelectionIndicator(g, rect, ZidimiStyle.Primary);
            }
        }
    }

    private void DrawTabBackground(Graphics g, Rectangle rect, Color backColor, Color borderColor, bool isSelected)
    {
        int radius = 6;
        CornerRadius cornerRadius;

        if (_alignment == TabAlignment.Top)
            cornerRadius = new CornerRadius(radius, radius, 0, 0);
        else if (_alignment == TabAlignment.Bottom)
            cornerRadius = new CornerRadius(0, 0, radius, radius);
        else if (_alignment == TabAlignment.Left)
            cornerRadius = new CornerRadius(radius, 0, 0, radius);
        else
            cornerRadius = new CornerRadius(0, radius, radius, 0);

        using var path = DrawHelper.CreateRoundedPath(rect, cornerRadius);
        using (var brush = new SolidBrush(backColor))
            g.FillPath(brush, path);

        // Border (except bottom/top edge for selected tab)
        using var pen = new Pen(borderColor, 1);
        if (isSelected)
        {
            // Draw partial border
            Point[] pts;
            if (_alignment == TabAlignment.Top)
            {
                pts = new[] { new Point(rect.Left, rect.Bottom), rect.Location, new Point(rect.Right, rect.Top), new Point(rect.Right, rect.Bottom) };
            }
            else if (_alignment == TabAlignment.Bottom)
            {
                pts = new[] { new Point(rect.Left, rect.Top), new Point(rect.Left, rect.Bottom), new Point(rect.Right, rect.Bottom), new Point(rect.Right, rect.Top) };
            }
            else if (_alignment == TabAlignment.Left)
            {
                pts = new[] { new Point(rect.Right, rect.Top), rect.Location, new Point(rect.Left, rect.Bottom), new Point(rect.Right, rect.Bottom) };
            }
            else
            {
                pts = new[] { new Point(rect.Left, rect.Top), new Point(rect.Right, rect.Top), new Point(rect.Right, rect.Bottom), new Point(rect.Left, rect.Bottom) };
            }
            g.DrawLines(pen, pts);
        }
        else
        {
            g.DrawPath(pen, path);
        }
    }

    private void DrawSelectionIndicator(Graphics g, Rectangle rect, Color color)
    {
        int thickness = 3;
        Rectangle indicatorRect;

        if (_alignment == TabAlignment.Top)
            indicatorRect = new Rectangle(rect.Left + 4, rect.Bottom - thickness, rect.Width - 8, thickness);
        else if (_alignment == TabAlignment.Bottom)
            indicatorRect = new Rectangle(rect.Left + 4, rect.Top, rect.Width - 8, thickness);
        else if (_alignment == TabAlignment.Left)
            indicatorRect = new Rectangle(rect.Right - thickness, rect.Top + 4, thickness, rect.Height - 8);
        else
            indicatorRect = new Rectangle(rect.Left, rect.Top + 4, thickness, rect.Height - 8);

        using var brush = new SolidBrush(color);
        g.FillRectangle(brush, indicatorRect);
    }

    private void DrawCloseButton(Graphics g, Rectangle rect, Color color)
    {
        float cx = rect.X + rect.Width / 2f;
        float cy = rect.Y + rect.Height / 2f;
        float size = rect.Width * 0.4f;

        using var pen = new Pen(color, 2f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        g.DrawLine(pen, cx - size, cy - size, cx + size, cy + size);
        g.DrawLine(pen, cx + size, cy - size, cx - size, cy + size);
    }

    private void DrawContentArea(Graphics g, Color contentBack, Color contentBorder)
    {
        var contentBounds = GetContentBounds();
        if (contentBounds.Width <= 0 || contentBounds.Height <= 0) return;

        // Background
        using (var path = DrawHelper.CreateRoundedPath(contentBounds, new CornerRadius(0, 0, 8, 8)))
        using (var brush = new SolidBrush(contentBack))
            g.FillPath(brush, path);

        // Border
        if (BorderThickness > 0)
        {
            using var pen = new Pen(contentBorder, BorderThickness) { Alignment = PenAlignment.Inset };
            using var path = DrawHelper.CreateRoundedPath(contentBounds, new CornerRadius(0, 0, 8, 8));
            g.DrawPath(pen, path);
        }

        // Draw selected page content
        if (_selectedIndex >= 0 && _selectedIndex < _pages.Count)
        {
            var page = _pages[_selectedIndex];
            if (page != null)
            {
                // Set page bounds and ensure it's visible
                page.Bounds = contentBounds;
                if (!page.Visible) page.Visible = true;
            }
        }

        // Hide other pages
        for (int i = 0; i < _pages.Count; i++)
        {
            if (i != _selectedIndex && _pages[i].Visible)
            {
                _pages[i].Visible = false;
            }
        }
    }

    #endregion

    #region Animation

    private void OnAnimationProgress(object? sender, EventArgs e)
    {
        _selectionProgress = (float)AnimationManager.GetProgress();
        Invalidate();
    }

    #endregion

    #region Palette Management

    private (Color back, Color tabBackNormal, Color tabBackHover, Color tabBackSelected,
        Color tabBorderNormal, Color tabBorderHover, Color tabBorderSelected,
        Color tabTextNormal, Color tabTextHover, Color tabTextSelected,
        Color closeNormal, Color closeHover, Color closePress,
        Color contentBack, Color contentBorder) GetCurrentColors()
    {
        return (_backNormal, _tabBackNormal, _tabBackHover, _tabBackSelected,
            _tabBorderNormal, _tabBorderHover, _tabBorderSelected,
            _tabTextNormal, _tabTextHover, _tabTextSelected,
            _closeButtonNormal, _closeButtonHover, _closeButtonPress,
            _contentBack, _contentBorder);
    }

    public void RefreshPalette()
    {
        if (_customColors) return;

        _backNormal = ZidimiStyle.Background;

        switch (_style)
        {
            case TabStyle.Modern:
                _tabBackNormal = Color.Transparent;
                _tabBackHover = ZidimiStyle.BackgroundHover;
                _tabBackSelected = Color.Transparent;
                _tabBackDisabled = Color.Transparent;
                _tabBorderNormal = Color.Transparent;
                _tabBorderHover = Color.Transparent;
                _tabBorderSelected = Color.Transparent;
                _tabTextNormal = ZidimiStyle.TextSecondary;
                _tabTextHover = ZidimiStyle.TextPrimary;
                _tabTextSelected = ZidimiStyle.Primary;
                _tabTextDisabled = ZidimiStyle.DisabledText;
                break;

            case TabStyle.Classic:
                _tabBackNormal = ZidimiStyle.BackgroundSecondary;
                _tabBackHover = ZidimiStyle.BackgroundHover;
                _tabBackSelected = ZidimiStyle.Background;
                _tabBackDisabled = ZidimiStyle.DisabledBackground;
                _tabBorderNormal = ZidimiStyle.Border;
                _tabBorderHover = ZidimiStyle.Primary;
                _tabBorderSelected = ZidimiStyle.Primary;
                _tabTextNormal = ZidimiStyle.TextPrimary;
                _tabTextHover = ZidimiStyle.TextPrimary;
                _tabTextSelected = ZidimiStyle.Primary;
                _tabTextDisabled = ZidimiStyle.DisabledText;
                break;

            case TabStyle.Filled:
                _tabBackNormal = ZidimiStyle.BackgroundSecondary;
                _tabBackHover = ColorHelper.Lerp(ZidimiStyle.BackgroundSecondary, ZidimiStyle.Primary, 0.1f);
                _tabBackSelected = ZidimiStyle.Primary;
                _tabBackDisabled = ZidimiStyle.DisabledBackground;
                _tabBorderNormal = Color.Transparent;
                _tabBorderHover = Color.Transparent;
                _tabBorderSelected = Color.Transparent;
                _tabTextNormal = ZidimiStyle.TextPrimary;
                _tabTextHover = ZidimiStyle.TextPrimary;
                _tabTextSelected = ZidimiStyle.TextOnPrimary;
                _tabTextDisabled = ZidimiStyle.DisabledText;
                break;

            case TabStyle.Pill:
                _tabBackNormal = ZidimiStyle.BackgroundSecondary;
                _tabBackHover = ZidimiStyle.BackgroundHover;
                _tabBackSelected = ZidimiStyle.Primary;
                _tabBackDisabled = ZidimiStyle.DisabledBackground;
                _tabBorderNormal = Color.Transparent;
                _tabBorderHover = Color.Transparent;
                _tabBorderSelected = Color.Transparent;
                _tabTextNormal = ZidimiStyle.TextPrimary;
                _tabTextHover = ZidimiStyle.TextPrimary;
                _tabTextSelected = ZidimiStyle.TextOnPrimary;
                _tabTextDisabled = ZidimiStyle.DisabledText;
                break;

            case TabStyle.Underline:
                _tabBackNormal = Color.Transparent;
                _tabBackHover = ZidimiStyle.BackgroundHover;
                _tabBackSelected = Color.Transparent;
                _tabBackDisabled = Color.Transparent;
                _tabBorderNormal = Color.Transparent;
                _tabBorderHover = Color.Transparent;
                _tabBorderSelected = Color.Transparent;
                _tabTextNormal = ZidimiStyle.TextSecondary;
                _tabTextHover = ZidimiStyle.TextPrimary;
                _tabTextSelected = ZidimiStyle.Primary;
                _tabTextDisabled = ZidimiStyle.DisabledText;
                break;
        }

        _closeButtonNormal = ZidimiStyle.TextDisabled;
        _closeButtonHover = ZidimiStyle.Error;
        _closeButtonPress = ZidimiStyle.ErrorPress;

        _contentBack = ZidimiStyle.Background;
        _contentBorder = ZidimiStyle.Border;
    }

    public void ResetColors()
    {
        _customColors = false;
        RefreshPalette();
        Invalidate();
    }

    #endregion

    #region Cleanup

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            AnimationManager.Dispose();
        }
        base.Dispose(disposing);
    }

    #endregion
}

/// <summary>
/// Tab visual styles.
/// </summary>
public enum TabStyle
{
    /// <summary>Modern style with underline indicator.</summary>
    Modern = 0,

    /// <summary>Classic style with bordered tabs.</summary>
    Classic = 1,

    /// <summary>Filled tabs with background color.</summary>
    Filled = 2,

    /// <summary>Pill/rounded tabs.</summary>
    Pill = 3,

    /// <summary>Minimal underline style.</summary>
    Underline = 4,
}

/// <summary>
/// Tab alignment options.
/// </summary>
public enum TabAlignment
{
    Top = 0,
    Bottom = 1,
    Left = 2,
    Right = 3,
}

/// <summary>
/// Represents a tab page in ZTabControl.
/// </summary>
[ToolboxItem(false)]
public class ZTabPage : WinFormsPanel
{
    private Image? _image;
    private bool _closable = true;

    public ZTabPage()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.Transparent;
        Padding = new Padding(12);
    }

    [Category("Appearance"), DefaultValue(null)]
    public Image? Image
    {
        get => _image;
        set { _image = value; if (Parent is ZTabControl tc) tc.Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool Closable
    {
        get => _closable;
        set { _closable = value; if (Parent is ZTabControl tc) tc.Invalidate(); }
    }
}

/// <summary>
/// Event arguments for tab control events.
/// </summary>
public class ZTabControlEventArgs : EventArgs
{
    public int FromIndex { get; }
    public int ToIndex { get; }
    public bool Cancel { get; set; }

    public ZTabControlEventArgs(int fromIndex, int toIndex, bool cancel)
    {
        FromIndex = fromIndex;
        ToIndex = toIndex;
        Cancel = cancel;
    }
}

/// <summary>
/// Event arguments for tab page events.
/// </summary>
public class ZTabPageEventArgs : EventArgs
{
    public ZTabPage Page { get; }
    public int Index { get; }
    public bool Cancel { get; set; }

    public ZTabPageEventArgs(ZTabPage page, int index, bool cancel)
    {
        Page = page;
        Index = index;
        Cancel = cancel;
    }
}
