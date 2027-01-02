using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using WinFormsTreeView = System.Windows.Forms.TreeView;
using Zidimi.UI.WinForms.Animations;
using Zidimi.UI.WinForms.Controls.Core;
using Zidimi.UI.WinForms.Enums;
using Zidimi.UI.WinForms.Helper;
using Zidimi.UI.WinForms.Structs;
using Zidimi.UI.WinForms.Themes;

namespace Zidimi.UI.WinForms.Controls.TreeView;

/// <summary>
/// Modern tree view control with lazy loading, checkboxes, drag-drop,
/// and theme-aware styling.
/// </summary>
[ToolboxBitmap(typeof(WinFormsTreeView))]
[DefaultEvent("AfterSelect")]
[DesignerCategory("Code")]
public class ZTreeView : ZControl
{
    #region Fields

    private readonly List<ZTreeNode> _nodes = new();
    private ZTreeNode? _selectedNode = null;
    private TreeViewStyle _style = TreeViewStyle.Standard;
    private bool _showCheckboxes = false;
    private bool _showLines = true;
    private bool _showRootLines = true;
    private bool _showPlusMinus = true;
    private bool _allowDragDrop = false;
    private int _indent = 20;
    private int _itemHeight = 28;
    private int _expandIconSize = 14;
    private int _checkboxSize = 16;

    // Custom color tracking
    private bool _customColors = false;

    // Colors per state
    private Color _backNormal;
    private Color _borderNormal, _borderFocus;
    private Color _itemBackHover, _itemBackSelected;
    private Color _itemTextNormal, _itemTextHover, _itemTextSelected, _itemTextDisabled;
    private Color _lineColor;
    private Color _expandIconNormal, _expandIconHover;
    private Color _checkboxBorderNormal, _checkboxBorderHover, _checkboxBackChecked, _checkboxCheckColor;

    // Animation
    private float _expandProgress = 1f;
    private ZTreeNode? _animatingNode = null;

    // Scroll
    private int _topIndex = 0;
    private VScrollBar? _vScrollBar;

    // Interaction
    private ZTreeNode? _hoveredNode = null;
    private ZTreeNode? _dragSource = null;
    private Point _dragStartPoint;
    private bool _isDragging = false;

    // Layout cache
    private readonly List<ZTreeNode> _visibleNodes = new();
    private readonly Dictionary<ZTreeNode, Rectangle> _nodeBounds = new();

    // DPI
    private float _dpiScale = 1f;

    #endregion

    #region Events

    [Category("Action")] public event EventHandler<ZTreeViewEventArgs>? AfterSelect;
    [Category("Action")] public event EventHandler<ZTreeViewCancelEventArgs>? BeforeSelect;
    [Category("Action")] public event EventHandler<ZTreeViewEventArgs>? AfterExpand;
    [Category("Action")] public event EventHandler<ZTreeViewCancelEventArgs>? BeforeExpand;
    [Category("Action")] public event EventHandler<ZTreeViewEventArgs>? AfterCollapse;
    [Category("Action")] public event EventHandler<ZTreeViewCancelEventArgs>? BeforeCollapse;
    [Category("Action")] public event EventHandler<ZTreeNodeEventArgs>? NodeCheckChanged;
    [Category("Action")] public event EventHandler<ZTreeNodeEventArgs>? NodeDoubleClick;
    [Category("Action")] public event EventHandler<ZTreeNodeDragEventArgs>? ItemDrag;
    [Category("Action")] public event DragEventHandler? DragOver;
    [Category("Action")] public event DragEventHandler? DragDrop;

    #endregion

    #region Constructor

    public ZTreeView()
    {
        Size = new Size(250, 300);
        MinimumSize = new Size(100, 100);
        TabStop = true;

        Font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        Padding = new Padding(4);
        BorderThickness = 1;
        CornerRadius = new CornerRadius(6);

        _vScrollBar = new VScrollBar
        {
            Visible = false,
            SmallChange = 1,
            LargeChange = 10
        };
        _vScrollBar.Scroll += (_, e) => { _topIndex = e.NewValue; Invalidate(); };
        Controls.Add(_vScrollBar);

        AnimationManager.Singular = true;
        AnimationManager.Increment = 0.2;
        AnimationManager.AnimationType = AnimationType.EaseOut;
        AnimationManager.AnimationProgress += (_, _) => Invalidate();

        RefreshPalette();
    }

