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
using WinFormsComboBox = System.Windows.Forms.ComboBox;
using WinFormsListBox = System.Windows.Forms.ListBox;
using WinFormsPanel = System.Windows.Forms.Panel;
using WinFormsTextBox = System.Windows.Forms.TextBox;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.ComboBox;

/// <summary>
/// Modern combo box control with dropdown, search/filter support, multiple selection,
/// and theme-aware styling with smooth animations.
/// </summary>
[ToolboxBitmap(typeof(WinFormsComboBox))]
[DefaultEvent("SelectedIndexChanged")]
[DesignerCategory("Code")]
public class ZComboBox : ZControl
{
    #region Fields

    private readonly List<ZComboBoxItem> _items = new();
    private readonly List<ZComboBoxItem> _filteredItems = new();
    private int _selectedIndex = -1;
    private ComboBoxStyle _style = ComboBoxStyle.DropDownList;
    private bool _showSearch = false;
    private int _maxDropDownItems = 10;
    private int _dropDownWidth = 0; // 0 = auto
    private int _itemHeight = 32;
    private ContentAlignment _textAlign = ContentAlignment.MiddleLeft;
    private int _iconSize = 18;
    private int _iconSpacing = 8;
    private string _placeholderText = "";
    private bool _allowCustomText = false;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _backNormal, _backHover, _backPress;
    private Color _borderNormal, _borderHover, _borderPress;
    private Color _textNormal, _textHover, _textPress, _textDisabled;
    private Color _placeholderColor;
    private Color _dropDownBack, _dropDownBorder;
    private Color _itemBackNormal, _itemBackHover, _itemBackSelected;
    private Color _itemTextNormal, _itemTextHover, _itemTextSelected;
    private Color _searchBack, _searchBorder, _searchTextColor, _searchPlaceholderColor;

    // Animation
    private float _dropDownProgress = 0f;
    private bool _isDropDownOpen = false;
    private Rectangle _dropDownBounds = Rectangle.Empty;
    private Form? _dropDownForm;
    private WinFormsListBox? _dropDownListBox;
    private WinFormsTextBox? _searchBox;

    // Search/Filter
    private string _searchText = "";
    private bool _isFiltering = false;

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    /// <summary>
    /// Occurs when the <see cref="SelectedIndex"/> property changes.
    /// </summary>
    [Category("Action")]
    public event EventHandler? SelectedIndexChanged;

    /// <summary>
    /// Occurs when the <see cref="SelectedItem"/> property changes.
    /// </summary>
    [Category("Action")]
    public event EventHandler? SelectedItemChanged;

    /// <summary>
    /// Occurs when the <see cref="Text"/> property changes (when AllowCustomText is true).
    /// </summary>
    [Category("Action")]
    public event EventHandler? TextChanged;

    /// <summary>
    /// Occurs when the drop-down portion is shown.
    /// </summary>
    [Category("Action")]
    public event EventHandler? DropDown;

    /// <summary>
    /// Occurs when the drop-down portion is closed.
    /// </summary>
    [Category("Action")]
    public event EventHandler? DropDownClosed;

    /// <summary>
    /// Occurs when an item is selected from the drop-down.
    /// </summary>
    [Category("Action")]
    public event EventHandler<ZComboBoxItemEventArgs>? ItemSelected;

    #endregion

    #region Constructor

    public ZComboBox()
    {
        Size = new Size(200, 36);
        MinimumSize = new Size(60, 28);
        Cursor = Cursors.Hand;
        TabStop = true;

        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        Padding = new Padding(12, 0, 36, 0);

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.2;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();

        RefreshPalette();
    }

    #endregion

    #region Properties - Data

    /// <summary>
    /// Gets the collection of items in the combo box.
    /// </summary>
    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ZComboBoxItem> Items => _items;

    /// <summary>
    /// Gets the filtered collection of items (when search is active).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<ZComboBoxItem> FilteredItems => _filteredItems.AsReadOnly();

