using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using WinFormsSelectionMode = System.Windows.Forms.SelectionMode;
using WinFormsListBox = System.Windows.Forms.ListBox;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.ListBox;

/// <summary>
/// Modern list box control with virtualization support, item templates,
/// checkboxes, multi-selection, and theme-aware styling.
/// </summary>
[ToolboxBitmap(typeof(WinFormsListBox))]
[DefaultEvent("SelectedIndexChanged")]
[DesignerCategory("Code")]
public class ZListBox : ZControl
{
    #region Fields

    private readonly List<ZListBoxItem> _items = new();
    private readonly List<int> _selectedIndices = new();
    private WinFormsSelectionMode _selectionMode = WinFormsSelectionMode.One;
    private bool _showCheckboxes = false;
    private int _itemHeight = 36;
    private bool _useVirtualization = true;
    private ContentAlignment _textAlign = ContentAlignment.MiddleLeft;
    private int _iconSize = 20;
    private int _iconSpacing = 10;
    private int _checkboxSize = 18;
    private int _checkboxSpacing = 8;
    private bool _multiColumn = false;
    private int _columnWidth = 0;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _backNormal;
    private Color _borderNormal, _borderHover, _borderFocus;
    private Color _itemBackNormal, _itemBackHover, _itemBackSelected, _itemBackSelectedHover;
    private Color _itemTextNormal, _itemTextHover, _itemTextSelected, _itemTextDisabled;
    private Color _checkboxBorderNormal, _checkboxBorderHover, _checkboxBackChecked, _checkboxCheckColor;

    // Animation
    private int _hoveredIndex = -1;
    private float _selectionProgress = 0f;

    // Scroll
    private int _topIndex = 0;
    private VScrollBar? _vScrollBar;
    private HScrollBar? _hScrollBar;

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    [Category("Action")] public event EventHandler? SelectedIndexChanged;
    [Category("Action")] public event EventHandler? SelectedValueChanged;
    [Category("Action")] public event EventHandler<ZListBoxItemEventArgs>? ItemCheckChanged;
    [Category("Action")] public event EventHandler<ZListBoxItemEventArgs>? ItemDoubleClick;
    [Category("Action")] public event EventHandler<DrawItemEventArgs>? DrawItem;

    #endregion

    #region Constructor

    public ZListBox()
    {
        Size = new Size(200, 200);
        MinimumSize = new Size(50, 50);
        TabStop = true;

        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        Padding = new Padding(2);
        BorderThickness = 1;
        CornerRadius = new CornerRadius(6);

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.15;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();

        SetupScrollBars();
        RefreshPalette();
    }

    #endregion

    #region Properties - Data

    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ZListBoxItem> Items => _items;

    [Category("Appearance"), DefaultValue(-1), Browsable(false)]
    public int SelectedIndex
    {
        get => _selectedIndices.Count > 0 ? _selectedIndices[0] : -1;
        set
        {
            ClearSelectionInternal();
            if (value >= 0 && value < _items.Count)
            {
                _selectedIndices.Add(value);
                EnsureVisible(value);
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                SelectedValueChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
            }
        }
    }

