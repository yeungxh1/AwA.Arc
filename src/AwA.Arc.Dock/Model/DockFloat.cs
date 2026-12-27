using System;
using AwAUI;

namespace AwA.Arc.Dock;

/// <summary>
/// A floating dock container with position, dimensions, z-order, floating mode, and its own root <see cref="DockNode"/>.
/// </summary>
public sealed class DockFloat
{
    public const double DefaultWidth = 440.0;
    public const double DefaultHeight = 320.0;
    public const double MinWidth = 220.0;
    public const double MinHeight = 160.0;

    private string _id;
    private string _title;
    private DockNode? _root;
    private double _x;
    private double _y;
    private double _width = DefaultWidth;
    private double _height = DefaultHeight;
    private int _zOrder;
    private bool _isMaximized;
    private DockFloatingMode _mode = DockFloatingMode.Auto;

    public DockFloat()
        : this(null, 80, 60, DefaultWidth, DefaultHeight, null)
    {
    }

    public DockFloat(DockNode? root, double x, double y, double width, double height, string? title = null)
    {
        _id = ArcDockParts.NextId("dock-float");
        _title = title ?? "";
        _x = double.IsFinite(x) ? x : 80;
        _y = double.IsFinite(y) ? y : 60;
        _width = double.IsFinite(width) && width >= MinWidth ? width : DefaultWidth;
        _height = double.IsFinite(height) && height >= MinHeight ? height : DefaultHeight;
        Root = root;
    }

    public DockFloat(DockNode? root, Rect bounds, string? title = null)
        : this(root, bounds.X, bounds.Y, bounds.Width, bounds.Height, title)
    {
    }

    /// <summary>Stable identifier of this floating window/card.</summary>
    public string Id
    {
        get => _id;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("DockFloat Id cannot be null or whitespace.", nameof(value));
            }
            _id = value;
        }
    }

    /// <summary>Explicit title, or falls back to the active pane's title when empty.</summary>
    public string Title
    {
        get
        {
            if (!string.IsNullOrEmpty(_title))
            {
                return _title;
            }
            if (_root is not null)
            {
                foreach (var node in _root.SelfAndDescendants())
                {
                    if (node is DockGroup g && g.ActivePane is { } active)
                    {
                        return active.Title;
                    }
                }
            }
            return "Floating Window";
        }
        set
        {
            string next = value ?? "";
            if (!string.Equals(_title, next, StringComparison.Ordinal))
            {
                _title = next;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>Raw explicitly assigned title (may be empty if derived from the active pane).</summary>
    internal string ExplicitTitle => _title;

    /// <summary>Root dock node inside this floating window (cannot be a <see cref="DockDocumentArea"/>).</summary>
    public DockNode? Root
    {
        get => _root;
        set
        {
            if (ReferenceEquals(_root, value))
            {
                return;
            }
            if (value is not null)
            {
                if (value.Parent is not null || value.Owner is not null)
                {
                    throw new InvalidOperationException("Floating root node already has a parent or owner.");
                }
                if (value is DockDocumentArea)
                {
                    throw new InvalidOperationException("A DockDocumentArea cannot be placed inside a DockFloat.");
                }
            }
            if (_root is not null && ReferenceEquals(_root.Owner, this))
            {
                _root.Owner = null;
            }
            _root = value;
            if (_root is not null)
            {
                _root.Owner = this;
                foreach (var node in _root.SelfAndDescendants())
                {
                    if (node is DockGroup g)
                    {
                        g.SyncPaneStates();
                    }
                }
            }
            Changed?.Invoke(this, EventArgs.Empty);
            Workspace?.NotifyNodeMutation(DockLayoutChangeKind.Float);
        }
    }

    /// <summary>Horizontal position in logical pixels.</summary>
    public double X
    {
        get => _x;
        set { if (double.IsFinite(value) && Math.Abs(_x - value) > 1e-6) { _x = value; Changed?.Invoke(this, EventArgs.Empty); } }
    }

    /// <summary>Vertical position in logical pixels.</summary>
    public double Y
    {
        get => _y;
        set { if (double.IsFinite(value) && Math.Abs(_y - value) > 1e-6) { _y = value; Changed?.Invoke(this, EventArgs.Empty); } }
    }

    /// <summary>Width in logical pixels.</summary>
    public double Width
    {
        get => _width;
        set
        {
            double clamped = double.IsFinite(value) ? Math.Max(MinWidth, value) : DefaultWidth;
            if (Math.Abs(_width - clamped) > 1e-6) { _width = clamped; Changed?.Invoke(this, EventArgs.Empty); }
        }
    }

    /// <summary>Height in logical pixels.</summary>
    public double Height
    {
        get => _height;
        set
        {
            double clamped = double.IsFinite(value) ? Math.Max(MinHeight, value) : DefaultHeight;
            if (Math.Abs(_height - clamped) > 1e-6) { _height = clamped; Changed?.Invoke(this, EventArgs.Empty); }
        }
    }

    /// <summary>Bounding rectangle synchronized with <see cref="X"/>, <see cref="Y"/>, <see cref="Width"/>, and <see cref="Height"/>.</summary>
    public Rect Bounds
    {
        get => new((float)_x, (float)_y, (float)_width, (float)_height);
        set => SetBounds(value.X, value.Y, value.Width, value.Height);
    }

    /// <summary>Stacking z-order relative to sibling floating cards.</summary>
    public int ZOrder
    {
        get => _zOrder;
        set { if (_zOrder != value) { _zOrder = value; Changed?.Invoke(this, EventArgs.Empty); } }
    }

    /// <summary>Whether this floating container is maximized within the workspace.</summary>
    public bool IsMaximized
    {
        get => _isMaximized;
        set { if (_isMaximized != value) { _isMaximized = value; Changed?.Invoke(this, EventArgs.Empty); } }
    }

    /// <summary>Presentation mode for this floating container.</summary>
    public DockFloatingMode Mode
    {
        get => _mode;
        set { if (_mode != value) { _mode = value; Changed?.Invoke(this, EventArgs.Empty); } }
    }

    /// <summary>Owning <see cref="DockWorkspace"/>, or null when detached.</summary>
    public DockWorkspace? Workspace { get; internal set; }

    /// <summary>Updates position and size atomically.</summary>
    public void SetBounds(double x, double y, double width, double height)
    {
        SetBoundsQuiet(x, y, width, height);
        Changed?.Invoke(this, EventArgs.Empty);
        Workspace?.NotifyNodeMutation(DockLayoutChangeKind.Resize);
    }

    internal void SetBoundsQuiet(double x, double y, double width, double height)
    {
        _x = double.IsFinite(x) ? x : _x;
        _y = double.IsFinite(y) ? y : _y;
        _width = double.IsFinite(width) ? Math.Max(MinWidth, width) : _width;
        _height = double.IsFinite(height) ? Math.Max(MinHeight, height) : _height;
    }

    internal void SetRootInternal(DockNode? value)
    {
        if (_root is not null && ReferenceEquals(_root.Owner, this))
        {
            _root.Owner = null;
        }
        _root = value;
        if (_root is not null)
        {
            _root.Owner = this;
        }
    }

    /// <summary>Raised when bounds, title, z-order, or root changes.</summary>
    public event EventHandler? Changed;
}