    /// <summary>
    /// Gets or sets the index of the selected item.
    /// </summary>
    [Category("Appearance"), DefaultValue(-1), Browsable(false)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_selectedIndex == value) return;
            if (value < -1 || value >= _items.Count) return;

            _selectedIndex = value;
            UpdateTextFromSelection();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            SelectedItemChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the selected item.
    /// </summary>
    [Category("Appearance"), Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ZComboBoxItem? SelectedItem
    {
        get => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;
        set
        {
            int index = _items.IndexOf(value);
            SelectedIndex = index;
        }
    }

    /// <summary>
    /// Gets or sets the text of the selected item.
    /// </summary>
    [Category("Appearance"), DefaultValue(""), Browsable(false), Bindable(true)]
    public override string Text
    {
        get => base.Text;
        set
        {
            if (base.Text == value) return;
            base.Text = value ?? "";
            TextChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    #endregion

    #region Properties - Style & Layout

    [Category("Appearance"), DefaultValue(ComboBoxStyle.DropDownList)]
    public ComboBoxStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; UpdateControlStyle(); Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ShowSearch
    {
        get => _showSearch;
        set { _showSearch = value; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(10)]
    public int MaxDropDownItems
    {
        get => _maxDropDownItems;
        set { _maxDropDownItems = Math.Max(1, value); }
    }

    [Category("Layout"), DefaultValue(0)]
    public int DropDownWidth
    {
        get => _dropDownWidth;
        set { _dropDownWidth = Math.Max(0, value); }
    }

    [Category("Layout"), DefaultValue(32)]
    public int ItemHeight
    {
        get => _itemHeight;
        set { _itemHeight = Math.Max(20, value); }
    }

    [Category("Layout"), DefaultValue(ContentAlignment.MiddleLeft)]
    public ContentAlignment TextAlign
    {
        get => _textAlign;
        set { if (_textAlign == value) return; _textAlign = value; Invalidate(); }
    }

    [Category("Layout"), DefaultValue(18)]
    public int IconSize
    {
        get => _iconSize;
        set { _iconSize = Math.Max(0, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(8)]
    public int IconSpacing
    {
        get => _iconSpacing;
        set { _iconSpacing = Math.Max(0, value); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue("")]
    public string PlaceholderText
    {
        get => _placeholderText;
        set { _placeholderText = value ?? ""; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool AllowCustomText
    {
        get => _allowCustomText;
        set { _allowCustomText = value; UpdateControlStyle(); }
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
    [Category("Colors")] public Color BackHoverColor { get => _backHover; set { _backHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BackPressColor { get => _backPress; set { _backPress = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color BorderNormalColor { get => _borderNormal; set { _borderNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderHoverColor { get => _borderHover; set { _borderHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color BorderPressColor { get => _borderPress; set { _borderPress = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color TextNormalColor { get => _textNormal; set { _textNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TextHoverColor { get => _textHover; set { _textHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TextPressColor { get => _textPress; set { _textPress = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color TextDisabledColor { get => _textDisabled; set { _textDisabled = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color PlaceholderColor { get => _placeholderColor; set { _placeholderColor = value; _customColors = true; Invalidate(); } }

    [Category("Colors")] public Color DropDownBackColor { get => _dropDownBack; set { _dropDownBack = value; _customColors = true; } }
    [Category("Colors")] public Color DropDownBorderColor { get => _dropDownBorder; set { _dropDownBorder = value; _customColors = true; } }

    [Category("Colors")] public Color ItemBackNormalColor { get => _itemBackNormal; set { _itemBackNormal = value; _customColors = true; } }
    [Category("Colors")] public Color ItemBackHoverColor { get => _itemBackHover; set { _itemBackHover = value; _customColors = true; } }
    [Category("Colors")] public Color ItemBackSelectedColor { get => _itemBackSelected; set { _itemBackSelected = value; _customColors = true; } }

    [Category("Colors")] public Color ItemTextNormalColor { get => _itemTextNormal; set { _itemTextNormal = value; _customColors = true; } }
    [Category("Colors")] public Color ItemTextHoverColor { get => _itemTextHover; set { _itemTextHover = value; _customColors = true; } }
    [Category("Colors")] public Color ItemTextSelectedColor { get => _itemTextSelected; set { _itemTextSelected = value; _customColors = true; } }

    [Category("Colors")] public Color SearchBackColor { get => _searchBack; set { _searchBack = value; _customColors = true; } }
    [Category("Colors")] public Color SearchBorderColor { get => _searchBorder; set { _searchBorder = value; _customColors = true; } }
    [Category("Colors")] public Color SearchTextColor { get => _searchTextColor; set { _searchTextColor = value; _customColors = true; } }
    [Category("Colors")] public Color SearchPlaceholderColor { get => _searchPlaceholderColor; set { _searchPlaceholderColor = value; _customColors = true; } }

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
    }

    protected override void OnRefreshTheme()
    {
        if (!_customColors) RefreshPalette();
    }

    protected override void OnThemeChanged(ThemeChangedEventArgs e)
    {
        if (!_customColors) RefreshPalette();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            // Check if clicked on dropdown arrow area
            var arrowRect = GetArrowRect();
            if (arrowRect.Contains(e.Location) || _style == ComboBoxStyle.Simple)
            {
                ToggleDropDown();
            }
            else if (_style == ComboBoxStyle.DropDown && _allowCustomText)
            {
                Focus();
            }
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade) AnimationManager.StartAnimation(AnimationDirection.In);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade) AnimationManager.StartAnimation(AnimationDirection.Out);
        if (!_isDropDownOpen)
            _dropDownProgress = 0f;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled) return;

        switch (e.KeyCode)
        {
            case Keys.Down:
                if (e.Alt || _isDropDownOpen)
                {
                    e.Handled = true;
                    if (!_isDropDownOpen) ShowDropDown();
                    else SelectNextItem();
                }
                break;
            case Keys.Up:
                if (e.Alt || _isDropDownOpen)
                {
                    e.Handled = true;
                    if (_isDropDownOpen) SelectPreviousItem();
                }
                break;
            case Keys.Enter:
                if (_isDropDownOpen)
                {
                    e.Handled = true;
                    ConfirmSelection();
                }
                else if (_style == ComboBoxStyle.DropDown && _allowCustomText)
                {
                    // Allow text input
                }
                break;
            case Keys.Escape:
                if (_isDropDownOpen)
                {
                    e.Handled = true;
                    HideDropDown();
                }
                break;
            case Keys.Home:
                if (_isDropDownOpen)
                {
                    e.Handled = true;
                    SelectFirstItem();
                }
                break;
            case Keys.End:
                if (_isDropDownOpen)
                {
                    e.Handled = true;
                    SelectLastItem();
                }
                break;
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (_isDropDownOpen && !e.Handled && char.IsLetterOrDigit(e.KeyChar))
        {
            // Quick search by typing
            _searchText += e.KeyChar;
            FilterItems(_searchText);
            if (_dropDownListBox != null)
                _dropDownListBox.Invalidate();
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
        if (_isDropDownOpen && !IsDropDownFocused())
        {
            HideDropDown();
        }
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled && _isDropDownOpen)
            HideDropDown();
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_isDropDownOpen)
            PositionDropDown();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        var (back, border, textClr, placeholderClr) = GetCurrentColors();

        RectangleF bounds = new RectangleF(0, 0, Width, Height);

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
                if (BorderThickness > 0)
                {
                    using var pen = new Pen(border, BorderThickness) { Alignment = PenAlignment.Inset };
                    using var path = BuildInnerPath();
                    bg.DrawPath(pen, path);
                }

                // Text / Placeholder
                DrawComboBoxText(bg, bounds, textClr, placeholderClr);

                // Dropdown arrow
                DrawDropDownArrow(bg, bounds, textClr);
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

    #region DropDown Management

    private void ToggleDropDown()
    {
        if (_isDropDownOpen) HideDropDown();
        else ShowDropDown();
    }

    private void ShowDropDown()
    {
        if (_isDropDownOpen || !Enabled) return;

        _isDropDownOpen = true;
        _dropDownProgress = 0f;
        AnimationManager.StartAnimation(AnimationDirection.In);

        CreateDropDownForm();
        PositionDropDown();
        PopulateDropDown();
        _dropDownForm!.Show(this);
        _dropDownForm.BringToFront();

        DropDown?.Invoke(this, EventArgs.Empty);
    }

    private void HideDropDown()
    {
        if (!_isDropDownOpen) return;

        _isDropDownOpen = false;
        _dropDownProgress = 0f;

        _dropDownForm?.Hide();
        _dropDownForm?.Dispose();
        _dropDownForm = null;
        _dropDownListBox = null;
        _searchBox = null;

        DropDownClosed?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    private void CreateDropDownForm()
    {
        _dropDownForm = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            BackColor = _dropDownBack,
            TopMost = true,
            Size = CalculateDropDownSize(),
            Visible = false
        };

        _dropDownForm.Deactivate += (_, _) =>
        {
            if (!_isDropDownOpen) return;
            // Only close if focus is not moving to our controls
            if (!IsDropDownFocused())
                HideDropDown();
        };

        // Create ListBox for items
        _dropDownListBox = new WinFormsListBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = _dropDownBack,
            ForeColor = _itemTextNormal,
            Font = Font,
            ItemHeight = _itemHeight,
            DrawMode = DrawMode.OwnerDrawVariable,
            IntegralHeight = false,
            Dock = DockStyle.Fill
        };

        _dropDownListBox.DrawItem += OnDrawDropDownItem;
        _dropDownListBox.MeasureItem += OnMeasureDropDownItem;
        _dropDownListBox.MouseDown += OnDropDownMouseDown;
        _dropDownListBox.MouseMove += OnDropDownMouseMove;
        _dropDownListBox.KeyDown += OnDropDownKeyDown;

        // Create search box if enabled
        if (_showSearch)
        {
            _searchBox = new WinFormsTextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = _searchBack,
                ForeColor = _searchTextColor,
                Font = Font,
                Dock = DockStyle.Top,
                Height = 36,
                Padding = new Padding(10, 8, 10, 8)
            };

            _searchBox.TextChanged += (_, _) =>
            {
                _searchText = _searchBox!.Text;
                FilterItems(_searchText);
                _dropDownListBox!.Invalidate();
            };

            _searchBox.GotFocus += (_, _) => _searchBox!.SelectAll();
            _searchBox.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    ConfirmSelection();
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    HideDropDown();
                }
                else if (e.KeyCode == Keys.Down)
                {
                    e.Handled = true;
                    _dropDownListBox!.Focus();
                    SelectNextItem();
                }
            };

            var panel = new WinFormsPanel { Dock = DockStyle.Fill };
            panel.Controls.Add(_dropDownListBox);
            panel.Controls.Add(_searchBox);
            _dropDownForm.Controls.Add(panel);
        }
        else
        {
            _dropDownForm.Controls.Add(_dropDownListBox);
        }

        // Add border by painting on the form
        _dropDownForm.Paint += (_, e) =>
        {
            using var pen = new Pen(_dropDownBorder, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, _dropDownForm.Width - 1, _dropDownForm.Height - 1);
        };
    }

    private bool IsDropDownFocused()
    {
        if (_dropDownForm == null) return false;
        return _dropDownForm.ContainsFocus || 
               (_dropDownListBox != null && _dropDownListBox.Focused) ||
               (_searchBox != null && _searchBox.Focused);
    }

    private void PositionDropDown()
    {
        if (_dropDownForm == null) return;

        var screenPos = PointToScreen(new Point(0, Height));
        var workingArea = Screen.FromControl(this).WorkingArea;

        int x = screenPos.X;
        int y = screenPos.Y;
        int width = _dropDownForm.Width;
        int height = _dropDownForm.Height;

        // Adjust horizontally
        if (x + width > workingArea.Right)
            x = workingArea.Right - width;
        if (x < workingArea.Left)
            x = workingArea.Left;

        // Adjust vertically (show above if no space below)
        if (y + height > workingArea.Bottom)
        {
            int aboveY = PointToScreen(Point.Empty).Y - height;
            if (aboveY >= workingArea.Top)
                y = aboveY;
            else
                y = workingArea.Bottom - height;
        }

        _dropDownForm.SetBounds(x, y, width, height);
    }

    private Size CalculateDropDownSize()
    {
        int width = _dropDownWidth > 0 ? _dropDownWidth : Width;
        int count = Math.Min(_filteredItems.Count, _maxDropDownItems);
        int height = count * _itemHeight;
        if (_showSearch) height += 36 + 4; // search box + spacing
        return new Size(width, height);
    }

    private void PopulateDropDown()
    {
        if (_dropDownListBox == null) return;

        _dropDownListBox.BeginUpdate();
        _dropDownListBox.Items.Clear();
        foreach (var item in _filteredItems)
        {
            _dropDownListBox.Items.Add(item);
        }
        _dropDownListBox.EndUpdate();

        // Select current item
        if (_selectedIndex >= 0 && _selectedIndex < _filteredItems.Count)
        {
            _dropDownListBox.SelectedIndex = _selectedIndex;
            _dropDownListBox.TopIndex = Math.Max(0, _selectedIndex - 2);
        }

        // Resize dropdown if needed
        _dropDownForm!.Size = CalculateDropDownSize();
        PositionDropDown();
    }

    private void FilterItems(string searchText)
    {
        _isFiltering = true;
        _filteredItems.Clear();

        if (string.IsNullOrWhiteSpace(searchText))
        {
            _filteredItems.AddRange(_items);
        }
        else
        {
            string lower = searchText.ToLowerInvariant();
            _filteredItems.AddRange(_items.Where(i =>
                i.Text.ToLowerInvariant().Contains(lower) ||
                (i.Tag?.ToString()?.ToLowerInvariant().Contains(lower) ?? false)));
        }

        PopulateDropDown();
        _isFiltering = false;
    }

    private void SelectNextItem()
    {
        if (_dropDownListBox == null || _filteredItems.Count == 0) return;
        int next = Math.Min(_dropDownListBox.SelectedIndex + 1, _filteredItems.Count - 1);
        _dropDownListBox.SelectedIndex = next;
        EnsureVisible(next);
    }

    private void SelectPreviousItem()
    {
        if (_dropDownListBox == null || _filteredItems.Count == 0) return;
        int prev = Math.Max(_dropDownListBox.SelectedIndex - 1, 0);
        _dropDownListBox.SelectedIndex = prev;
        EnsureVisible(prev);
    }

    private void SelectFirstItem()
    {
        if (_dropDownListBox == null || _filteredItems.Count == 0) return;
        _dropDownListBox.SelectedIndex = 0;
        EnsureVisible(0);
    }

    private void SelectLastItem()
    {
        if (_dropDownListBox == null || _filteredItems.Count == 0) return;
        int last = _filteredItems.Count - 1;
        _dropDownListBox.SelectedIndex = last;
        EnsureVisible(last);
    }

    private void EnsureVisible(int index)
    {
        if (_dropDownListBox == null) return;
        int top = _dropDownListBox.TopIndex;
        int bottom = top + _dropDownListBox.ClientRectangle.Height / _itemHeight;
        if (index < top) _dropDownListBox.TopIndex = index;
        else if (index > bottom) _dropDownListBox.TopIndex = index - (bottom - top);
    }

    private void ConfirmSelection()
    {
        if (_dropDownListBox == null || _dropDownListBox.SelectedIndex < 0) return;

        var selectedItem = (ZComboBoxItem)_dropDownListBox.SelectedItem;
        int originalIndex = _items.IndexOf(selectedItem);
        
        SelectedIndex = originalIndex;
        ItemSelected?.Invoke(this, new ZComboBoxItemEventArgs(selectedItem, originalIndex));
        
        if (_style == ComboBoxStyle.DropDownList)
            HideDropDown();
    }

    #endregion

    #region DropDown Event Handlers

    private void OnDrawDropDownItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _filteredItems.Count) return;

        var item = _filteredItems[e.Index];
        var g = e.Graphics;
        var bounds = e.Bounds;

        DrawHelper.ApplyQualityGraphics(g);

        bool isSelected = (e.State & DrawItemState.Selected) != 0;
        bool isHover = (e.State & DrawItemState.HotLight) != 0 || 
                       (e.State & DrawItemState.Selected) != 0;

        // Background
        Color backColor;
        if (isSelected) backColor = _itemBackSelected;
        else if (isHover) backColor = _itemBackHover;
        else backColor = _itemBackNormal;

        using (var brush = new SolidBrush(backColor))
            g.FillRectangle(brush, bounds);

        // Text
        Color textColor = isSelected ? _itemTextSelected : (isHover ? _itemTextHover : _itemTextNormal);
        RectangleF textRect = new RectangleF(bounds.X + 12, bounds.Y, bounds.Width - 24, bounds.Height);

        // Icon
        if (item.Image != null)
        {
            int iconY = bounds.Y + (bounds.Height - _iconSize) / 2;
            var iconRect = new RectangleF(bounds.X + 12, iconY, _iconSize, _iconSize);
            
            if (item.Image is Bitmap bmp)
            {
                using var attributes = new System.Drawing.Imaging.ImageAttributes();
                g.DrawImage(bmp, Rectangle.Round(iconRect), 0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel, attributes);
            }
            else
            {
                g.DrawImage(item.Image, Rectangle.Round(iconRect));
            }

            textRect.X += _iconSize + _iconSpacing;
            textRect.Width -= _iconSize + _iconSpacing;
        }

        using var textBrush = new SolidBrush(textColor);
        using var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        TextHelper.SetStringAlign(sf, ContentAlignment.MiddleLeft);
        g.DrawString(item.Text, Font, textBrush, textRect, sf);

        // Focus rectangle
        if ((e.State & DrawItemState.Focus) != 0 && (e.State & DrawItemState.NoFocusRect) == 0)
        {
            using var pen = new Pen(ZidimiStyle.FocusRing, 1) { DashStyle = DashStyle.Dot };
            g.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        }
    }

    private void OnMeasureDropDownItem(object? sender, MeasureItemEventArgs e)
    {
        e.ItemHeight = _itemHeight;
        e.ItemWidth = _dropDownListBox?.Width ?? Width;
    }

    private void OnDropDownMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && _dropDownListBox != null)
        {
            int index = _dropDownListBox.IndexFromPoint(e.Location);
            if (index >= 0)
            {
                _dropDownListBox.SelectedIndex = index;
                ConfirmSelection();
            }
        }
    }

    private void OnDropDownMouseMove(object? sender, MouseEventArgs e)
    {
        if (_dropDownListBox != null)
        {
            int index = _dropDownListBox.IndexFromPoint(e.Location);
            if (index >= 0 && index != _dropDownListBox.SelectedIndex)
            {
                _dropDownListBox.SelectedIndex = index;
            }
        }
    }

    private void OnDropDownKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            ConfirmSelection();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            HideDropDown();
        }
    }

    #endregion

    #region Painting Helpers

    private void DrawComboBoxText(Graphics g, RectangleF bounds, Color textColor, Color placeholderColor)
    {
        RectangleF textRect = bounds;
        textRect.Inflate(-Padding.Horizontal, -Padding.Vertical);

        // Adjust for dropdown arrow
        textRect.Width -= 32;

        string displayText = Text;
        Color displayColor = textColor;

        if (string.IsNullOrEmpty(displayText) && !string.IsNullOrEmpty(_placeholderText) && !Focused)
        {
            displayText = _placeholderText;
            displayColor = placeholderColor;
        }

        if (!string.IsNullOrEmpty(displayText))
        {
            using var brush = new SolidBrush(displayColor);
            DrawText(g, displayText, Font, brush, textRect, _textAlign);
        }
    }

    private void DrawDropDownArrow(Graphics g, RectangleF bounds, Color color)
    {
        float cx = bounds.Right - 20;
        float cy = bounds.Top + bounds.Height / 2f;
        float size = 5f;

        using var pen = new Pen(color, 2f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        // Animated rotation based on dropdown state
        float progress = AnimationManager.IsAnimating ? (float)AnimationManager.GetProgress() : (_isDropDownOpen ? 1f : 0f);
        float angle = 180f * progress; // 0 = down, 180 = up

        if (progress > 0)
        {
            // Draw rotated arrow
            using var matrix = new System.Drawing.Drawing2D.Matrix();
            matrix.RotateAt(angle, new PointF(cx, cy));
            g.Transform = matrix;
        }

        // Arrow pointing down
        g.DrawLine(pen, cx - size, cy - size * 0.5f, cx, cy + size * 0.5f);
        g.DrawLine(pen, cx, cy + size * 0.5f, cx + size, cy - size * 0.5f);

        g.ResetTransform();
    }

    private Rectangle GetArrowRect()
    {
        return new Rectangle(Width - 36, 0, 36, Height);
    }

    private (Color back, Color border, Color text, Color placeholder) GetCurrentColors()
    {
        if ((AnimationMode == AnimationMode.ColorTransition || AnimationMode == AnimationMode.Fade) && AnimationManager.IsAnimating)
        {
            double progress = AnimationManager.GetProgress();
            return (
                ColorHelper.Lerp(_backNormal, _backHover, (float)progress),
                ColorHelper.Lerp(_borderNormal, _borderHover, (float)progress),
                ColorHelper.Lerp(_textNormal, _textHover, (float)progress),
                ColorHelper.Lerp(_placeholderColor, _placeholderColor, (float)progress)
            );
        }

        var state = GetVisualState();
        return state switch
        {
            ControlVisualState.Hover => (_backHover, _borderHover, _textHover, _placeholderColor),
            ControlVisualState.Pressed => (_backPress, _borderPress, _textPress, _placeholderColor),
            ControlVisualState.Disabled => (ZidimiStyle.DisabledBackground, ZidimiStyle.DisabledBorder, _textDisabled, _placeholderColor),
            _ => (_backNormal, _borderNormal, _textNormal, _placeholderColor)
        };
    }

    private void UpdateControlStyle()
    {
        if (_style == ComboBoxStyle.Simple)
        {
            _allowCustomText = true;
        }
        else if (_style == ComboBoxStyle.DropDownList)
        {
            _allowCustomText = false;
        }
    }

    private void UpdateTextFromSelection()
    {
        if (_selectedIndex >= 0 && _selectedIndex < _items.Count)
        {
            base.Text = _items[_selectedIndex].Text;
        }
        else
        {
            base.Text = "";
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Adds an item to the combo box.
    /// </summary>
    public void AddItem(ZComboBoxItem item)
    {
        if (item == null) return;
        _items.Add(item);
        if (!_isFiltering) _filteredItems.Add(item);
        Invalidate();
    }

    /// <summary>
    /// Adds a range of items to the combo box.
    /// </summary>
    public void AddItems(IEnumerable<ZComboBoxItem> items)
    {
        foreach (var item in items)
            AddItem(item);
    }

    /// <summary>
    /// Removes an item from the combo box.
    /// </summary>
    public void RemoveItem(ZComboBoxItem item)
    {
        int index = _items.IndexOf(item);
        if (index >= 0)
        {
            _items.Remove(item);
            _filteredItems.Remove(item);
            if (_selectedIndex >= index) _selectedIndex = Math.Max(-1, _selectedIndex - 1);
            UpdateTextFromSelection();
            Invalidate();
        }
    }

    /// <summary>
    /// Clears all items.
    /// </summary>
    public void ClearItems()
    {
        _items.Clear();
        _filteredItems.Clear();
        _selectedIndex = -1;
        base.Text = "";
        Invalidate();
    }

    /// <summary>
    /// Finds an item by its text.
    /// </summary>
    public ZComboBoxItem? FindItem(string text, bool caseSensitive = false)
    {
        return _items.FirstOrDefault(i => 
            caseSensitive ? i.Text == text : i.Text.Equals(text, StringComparison.OrdinalIgnoreCase));
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        _backNormal = ZidimiStyle.Background;
        _backHover = ZidimiStyle.BackgroundHover;
        _backPress = ZidimiStyle.BackgroundPress;
        _borderNormal = ZidimiStyle.Border;
        _borderHover = ZidimiStyle.Primary;
        _borderPress = ZidimiStyle.PrimaryPress;
        _textNormal = ZidimiStyle.TextPrimary;
        _textHover = ZidimiStyle.TextPrimary;
        _textPress = ZidimiStyle.Primary;
        _textDisabled = ZidimiStyle.DisabledText;
        _placeholderColor = ZidimiStyle.TextDisabled;

        _dropDownBack = ZidimiStyle.Background;
        _dropDownBorder = ZidimiStyle.Border;
        _itemBackNormal = ZidimiStyle.Background;
        _itemBackHover = ZidimiStyle.BackgroundHover;
        _itemBackSelected = ZidimiStyle.Primary;
        _itemTextNormal = ZidimiStyle.TextPrimary;
        _itemTextHover = ZidimiStyle.TextPrimary;
        _itemTextSelected = ZidimiStyle.TextOnPrimary;

        _searchBack = ZidimiStyle.BackgroundSecondary;
        _searchBorder = ZidimiStyle.Border;
        _searchTextColor = ZidimiStyle.TextPrimary;
        _searchPlaceholderColor = ZidimiStyle.TextDisabled;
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
            HideDropDown();
            AnimationManager.Dispose();
        }
        base.Dispose(disposing);
    }

    #endregion
}

/// <summary>
/// ComboBox visual styles.
/// </summary>
public enum ComboBoxStyle
{
    /// <summary>Simple combo box (always shows list).</summary>
    Simple = 0,

    /// <summary>Drop-down combo box (editable text).</summary>
    DropDown = 1,

    /// <summary>Drop-down list (non-editable, selection only).</summary>
    DropDownList = 2,
}

/// <summary>
/// Represents an item in a ZComboBox.
/// </summary>
public class ZComboBoxItem
{
    public string Text { get; set; } = "";
    public Image? Image { get; set; }
    public object? Tag { get; set; }
    public bool Enabled { get; set; } = true;

    public ZComboBoxItem() { }
    public ZComboBoxItem(string text) => Text = text;
    public ZComboBoxItem(string text, Image? image) { Text = text; Image = image; }
    public ZComboBoxItem(string text, object? tag) { Text = text; Tag = tag; }
    public ZComboBoxItem(string text, Image? image, object? tag) { Text = text; Image = image; Tag = tag; }

    public override string ToString() => Text;
}

/// <summary>
/// Event arguments for item selection.
/// </summary>
public class ZComboBoxItemEventArgs : EventArgs
{
    public ZComboBoxItem Item { get; }
    public int Index { get; }

    public ZComboBoxItemEventArgs(ZComboBoxItem item, int index)
    {
        Item = item;
        Index = index;
    }
}