    #endregion

    #region Properties - Nodes

    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public List<ZTreeNode> Nodes => _nodes;

    [Category("Appearance"), Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ZTreeNode? SelectedNode
    {
        get => _selectedNode;
        set
        {
            if (_selectedNode == value) return;

            var e = new ZTreeViewCancelEventArgs(value, TreeViewAction.Unknown);
            BeforeSelect?.Invoke(this, e);
            if (e.Cancel) return;

            _selectedNode = value;
            if (value != null)
                EnsureVisible(value);

            AfterSelect?.Invoke(this, new ZTreeViewEventArgs(value, TreeViewAction.Unknown));
            Invalidate();
        }
    }

    #endregion

    #region Properties - Style & Layout

    [Category("Appearance"), DefaultValue(TreeViewStyle.Standard)]
    public TreeViewStyle Style
    {
        get => _style;
        set { if (_style == value) return; _style = value; RefreshPalette(); Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(false)]
    public bool ShowCheckboxes
    {
        get => _showCheckboxes;
        set { _showCheckboxes = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowLines
    {
        get => _showLines;
        set { _showLines = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowRootLines
    {
        get => _showRootLines;
        set { _showRootLines = value; Invalidate(); }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowPlusMinus
    {
        get => _showPlusMinus;
        set { _showPlusMinus = value; Invalidate(); }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool AllowDragDrop
    {
        get => _allowDragDrop;
        set { _allowDragDrop = value; }
    }

    [Category("Layout"), DefaultValue(20)]
    public int Indent
    {
        get => _indent;
        set { _indent = Math.Max(8, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(28)]
    public int ItemHeight
    {
        get => _itemHeight;
        set { _itemHeight = Math.Max(20, value); UpdateScrollBar(); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(14)]
    public int ExpandIconSize
    {
        get => _expandIconSize;
        set { _expandIconSize = Math.Max(8, value); Invalidate(); }
    }

    [Category("Layout"), DefaultValue(16)]
    public int CheckboxSize
    {
        get => _checkboxSize;
        set { _checkboxSize = Math.Max(12, value); Invalidate(); }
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
    [Category("Colors")] public Color BorderFocusColor { get => _borderFocus; set { _borderFocus = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemBackHoverColor { get => _itemBackHover; set { _itemBackHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemBackSelectedColor { get => _itemBackSelected; set { _itemBackSelected = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemTextNormalColor { get => _itemTextNormal; set { _itemTextNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemTextHoverColor { get => _itemTextHover; set { _itemTextHover = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemTextSelectedColor { get => _itemTextSelected; set { _itemTextSelected = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ItemTextDisabledColor { get => _itemTextDisabled; set { _itemTextDisabled = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color LineColor { get => _lineColor; set { _lineColor = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ExpandIconNormalColor { get => _expandIconNormal; set { _expandIconNormal = value; _customColors = true; Invalidate(); } }
    [Category("Colors")] public Color ExpandIconHoverColor { get => _expandIconHover; set { _expandIconHover = value; _customColors = true; Invalidate(); } }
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
        UpdateVisibleNodes();
    }

    protected override void OnRefreshTheme()
    {
        if (!_customColors) RefreshPalette();
    }

    protected override void OnThemeChanged(ThemeChangedEventArgs e)
    {
        if (!_customColors) RefreshPalette();
    }

    private void UpdateScrollBar()
    {
        if (_vScrollBar == null) return;

        int clientH = ClientRectangle.Height;
        int totalH = _visibleNodes.Count * _itemHeight;

        _vScrollBar.Visible = totalH > clientH;
        if (_vScrollBar.Visible)
        {
            _vScrollBar.Maximum = Math.Max(0, _visibleNodes.Count - 1);
            _vScrollBar.LargeChange = Math.Max(1, clientH / _itemHeight);
            _vScrollBar.Bounds = new Rectangle(ClientRectangle.Right - 16, ClientRectangle.Top, 16, clientH);
        }
    }

    private void UpdateVisibleNodes()
    {
        _visibleNodes.Clear();
        foreach (var node in _nodes)
        {
            AddVisibleNodes(node);
        }
        UpdateScrollBar();
    }

    private void AddVisibleNodes(ZTreeNode node)
    {
        _visibleNodes.Add(node);
        if (node.Expanded && node.Nodes.Count > 0)
        {
            foreach (var child in node.Nodes)
                AddVisibleNodes(child);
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
            var node = GetNodeAt(e.Location);
            if (node != null)
            {
                // Check expand icon
                Rectangle expandRect = GetExpandRect(node);
                if (expandRect.Contains(e.Location) && node.Nodes.Count > 0)
                {
                    ToggleNode(node);
                    return;
                }

                // Check checkbox
                if (_showCheckboxes)
                {
                    Rectangle checkRect = GetCheckboxRect(node);
                    if (checkRect.Contains(e.Location))
                    {
                        ToggleNodeCheck(node);
                        return;
                    }
                }

                // Select node
                SelectedNode = node;

                // Drag start
                if (_allowDragDrop)
                {
                    _dragSource = node;
                    _dragStartPoint = e.Location;
                }
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var node = GetNodeAt(e.Location);
        if (node != _hoveredNode)
        {
            _hoveredNode = node;
            Invalidate();
        }

        if (_allowDragDrop && _dragSource != null && !_isDragging)
        {
            if (Math.Abs(e.X - _dragStartPoint.X) > SystemInformation.DragSize.Width ||
                Math.Abs(e.Y - _dragStartPoint.Y) > SystemInformation.DragSize.Height)
            {
                _isDragging = true;
                DoDragDrop(_dragSource, DragDropEffects.Move);
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragSource = null;
        _isDragging = false;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        var node = GetNodeAt(e.Location);
        if (node != null)
        {
            ToggleNode(node);
            NodeDoubleClick?.Invoke(this, new ZTreeNodeEventArgs(node));
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoveredNode = null;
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
        if (!Enabled || _visibleNodes.Count == 0) return;

        bool handled = true;
        ZTreeNode? current = _selectedNode ?? _visibleNodes[0];

        switch (e.KeyCode)
        {
            case Keys.Up:
                current = GetPreviousVisibleNode(current);
                break;
            case Keys.Down:
                current = GetNextVisibleNode(current);
                break;
            case Keys.Left:
                if (current.Expanded && current.Nodes.Count > 0)
                    ToggleNode(current);
                else if (current.Parent != null)
                    current = current.Parent;
                break;
            case Keys.Right:
                if (!current.Expanded && current.Nodes.Count > 0)
                    ToggleNode(current);
                else if (current.Nodes.Count > 0)
                    current = current.Nodes[0];
                break;
            case Keys.Home:
                current = _visibleNodes[0];
                break;
            case Keys.End:
                current = _visibleNodes[_visibleNodes.Count - 1];
                break;
            case Keys.Space:
                if (_showCheckboxes && current != null)
                    ToggleNodeCheck(current);
                handled = false;
                break;
            case Keys.Enter:
                if (current != null && current.Nodes.Count > 0)
                    ToggleNode(current);
                handled = false;
                break;
            case Keys.A:
                if (e.Control)
                {
                    // Select all (not directly supported, but could expand all)
                    ExpandAll();
                    handled = true;
                }
                else handled = false;
                break;
            default:
                handled = false;
                break;
        }

        if (handled && current != null)
        {
            e.Handled = true;
            SelectedNode = current;
            EnsureVisible(current);
        }
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        if (_allowDragDrop && _dragSource != null)
        {
            Point clientPt = PointToClient(new Point(e.X, e.Y));
            var target = GetNodeAt(clientPt);
            if (target != null && target != _dragSource && !IsDescendant(target, _dragSource))
            {
                e.Effect = DragDropEffects.Move;
                // Highlight drop target
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }
        DragOver?.Invoke(this, e);
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        if (_allowDragDrop && _dragSource != null)
        {
            Point clientPt = PointToClient(new Point(e.X, e.Y));
            var target = GetNodeAt(clientPt);
            if (target != null && target != _dragSource && !IsDescendant(target, _dragSource))
            {
                MoveNode(_dragSource, target);
            }
        }
        DragDrop?.Invoke(this, e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        var (back, border, itemBackHover, itemBackSelected,
             itemTextNormal, itemTextHover, itemTextSelected, itemTextDisabled,
             lineColor, expandNormal, expandHover,
             checkBorderNorm, checkBorderHover, checkBackChecked, checkCheck) = GetCurrentColors();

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
                if (BorderThickness > 0)
                {
                    using var pen = new Pen(border, BorderThickness) { Alignment = PenAlignment.Inset };
                    using var path = BuildInnerPath();
                    bg.DrawPath(pen, path);
                }

                // Draw visible nodes
                DrawNodes(bg, itemBackHover, itemBackSelected,
                    itemTextNormal, itemTextHover, itemTextSelected, itemTextDisabled,
                    lineColor, expandNormal, expandHover,
                    checkBorderNorm, checkBorderHover, checkBackChecked, checkCheck);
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

    #region Node Operations

    private void ToggleNode(ZTreeNode node)
    {
        if (node.Nodes.Count == 0) return;

        var e = new ZTreeViewCancelEventArgs(node, node.Expanded ? TreeViewAction.Collapse : TreeViewAction.Expand);
        if (node.Expanded)
            BeforeCollapse?.Invoke(this, e);
        else
            BeforeExpand?.Invoke(this, e);

        if (e.Cancel) return;

        node.Expanded = !node.Expanded;
        _animatingNode = node;
        _expandProgress = 0f;
        AnimationManager.StartAnimation(AnimationDirection.In);

        UpdateVisibleNodes();

        if (node.Expanded)
            AfterExpand?.Invoke(this, new ZTreeViewEventArgs(node, TreeViewAction.Expand));
        else
            AfterCollapse?.Invoke(this, new ZTreeViewEventArgs(node, TreeViewAction.Collapse));

        Invalidate();
    }

    private void ToggleNodeCheck(ZTreeNode node)
    {
        node.Checked = !node.Checked;
        NodeCheckChanged?.Invoke(this, new ZTreeNodeEventArgs(node));

        // Propagate to children
        if (node.Checked)
            SetChildrenChecked(node, true);
        else
            SetChildrenChecked(node, false);

        // Update parent
        UpdateParentCheck(node.Parent);

        Invalidate();
    }

    private void SetChildrenChecked(ZTreeNode node, bool check)
    {
        foreach (var child in node.Nodes)
        {
            child.Checked = check;
            SetChildrenChecked(child, check);
        }
    }

    private void UpdateParentCheck(ZTreeNode? parent)
    {
        if (parent == null) return;

        int checkedCount = 0;
        foreach (var child in parent.Nodes)
        {
            if (child.Checked) checkedCount++;
        }

        if (checkedCount == 0)
            parent.Checked = false;
        else if (checkedCount == parent.Nodes.Count)
            parent.Checked = true;
        else
            parent.Checked = false; // Indeterminate - could add tristate

        UpdateParentCheck(parent.Parent);
    }

    private void MoveNode(ZTreeNode source, ZTreeNode target)
    {
        // Remove from current parent
        if (source.Parent != null)
            source.Parent.Nodes.Remove(source);
        else
            _nodes.Remove(source);

        // Add to new parent
        target.Nodes.Add(source);
        source.Parent = target;
        target.Expanded = true;

        UpdateVisibleNodes();
        Invalidate();
    }

    private bool IsDescendant(ZTreeNode parent, ZTreeNode child)
    {
        while (child.Parent != null)
        {
            if (child.Parent == parent) return true;
            child = child.Parent;
        }
        return false;
    }

    private ZTreeNode? GetNodeAt(Point pt)
    {
        if (!_nodeBounds.ContainsKey(null))
        {
            foreach (var kvp in _nodeBounds)
            {
                if (kvp.Value.Contains(pt))
                    return kvp.Key;
            }
        }
        return null;
    }

    private Rectangle GetNodeBounds(ZTreeNode node)
    {
        if (_nodeBounds.TryGetValue(node, out var rect))
            return rect;
        return Rectangle.Empty;
    }

    private Rectangle GetExpandRect(ZTreeNode node)
    {
        var bounds = GetNodeBounds(node);
        if (bounds.IsEmpty) return Rectangle.Empty;

        int level = GetNodeLevel(node);
        int x = ClientRectangle.X + Padding.Left + level * _indent + 4;
        int y = bounds.Y + (bounds.Height - _expandIconSize) / 2;
        return new Rectangle(x, y, _expandIconSize, _expandIconSize);
    }

    private Rectangle GetCheckboxRect(ZTreeNode node)
    {
        var bounds = GetNodeBounds(node);
        if (bounds.IsEmpty) return Rectangle.Empty;

        int level = GetNodeLevel(node);
        int x = ClientRectangle.X + Padding.Left + level * _indent + _expandIconSize + 8;
        int y = bounds.Y + (bounds.Height - _checkboxSize) / 2;
        return new Rectangle(x, y, _checkboxSize, _checkboxSize);
    }

    private int GetNodeLevel(ZTreeNode node)
    {
        int level = 0;
        while (node.Parent != null)
        {
            level++;
            node = node.Parent;
        }
        return level;
    }

    private ZTreeNode? GetPreviousVisibleNode(ZTreeNode node)
    {
        int index = _visibleNodes.IndexOf(node);
        if (index > 0) return _visibleNodes[index - 1];
        return null;
    }

    private ZTreeNode? GetNextVisibleNode(ZTreeNode node)
    {
        int index = _visibleNodes.IndexOf(node);
        if (index < _visibleNodes.Count - 1) return _visibleNodes[index + 1];
        return null;
    }

    private void EnsureVisible(ZTreeNode node)
    {
        int index = _visibleNodes.IndexOf(node);
        if (index < 0) return;

        int top = _topIndex;
        int bottom = top + ClientRectangle.Height / _itemHeight;

        if (index < top)
            _topIndex = index;
        else if (index >= bottom)
            _topIndex = index - ClientRectangle.Height / _itemHeight + 1;

        _topIndex = Math.Max(0, Math.Min(_topIndex, Math.Max(0, _visibleNodes.Count - ClientRectangle.Height / _itemHeight - 1)));

        if (_vScrollBar != null)
            _vScrollBar.Value = _topIndex;

        Invalidate();
    }

    public void ExpandAll()
    {
        foreach (var node in _nodes)
            ExpandNodeRecursive(node);
        UpdateVisibleNodes();
        Invalidate();
    }

    public void CollapseAll()
    {
        foreach (var node in _nodes)
            CollapseNodeRecursive(node);
        UpdateVisibleNodes();
        Invalidate();
    }

    private void ExpandNodeRecursive(ZTreeNode node)
    {
        node.Expanded = true;
        foreach (var child in node.Nodes)
            ExpandNodeRecursive(child);
    }

    private void CollapseNodeRecursive(ZTreeNode node)
    {
        node.Expanded = false;
        foreach (var child in node.Nodes)
            CollapseNodeRecursive(child);
    }

    #endregion

    #region Drawing

    private void DrawNodes(Graphics g,
        Color itemBackHover, Color itemBackSelected,
        Color itemTextNormal, Color itemTextHover, Color itemTextSelected, Color itemTextDisabled,
        Color lineColor, Color expandNormal, Color expandHover,
        Color checkBorderNorm, Color checkBorderHover, Color checkBackChecked, Color checkCheck)
    {
        int y = ClientRectangle.Y + Padding.Top - _topIndex * _itemHeight;
        _nodeBounds.Clear();

        foreach (var node in _visibleNodes)
        {
            var bounds = new Rectangle(ClientRectangle.X + Padding.Left, y, ClientRectangle.Width - Padding.Horizontal, _itemHeight);
            _nodeBounds[node] = bounds;

            if (bounds.Bottom < ClientRectangle.Top || bounds.Top > ClientRectangle.Bottom)
            {
                y += _itemHeight;
                continue;
            }

            DrawNode(g, node, bounds,
                itemBackHover, itemBackSelected,
                itemTextNormal, itemTextHover, itemTextSelected, itemTextDisabled,
                lineColor, expandNormal, expandHover,
                checkBorderNorm, checkBorderHover, checkBackChecked, checkCheck);

            y += _itemHeight;
        }
    }

    private void DrawNode(Graphics g, ZTreeNode node, Rectangle bounds,
        Color itemBackHover, Color itemBackSelected,
        Color itemTextNormal, Color itemTextHover, Color itemTextSelected, Color itemTextDisabled,
        Color lineColor, Color expandNormal, Color expandHover,
        Color checkBorderNorm, Color checkBorderHover, Color checkBackChecked, Color checkCheck)
    {
        bool isSelected = node == _selectedNode;
        bool isHovered = node == _hoveredNode;
        bool disabled = !node.Enabled || !Enabled;
        int level = GetNodeLevel(node);

        // Draw connection lines
        if (_showLines)
        {
            DrawConnectionLines(g, node, bounds, lineColor, level);
        }

        // Background
        Color backColor;
        Color textColor;

        if (disabled)
        {
            backColor = Color.Transparent;
            textColor = itemTextDisabled;
        }
        else if (isSelected)
        {
            backColor = itemBackSelected;
            textColor = itemTextSelected;
        }
        else if (isHovered)
        {
            backColor = itemBackHover;
            textColor = itemTextHover;
        }
        else
        {
            backColor = Color.Transparent;
            textColor = itemTextNormal;
        }

        if (backColor != Color.Transparent)
        {
            using var brush = new SolidBrush(backColor);
            g.FillRectangle(brush, bounds);
        }

        // Expand icon
        if (_showPlusMinus && node.Nodes.Count > 0)
        {
            var expandRect = GetExpandRect(node);
            DrawExpandIcon(g, expandRect, node.Expanded, isHovered, expandNormal, expandHover);
        }

        // Checkbox
        if (_showCheckboxes)
        {
            var checkRect = GetCheckboxRect(node);
            DrawCheckbox(g, checkRect, node.Checked, isHovered && !disabled, disabled,
                checkBorderNorm, checkBorderHover, checkBackChecked, checkCheck);
        }

        // Icon
        int iconX = ClientRectangle.X + Padding.Left + level * _indent + _expandIconSize + (_showCheckboxes ? _checkboxSize + 8 : 8);
        if (node.Image != null)
        {
            int iconY = bounds.Y + (bounds.Height - _itemHeight + 4) / 2;
            var iconRect = new RectangleF(iconX, iconY, _itemHeight - 4, _itemHeight - 4);
            g.DrawImage(node.Image, Rectangle.Round(iconRect));
            iconX += (int)iconRect.Width + 6;
        }

        // Text
        RectangleF textRect = new RectangleF(iconX, bounds.Y, bounds.Right - iconX - 8, bounds.Height);
        if (!string.IsNullOrEmpty(node.Text))
        {
            using var brush = new SolidBrush(textColor);
            using var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
            g.DrawString(node.Text, Font, brush, textRect, sf);
        }
    }

    private void DrawConnectionLines(Graphics g, ZTreeNode node, Rectangle bounds, Color color, int level)
    {
        if (!_showLines) return;

        using var pen = new Pen(color, 1);

        // Vertical line from parent
        if (level > 0)
        {
            int x = ClientRectangle.X + Padding.Left + (level - 1) * _indent + _expandIconSize / 2 + 4;
            int y1 = bounds.Y;
            int y2 = bounds.Y + bounds.Height;

            // Check if parent has next sibling
            ZTreeNode? parent = node.Parent;
            if (parent != null && parent.Parent != null)
            {
                int parentIndex = parent.Parent.Nodes.IndexOf(parent);
                if (parentIndex < parent.Parent.Nodes.Count - 1)
                {
                    g.DrawLine(pen, x, y1, x, y2);
                }
            }
            else if (parent != null && level == 1)
            {
                int rootIndex = _nodes.IndexOf(parent);
                if (rootIndex < _nodes.Count - 1)
                {
                    g.DrawLine(pen, x, y1, x, y2);
                }
            }
        }

        // Horizontal line to expand icon
        if (_showPlusMinus && node.Nodes.Count > 0)
        {
            int x1 = ClientRectangle.X + Padding.Left + level * _indent + _expandIconSize / 2 + 4;
            int x2 = x1 + _expandIconSize / 2 + 2;
            int y = bounds.Y + bounds.Height / 2;
            g.DrawLine(pen, x1, y, x2, y);
        }
        else if (!_showPlusMinus || node.Nodes.Count == 0)
        {
            int x1 = ClientRectangle.X + Padding.Left + level * _indent + _expandIconSize / 2 + 4;
            int x2 = x1 + _expandIconSize / 2 + 2;
            int y = bounds.Y + bounds.Height / 2;
            g.DrawLine(pen, x1, y, x2, y);
        }
    }

    private void DrawExpandIcon(Graphics g, Rectangle rect, bool expanded, bool hovered, Color normal, Color hover)
    {
        Color color = hovered ? hover : normal;

        using var pen = new Pen(color, 2)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        float cx = rect.X + rect.Width / 2f;
        float cy = rect.Y + rect.Height / 2f;
        float size = rect.Width * 0.3f;

        if (expanded)
        {
            // Down arrow (expanded)
            g.DrawLine(pen, cx - size, cy - size * 0.3f, cx, cy + size * 0.5f);
            g.DrawLine(pen, cx, cy + size * 0.5f, cx + size, cy - size * 0.3f);
        }
        else
        {
            // Right arrow (collapsed)
            g.DrawLine(pen, cx - size * 0.3f, cy - size, cx + size * 0.5f, cy);
            g.DrawLine(pen, cx + size * 0.5f, cy, cx - size * 0.3f, cy + size);
        }
    }

    private void DrawCheckbox(Graphics g, Rectangle rect, bool checkedState, bool hovered, bool disabled,
        Color borderNorm, Color borderHover, Color backChecked, Color checkColor)
    {
        float radius = 3f;
        using var path = DrawHelper.CreateRoundedPath(rect, new CornerRadius((int)radius));

        Color backColor, borderColor;

        if (disabled)
        {
            backColor = ZidimiStyle.DisabledBackground;
            borderColor = ZidimiStyle.DisabledBorder;
        }
        else if (checkedState)
        {
            backColor = backChecked;
            borderColor = backChecked;
        }
        else
        {
            backColor = ZidimiStyle.Background;
            borderColor = hovered ? borderHover : borderNorm;
        }

        using (var brush = new SolidBrush(backColor))
            g.FillPath(brush, path);

        using (var pen = new Pen(borderColor, 2))
            g.DrawPath(pen, path);

        if (checkedState && !disabled)
        {
            using var checkPen = new Pen(checkColor, 2.5f)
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

    private (Color back, Color border, Color itemBackHover, Color itemBackSelected,
        Color itemTextNormal, Color itemTextHover, Color itemTextSelected, Color itemTextDisabled,
        Color line, Color expandNorm, Color expandHover,
        Color checkBorderNorm, Color checkBorderHover, Color checkBackChecked, Color checkCheck) GetCurrentColors()
    {
        var state = GetVisualState();
        Color borderColor = state switch
        {
            ControlVisualState.Focused => _borderFocus,
            ControlVisualState.Disabled => ZidimiStyle.DisabledBorder,
            _ => _borderNormal
        };

        return (_backNormal, borderColor, _itemBackHover, _itemBackSelected,
            _itemTextNormal, _itemTextHover, _itemTextSelected, _itemTextDisabled,
            _lineColor, _expandIconNormal, _expandIconHover,
            _checkboxBorderNormal, _checkboxBorderHover, _checkboxBackChecked, _checkboxCheckColor);
    }

    #endregion

    #region Palette Management

    public void RefreshPalette()
    {
        if (_customColors) return;

        _backNormal = ZidimiStyle.Background;
        _borderNormal = ZidimiStyle.Border;
        _borderFocus = ZidimiStyle.FocusRing;
        _itemBackHover = ZidimiStyle.BackgroundHover;
        _itemBackSelected = ZidimiStyle.Primary;
        _itemTextNormal = ZidimiStyle.TextPrimary;
        _itemTextHover = ZidimiStyle.TextPrimary;
        _itemTextSelected = ZidimiStyle.TextOnPrimary;
        _itemTextDisabled = ZidimiStyle.DisabledText;
        _lineColor = ZidimiStyle.Border;
        _expandIconNormal = ZidimiStyle.TextSecondary;
        _expandIconHover = ZidimiStyle.Primary;
        _checkboxBorderNormal = ZidimiStyle.Border;
        _checkboxBorderHover = ZidimiStyle.Primary;
        _checkboxBackChecked = ZidimiStyle.Primary;
        _checkboxCheckColor = ZidimiStyle.TextOnPrimary;

        switch (_style)
        {
            case TreeViewStyle.Standard:
                break;
            case TreeViewStyle.Modern:
                _lineColor = Color.Transparent;
                _showLines = false;
                break;
            case TreeViewStyle.Compact:
                _itemHeight = 24;
                _indent = 16;
                break;
        }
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
            AnimationManager.Dispose();
        }
        base.Dispose(disposing);
    }

    #endregion
}

/// <summary>
/// Tree view visual styles.
/// </summary>
public enum TreeViewStyle
{
    Standard = 0,
    Modern = 1,
    Compact = 2,
}

/// <summary>
/// Represents a node in ZTreeView.
/// </summary>
public class ZTreeNode
{
    public string Text { get; set; } = "";
    public Image? Image { get; set; }
    public object? Tag { get; set; }
    public bool Expanded { get; set; } = false;
    public bool Checked { get; set; } = false;
    public bool Enabled { get; set; } = true;
    public ZTreeNode? Parent { get; internal set; }
    public List<ZTreeNode> Nodes { get; } = new();
    public TreeNodeState State { get; set; } = TreeNodeState.None;

    public ZTreeNode() { }
    public ZTreeNode(string text) => Text = text;
    public ZTreeNode(string text, Image? image) { Text = text; Image = image; }
    public ZTreeNode(string text, params ZTreeNode[] children) { Text = text; Nodes.AddRange(children); foreach (var c in children) c.Parent = this; }

    public void Add(ZTreeNode child) { Nodes.Add(child); child.Parent = this; }
    public void AddRange(IEnumerable<ZTreeNode> children) { foreach (var c in children) { Nodes.Add(c); c.Parent = this; } }
    public void Remove(ZTreeNode child) { Nodes.Remove(child); child.Parent = null; }
    public void Clear() { foreach (var c in Nodes) c.Parent = null; Nodes.Clear(); }

    public override string ToString() => Text;
}

/// <summary>
/// Tree node state flags.
/// </summary>
[Flags]
public enum TreeNodeState
{
    None = 0,
    Selected = 1,
    Expanded = 2,
    Checked = 4,
    Hot = 8,
    DropTarget = 16,
}

/// <summary>
/// Event arguments for tree node events.
/// </summary>
public class ZTreeNodeEventArgs : EventArgs
{
    public ZTreeNode Node { get; }

    public ZTreeNodeEventArgs(ZTreeNode node)
    {
        Node = node;
    }
}

/// <summary>
/// Event arguments for tree node drag events.
/// </summary>
public class ZTreeNodeDragEventArgs : EventArgs
{
    public ZTreeNode Node { get; }
    public DragDropEffects Effect { get; set; }

    public ZTreeNodeDragEventArgs(ZTreeNode node)
    {
        Node = node;
    }
}

/// <summary>
/// Event arguments for ZTreeView selection and expand/collapse events.
/// </summary>
public class ZTreeViewEventArgs : EventArgs
{
    /// <summary>The node involved in the event; null when the selection is cleared.</summary>
    public ZTreeNode? Node { get; }

    /// <summary>The action that triggered the event.</summary>
    public TreeViewAction Action { get; }

    public ZTreeViewEventArgs(ZTreeNode? node, TreeViewAction action)
    {
        Node = node;
        Action = action;
    }
}

/// <summary>
/// Cancellable event arguments for ZTreeView before-select, before-expand,
/// and before-collapse events.
/// </summary>
public class ZTreeViewCancelEventArgs : ZTreeViewEventArgs
{
    /// <summary>Set to true to cancel the operation.</summary>
    public bool Cancel { get; set; }

    public ZTreeViewCancelEventArgs(ZTreeNode? node, TreeViewAction action)
        : base(node, action) { }
}