    [Category("Appearance"), Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ZListBoxItem? SelectedItem
    {
        get => SelectedIndex >= 0 ? _items[SelectedIndex] : null;
        set
        {
            int index = _items.IndexOf(value);
            SelectedIndex = index;
        }
    }

    [Category("Appearance"), Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<int> SelectedIndices => _selectedIndices.AsReadOnly().ToList();

    [Category("Appearance"), Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<ZListBoxItem> SelectedItems
    {
        get => _selectedIndices.Where(i => i >= 0 && i < _items.Count).Select(i => _items[i]).ToList();
    }

    [Category("Behavior"), DefaultValue(WinFormsSelectionMode.One)]
    public WinFormsSelectionMode SelectionMode
    {
        get => _selectionMode;
        set { _selectionMode = value; ClearSelectionInternal(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(false)]
    public bool ShowCheckboxes
    {
        get => _showCheckboxes;
        set { _showCheckboxes = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(36)]
    public int ItemHeight
    {
        get => _itemHeight;
        set { _itemHeight = Math.Max(20, value); UpdateScrollBar(); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool UseVirtualization
    {
        get => _useVirtualization;
        set { _useVirtualization = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(ContentAlignment.MiddleLeft)]
    public ContentAlignment TextAlign
    {
        get => _textAlign;
        set { if (_textAlign == value) return; _textAlign = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(20)]
    public int IconSize
    {
        get => _iconSize;
        set { _iconSize = Math.Max(0, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(10)]
    public int IconSpacing
    {
        get => _iconSpacing;
        set { _iconSpacing = Math.Max(0, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(18)]
    public int CheckboxSize
    {
        get => _checkboxSize;
        set { _checkboxSize = Math.Max(14, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(8)]
    public int CheckboxSpacing
    {
        get => _checkboxSpacing;
        set { _checkboxSpacing = Math.Max(0, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(false)]
    public bool MultiColumn
    {
        get => _multiColumn;
        set { _multiColumn = value; UpdateScrollBar(); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(0)]
    public int ColumnWidth
    {
        get => _columnWidth;
        set { _columnWidth = Math.Max(0, value); UpdateScrollBar(); Invalidate(); }
    }

    [Category("Appearance")]
    [AllowNull]
    public override Font Font
    {
        get => base.Font;
        set { base.Font = value; Invalidate(); }
    }

    #endregion

    #region Properties - Custom Colors

    [Category("Colors")] public Color BackNormalColor { get => _backNormal; set { _backNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderNormalColor { get => _borderNormal; set { _borderNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderHoverColor { get => _borderHover; set { _borderHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderFocusColor { get => _borderFocus; set { _borderFocus = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color ItemBackNormalColor { get => _itemBackNormal; set { _itemBackNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemBackHoverColor { get => _itemBackHover; set { _itemBackHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemBackSelectedColor { get => _itemBackSelected; set { _itemBackSelected = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemBackSelectedHoverColor { get => _itemBackSelectedHover; set { _itemBackSelectedHover = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color ItemTextNormalColor { get => _itemTextNormal; set { _itemTextNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemTextHoverColor { get => _itemTextHover; set { _itemTextHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemTextSelectedColor { get => _itemTextSelected; set { _itemTextSelected = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemTextDisabledColor { get => _itemTextDisabled; set { _itemTextDisabled = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color CheckboxBorderNormalColor { get => _checkboxBorderNormal; set { _checkboxBorderNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color CheckboxBorderHoverColor { get => _checkboxBorderHover; set { _checkboxBorderHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color CheckboxBackCheckedColor { get => _checkboxBackChecked; set { _checkboxBackChecked = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color CheckboxCheckColor { get => _checkboxCheckColor; set { _checkboxCheckColor = value; _customColors = true; Invalidate(); } }

    #endregion

    #region Properties - Animation

    [Category("Behavior"), DefaultValue(AnimationMode.ColorTransition)]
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
        UpdateScrollBar();
    }

    protected override void OnRefreshTheme()
    {
        if (!_customColors) RefreshPalette();
    }

    protected override void OnThemeChanged(ThemeChangedEventArgs e)
    {
        if (!_customColors) RefreshPalette();
    }

    private void SetupScrollBars()
    {
        _vScrollBar = new VScrollBar
        {
            Visible = false,
            SmallChange = 1,
            LargeChange = 10
        };
        _vScrollBar.Scroll += (_, e) => { _topIndex = e.NewValue; Invalidate(); };

        _hScrollBar = new HScrollBar
        {
            Visible = false,
            SmallChange = 20,
            LargeChange = 100
        };
        _hScrollBar.Scroll += (_, e) => Invalidate();

        Controls.Add(_vScrollBar);
        Controls.Add(_hScrollBar);
    }

    private void UpdateScrollBar()
    {
        if (_vScrollBar == null || _hScrollBar == null) return;

        int clientH = ClientRectangle.Height;
        int totalH = _items.Count * _itemHeight;

        _vScrollBar.Visible = totalH > clientH;
        if (_vScrollBar.Visible)
        {
            _vScrollBar.Maximum = Math.Max(0, _items.Count - 1);
            _vScrollBar.LargeChange = Math.Max(1, clientH / _itemHeight);
            _vScrollBar.Bounds = new Rectangle(ClientRectangle.Right - 16, ClientRectangle.Top, 16, clientH);
        }

        // Horizontal scroll for multi-column
        if (_multiColumn && _columnWidth > 0)
        {
            int cols = Math.Max(1, ClientRectangle.Width / _columnWidth);
            int rows = (int)Math.Ceiling((double)_items.Count / cols);
            int totalW = cols * _columnWidth;
            _hScrollBar.Visible = totalW > ClientRectangle.Width;
            if (_hScrollBar.Visible)
            {
                _hScrollBar.Maximum = totalW - ClientRectangle.Width;
                _hScrollBar.Bounds = new Rectangle(ClientRectangle.Left, ClientRectangle.Bottom - 16, ClientRectangle.Width, 16);
            }
        }
        else
        {
            _hScrollBar.Visible = false;
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScrollBar();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            Focus();
            int index = IndexFromPoint(e.Location);
            if (index >= 0)
            {
                HandleItemClick(index, e, Control.ModifierKeys);
            }
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (Enabled)
        {
            int index = IndexFromPoint(e.Location);
            if (index >= 0)
            {
                ItemDoubleClick?.Invoke(this, new ZListBoxItemEventArgs(_items[index], index));
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int index = IndexFromPoint(e.Location);
        if (index != _hoveredIndex)
        {
            _hoveredIndex = index;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoveredIndex = -1;
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_vScrollBar != null && _vScrollBar.Visible)
        {
            int newValue = _vScrollBar.Value - (e.Delta > 0 ? _vScrollBar.SmallChange : -_vScrollBar.SmallChange);
            _vScrollBar.Value = Math.Max(_vScrollBar.Minimum, Math.Min(_vScrollBar.Maximum, newValue));
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled || _items.Count == 0) return;

        bool handled = true;
        int current = SelectedIndex;

        switch (e.KeyCode)
        {
            case Keys.Up:
                current = Math.Max(0, current - 1);
                break;
            case Keys.Down:
                current = Math.Min(_items.Count - 1, current + 1);
                break;
            case Keys.Home:
                current = 0;
                break;
            case Keys.End:
                current = _items.Count - 1;
                break;
            case Keys.PageUp:
                current = Math.Max(0, current - (_vScrollBar?.LargeChange ?? 10));
                break;
            case Keys.PageDown:
                current = Math.Min(_items.Count - 1, current + (_vScrollBar?.LargeChange ?? 10));
                break;
            case Keys.Space:
                if (_showCheckboxes && current >= 0)
                {
                    ToggleItemCheck(current);
                }
                handled = false;
                break;
            case Keys.Enter:
                if (_selectionMode != SelectionMode.None)
                {
                    // Already handled by click
                }
                handled = false;
                break;
            case Keys.A:
                if (e.Control && _selectionMode == SelectionMode.MultiExtended)
                {
                    SelectAll();
                    handled = true;
                }
                else handled = false;
                break;
            default:
                handled = false;
                break;
        }

        if (handled)
        {
            e.Handled = true;
            SetSelection(current, e.Shift, e.Control);
            EnsureVisible(current);
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        var (back, border) = GetCurrentColors();

        RectangleF bounds = new RectangleF(ClientRectangle.X, ClientRectangle.Y, ClientRectangle.Width, ClientRectangle.Height);

        // ===== Off-screen bitmap for pixel-perfect rendering =====
        int bmpW = Math.Max(1, (int)Math.Ceiling(bounds.Width));
        int bmpH = Math.Max(1, (int)Math.Ceiling(bounds.Height));
        int bmpX = (int)bounds.X, bmpY = (int)bounds.Y;

        using (Bitmap bmp = new Bitmap(bmpW, bmpH, PixelFormat.Format32bppArgb))
        {
            using (Graphics bg = Graphics.FromImage(bmp))
            {
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                bg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                bg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                bg.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                bg.CompositingQuality = CompositingQuality.HighQuality;

                bg.TranslateTransform(-bmpX, -bmpY);

                // Background
                using (var path = BuildInnerPath())
                using (var brush = new SolidBrush(back))
                    bg.FillPath(brush, path);

                // Border
                using (var pen = new Pen(border, BorderThickness) { Alignment = PenAlignment.Inset })
                using (var path = BuildInnerPath())
                    bg.DrawPath(pen, path);

                // Draw visible items
                DrawItems(bg);
            }

            DrawHelper.ApplyPixelPerfectCopy(g);
            g.DrawImage(bmp, new Rectangle(bmpX, bmpY, bmpW, bmpH), new Rectangle(0, 0, bmpW, bmpH), GraphicsUnit.Pixel);
        }

        // Focus ring
        if (Focused)
        {
            using var focusPath = BuildInnerPath();
            DrawFocusRing(g, focusPath, ZidimiStyle.FocusRing, 2, 3, DashStyle.Dot);
        }
    }

    #endregion

    #region Item Management

    private int IndexFromPoint(Point pt)
    {
        if (_multiColumn && _columnWidth > 0)
        {
            // Multi-column layout
            int col = (pt.X + (_hScrollBar?.Value ?? 0)) / _columnWidth;
            int row = (pt.Y + _topIndex * _itemHeight) / _itemHeight;
            int cols = Math.Max(1, ClientRectangle.Width / _columnWidth);
            int index = row * cols + col;
            return (index >= 0 && index < _items.Count) ? index : -1;
        }
        else
        {
            // Single column
            int row = (pt.Y + _topIndex * _itemHeight) / _itemHeight;
            return (row >= 0 && row < _items.Count) ? row : -1;
        }
    }

    private Rectangle GetItemBounds(int index)
    {
        if (_multiColumn && _columnWidth > 0)
        {
            int cols = Math.Max(1, ClientRectangle.Width / _columnWidth);
            int row = index / cols;
            int col = index % cols;
            return new Rectangle(
                col * _columnWidth - (_hScrollBar?.Value ?? 0),
                row * _itemHeight - _topIndex * _itemHeight,
                _columnWidth,
                _itemHeight);
        }
        else
        {
            return new Rectangle(
                ClientRectangle.Left,
                index * _itemHeight - _topIndex * _itemHeight,
                ClientRectangle.Width,
                _itemHeight);
        }
    }

    private void DrawItems(Graphics g)
    {
        if (_items.Count == 0) return;

        int firstVisible = _topIndex;
        int lastVisible = Math.Min(_items.Count - 1, _topIndex + ClientRectangle.Height / _itemHeight + 1);

        if (_useVirtualization)
        {
            // Only draw visible items
            for (int i = firstVisible; i <= lastVisible; i++)
                RenderItem(g, i);
        }
        else
        {
            // Draw all items
            for (int i = 0; i < _items.Count; i++)
                RenderItem(g, i);
        }
    }

    private void RenderItem(Graphics g, int index)
    {
        if (index < 0 || index >= _items.Count) return;

        var item = _items[index];
        var bounds = GetItemBounds(index);
        
        if (bounds.Bottom < ClientRectangle.Top || bounds.Top > ClientRectangle.Bottom)
            return; // Not visible

        // Clip to client area
        var oldClip = g.Clip;
        g.SetClip(ClientRectangle);

        bool isSelected = _selectedIndices.Contains(index);
        bool isHovered = index == _hoveredIndex;
        bool isDisabled = !item.Enabled || !Enabled;

        // Custom draw event
        if (DrawItem != null)
        {
            var e = new DrawItemEventArgs(g, Font, bounds, index,
                isSelected ? DrawItemState.Selected : DrawItemState.None,
                isDisabled ? _itemTextDisabled : (isSelected ? _itemTextSelected : (isHovered ? _itemTextHover : _itemTextNormal)),
                _itemBackNormal);
            DrawItem(this, e);
            g.SetClip(oldClip, CombineMode.Replace);
            return;
        }

        // Default drawing
        Color backColor;
        Color textColor;

        if (isDisabled)
        {
            backColor = _itemBackNormal;
            textColor = _itemTextDisabled;
        }
        else if (isSelected && isHovered)
        {
            backColor = _itemBackSelectedHover;
            textColor = _itemTextSelected;
        }
        else if (isSelected)
        {
            backColor = _itemBackSelected;
            textColor = _itemTextSelected;
        }
        else if (isHovered)
        {
            backColor = _itemBackHover;
            textColor = _itemTextHover;
        }
        else
        {
            backColor = _itemBackNormal;
            textColor = _itemTextNormal;
        }

        // Background
        using (var brush = new SolidBrush(backColor))
            g.FillRectangle(brush, bounds);

        // Content area
        RectangleF contentRect = bounds;
        contentRect.Inflate(-12, -4);

        float x = contentRect.X;

        // Checkbox
        if (_showCheckboxes)
        {
            float cy = bounds.Y + (bounds.Height - _checkboxSize) / 2f;
            var checkRect = new RectangleF(x, cy, _checkboxSize, _checkboxSize);
            DrawCheckbox(g, checkRect, item.Checked, isHovered && !isDisabled, isDisabled);
            x += _checkboxSize + _checkboxSpacing;
        }

        // Icon
        if (item.Image != null)
        {
            float cy = bounds.Y + (bounds.Height - _iconSize) / 2f;
            var iconRect = new RectangleF(x, cy, _iconSize, _iconSize);
            
            if (item.Image is Bitmap bmp)
            {
                g.DrawImage(bmp, Rectangle.Round(iconRect));
            }
            else
            {
                g.DrawImage(item.Image, Rectangle.Round(iconRect));
            }

            x += _iconSize + _iconSpacing;
        }

        // Text
        RectangleF textRect = new RectangleF(x, contentRect.Y, bounds.Right - x - 12, contentRect.Height);
        if (!string.IsNullOrEmpty(item.Text))
        {
            using var brush = new SolidBrush(textColor);
            using var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
            TextHelper.SetStringAlign(sf, _textAlign);
            g.DrawString(item.Text, Font, brush, textRect, sf);
        }

        g.SetClip(oldClip, CombineMode.Replace);
    }

    private void DrawCheckbox(Graphics g, RectangleF rect, bool checkedState, bool hovered, bool disabled)
    {
        float radius = 3f;
        using var path = DrawHelper.CreateRoundedPath(rect, new CornerRadius((int)radius));

        // Background
        Color backColor;
        Color borderColor;

        if (disabled)
        {
            backColor = ZidimiStyle.DisabledBackground;
            borderColor = ZidimiStyle.DisabledBorder;
        }
        else if (checkedState)
        {
            backColor = _checkboxBackChecked;
            borderColor = _checkboxBackChecked;
        }
        else
        {
            backColor = ZidimiStyle.Background;
            borderColor = hovered ? _checkboxBorderHover : _checkboxBorderNormal;
        }

        using (var brush = new SolidBrush(backColor))
            g.FillPath(brush, path);

        using (var pen = new Pen(borderColor, 2))
            g.DrawPath(pen, path);

        // Check mark
        if (checkedState && !disabled)
        {
            using var checkPen = new Pen(_checkboxCheckColor, 2.5f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            float cx = rect.X + rect.Width / 2f;
            float cy = rect.Y + rect.Height / 2f;
            float s = rect.Width * 0.25f;

            g.DrawLine(checkPen, cx - s * 1.2f, cy, cx - s * 0.2f, cy + s);
            g.DrawLine(checkPen, cx - s * 0.2f, cy + s, cx + s * 1.2f, cy - s);
        }
    }

    private void HandleItemClick(int index, MouseEventArgs e, Keys modifiers)
    {
        var item = _items[index];

        if (_showCheckboxes)
        {
            // Check if clicked on checkbox area
            var bounds = GetItemBounds(index);
            float checkboxX = bounds.X + 12;
            float checkboxY = bounds.Y + (bounds.Height - _checkboxSize) / 2f;
            var checkRect = new RectangleF(checkboxX, checkboxY, _checkboxSize, _checkboxSize);
            
            if (checkRect.Contains(e.Location))
            {
                ToggleItemCheck(index);
                return;
            }
        }

        if (_selectionMode == SelectionMode.None) return;

        bool shift = (modifiers & Keys.Shift) != 0;
        bool ctrl = (modifiers & Keys.Control) != 0;

        SetSelection(index, shift, ctrl);
        EnsureVisible(index);
    }

    private void SetSelection(int index, bool shift, bool ctrl)
    {
        if (index < 0 || index >= _items.Count) return;

        if (_selectionMode == SelectionMode.One)
        {
            _selectedIndices.Clear();
            _selectedIndices.Add(index);
        }
        else if (_selectionMode == SelectionMode.MultiSimple)
        {
            if (_selectedIndices.Contains(index))
                _selectedIndices.Remove(index);
            else
                _selectedIndices.Add(index);
        }
        else if (_selectionMode == SelectionMode.MultiExtended)
        {
            if (ctrl)
            {
                if (_selectedIndices.Contains(index))
                    _selectedIndices.Remove(index);
                else
                    _selectedIndices.Add(index);
            }
            else if (shift && _selectedIndices.Count > 0)
            {
                int start = _selectedIndices[0];
                int end = index;
                if (start > end) (start, end) = (end, start);
                
                _selectedIndices.Clear();
                for (int i = start; i <= end; i++)
                    _selectedIndices.Add(i);
            }
            else
            {
                _selectedIndices.Clear();
                _selectedIndices.Add(index);
            }
        }

        _selectedIndices.Sort();
        SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        SelectedValueChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    private void ToggleItemCheck(int index)
    {
        if (index < 0 || index >= _items.Count) return;

        var item = _items[index];
        item.Checked = !item.Checked;
        ItemCheckChanged?.Invoke(this, new ZListBoxItemEventArgs(item, index));
        Invalidate();
    }

    private void ClearSelectionInternal()
    {
        _selectedIndices.Clear();
    }

    private void EnsureVisible(int index)
    {
        if (index < 0 || index >= _items.Count) return;

        int top = _topIndex;
        int bottom = top + ClientRectangle.Height / _itemHeight;

        if (index < top)
            _topIndex = index;
        else if (index >= bottom)
            _topIndex = index - ClientRectangle.Height / _itemHeight + 1;

        _topIndex = Math.Max(0, Math.Min(_topIndex, Math.Max(0, _items.Count - ClientRectangle.Height / _itemHeight - 1)));

        if (_vScrollBar != null)
            _vScrollBar.Value = _topIndex;

        Invalidate();
    }

    #endregion

    #region Public Methods

    public void AddItem(ZListBoxItem item)
    {
        if (item == null) return;
        _items.Add(item);
        UpdateScrollBar();
        Invalidate();
    }

    public void AddItems(IEnumerable<ZListBoxItem> items)
    {
        foreach (var item in items)
            AddItem(item);
    }

    public void InsertItem(int index, ZListBoxItem item)
    {
        if (item == null) return;
        _items.Insert(Net48Polyfills.Clamp(index, 0, _items.Count), item);
        UpdateScrollBar();
        Invalidate();
    }

    public void RemoveItem(ZListBoxItem item)
    {
        int index = _items.IndexOf(item);
        if (index >= 0)
        {
            _items.Remove(item);
            if (_selectedIndices.Contains(index))
                _selectedIndices.Remove(index);
            // Adjust selected indices
            for (int i = 0; i < _selectedIndices.Count; i++)
            {
                if (_selectedIndices[i] > index)
                    _selectedIndices[i]--;
            }
            UpdateScrollBar();
            Invalidate();
        }
    }

    public void RemoveAt(int index)
    {
        if (index >= 0 && index < _items.Count)
        {
            _items.RemoveAt(index);
            if (_selectedIndices.Contains(index))
                _selectedIndices.Remove(index);
            for (int i = 0; i < _selectedIndices.Count; i++)
            {
                if (_selectedIndices[i] > index)
                    _selectedIndices[i]--;
            }
            UpdateScrollBar();
            Invalidate();
        }
    }

    public void ClearItems()
    {
        _items.Clear();
        _selectedIndices.Clear();
        _topIndex = 0;
        UpdateScrollBar();
        Invalidate();
    }

    public void SelectAll()
    {
        if (_selectionMode == SelectionMode.MultiSimple || _selectionMode == SelectionMode.MultiExtended)
        {
            _selectedIndices.Clear();
            for (int i = 0; i < _items.Count; i++)
                _selectedIndices.Add(i);
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            SelectedValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    public void ClearSelection()
    {
        _selectedIndices.Clear();
        SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        SelectedValueChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    public int IndexOf(ZListBoxItem item) => _items.IndexOf(item);

    public ZListBoxItem? GetItemAt(int index) => (index >= 0 && index < _items.Count) ? _items[index] : null;

    #endregion

    #region Palette Management

    private (Color back, Color border) GetCurrentColors()
    {
        var state = GetVisualState();
        return state switch
        {
            ControlVisualState.Hover => (_backNormal, _borderHover),
            ControlVisualState.Focused => (_backNormal, _borderFocus),
            ControlVisualState.Disabled => (ZidimiStyle.DisabledBackground, ZidimiStyle.DisabledBorder),
            _ => (_backNormal, _borderNormal)
        };
    }

    public void RefreshPalette()
    {
        if (_customColors) return;

        _backNormal = ZidimiStyle.Background;
        _borderNormal = ZidimiStyle.Border;
        _borderHover = ZidimiStyle.Primary;
        _borderFocus = ZidimiStyle.FocusRing;

        _itemBackNormal = ZidimiStyle.Background;
        _itemBackHover = ZidimiStyle.BackgroundHover;
        _itemBackSelected = ZidimiStyle.Primary;
        _itemBackSelectedHover = ColorHelper.Lerp(ZidimiStyle.Primary, ZidimiStyle.PrimaryHover, 0.5f);
        _itemTextNormal = ZidimiStyle.TextPrimary;
        _itemTextHover = ZidimiStyle.TextPrimary;
        _itemTextSelected = ZidimiStyle.TextOnPrimary;
        _itemTextDisabled = ZidimiStyle.DisabledText;

        _checkboxBorderNormal = ZidimiStyle.Border;
        _checkboxBorderHover = ZidimiStyle.Primary;
        _checkboxBackChecked = ZidimiStyle.Primary;
        _checkboxCheckColor = ZidimiStyle.TextOnPrimary;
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
            _vScrollBar?.Dispose();
            _hScrollBar?.Dispose();
            AnimationManager.Dispose();
        }
        base.Dispose(disposing);
    }

    #endregion
}

/// <summary>
/// Represents an item in a ZListBox.
/// </summary>
public class ZListBoxItem
{
    public string Text { get; set; } = "";
    public Image? Image { get; set; }
    public object? Tag { get; set; }
    public bool Enabled { get; set; } = true;
    public bool Checked { get; set; } = false;

    public ZListBoxItem() { }
    public ZListBoxItem(string text) => Text = text;
    public ZListBoxItem(string text, Image? image) { Text = text; Image = image; }
    public ZListBoxItem(string text, object? tag) { Text = text; Tag = tag; }
    public ZListBoxItem(string text, bool checkedState) { Text = text; Checked = checkedState; }

    public override string ToString() => Text;
}

/// <summary>
/// Event arguments for item events.
/// </summary>
public class ZListBoxItemEventArgs : EventArgs
{
    public ZListBoxItem Item { get; }
    public int Index { get; }

    public ZListBoxItemEventArgs(ZListBoxItem item, int index)
    {
        Item = item;
        Index = index;
    }
}
