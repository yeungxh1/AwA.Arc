using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// A grid of square tiles that bends toward the pointer like spacetime around a heavy mass
/// (1:1 port of <c>TKCode.Arc.GravityWell</c> + <c>GravityWellSimulation</c>).
/// Tiles near the critically damped gravitational well lean in, shrink, dim, and sink under
/// shallower neighbors on their own underdamped springs; a click, tap, Space, or Enter sends a
/// 900 px/s shockwave outward that kicks each tile once as its front passes and flashes its 2 px
/// accent ring. Animates with ZERO per-frame DOM rebuilds via imperative <see cref="Element.SetStyleOverride"/>
/// and <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/>.
/// </summary>
public sealed partial class GravityWell : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly string[] s_zStrings = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10"];

    // Deadbands matching TKCode.Arc GravityWellTile: skip sub-pixel repaints, snap cleanly at rest.
    private const double OffsetDeadband = 0.02;
    private const double ScaleDeadband = 0.0005;
    private const double OpacityDeadband = 0.002;
    private const double RingDeadband = 0.002;

    private readonly GravityWellSimulation _simulation = new();
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _gridRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Action<DrawingSurfacePaintContext> _paintRichOverlayCallback;
    private readonly Action<DrawingSurfacePaintContext> _paintStandaloneCallback;
    private readonly Action<Rect, float> _richLayoutChangedCallback;

    private Ref<Element>[] _tileRefs = [];
    private Ref<Element>[] _ringRefs = [];
    private double[] _centersX = [];
    private double[] _centersY = [];
    private double[] _shownX = [];
    private double[] _shownY = [];
    private double[] _shownScale = [];
    private double[] _shownOpacity = [];
    private int[] _shownZ = [];
    private double[] _shownRing = [];
    private int[] _drawOrder = [];
    private int _buildVersion;

    public GravityWell()
    {
        _paintRichOverlayCallback = ctx => PaintRichOverlay(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens());
        _paintStandaloneCallback = ctx => PaintStandalone(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens());
        _richLayoutChangedCallback = (_, _) => OnRichLayoutChanged();
    }

    private float _width = 440f;
    private float _height = 268f;
    private int _columns;
    private bool _hasExplicitWidth;
    private bool _hasExplicitColumns;

    private bool _richMode;
    private int _tileCount;
    private int _columnCount = 1;
    private double _tileSize;
    private int _current;
    private bool _keyboardFocused;
    private bool _pointerDownInside;

    private int _builtStandaloneCols;
    private int _builtStandaloneRows;
    private float _builtStandaloneW;
    private float _builtStandaloneH;
    private double _builtStandaloneGap;

    private TimeSpan _lastTickTime;
    private IDisposable? _timer;

    /// <summary>
    /// Optional width in logical pixels (defaults to 440 in standalone mode; when <see cref="Children"/>
    /// are provided, fills its container width unless explicitly set).
    /// </summary>
    public float Width
    {
        get => _width;
        set
        {
            _width = value;
            _hasExplicitWidth = true;
        }
    }

    /// <summary>
    /// Optional height in logical pixels for standalone mode (default 268). When <see cref="Children"/>
    /// are provided, height is determined naturally by the square tile rows.
    /// </summary>
    public float Height
    {
        get => _height;
        set => _height = value;
    }

    /// <summary>
    /// Fixed column count; 0 (the default with <see cref="Children"/>) fits as many columns as
    /// <see cref="MinTileSize"/> allows (CSS <c>repeat(auto-fill, minmax(MinTileSize, 1fr))</c>).
    /// </summary>
    public int Columns
    {
        get => _columns;
        set
        {
            _columns = value;
            _hasExplicitColumns = true;
        }
    }

    /// <summary>Row count in standalone fallback mode when no <see cref="Children"/> are provided (default 4).</summary>
    public int Rows { get; set; } = 4;

    /// <summary>Smallest tile width in logical pixels when <see cref="Columns"/> is 0 (default 56).</summary>
    public double MinTileSize { get; set; } = 56.0;

    /// <summary>Gap between adjacent tiles in logical pixels (default 8).</summary>
    public double Gap { get; set; } = 8.0;

    /// <summary>Reach of the gravitational well in logical pixels (default 150).</summary>
    public double Radius { get; set; } = 150.0;

    /// <summary>Pull strength multiplier, 0 to about 1.5 (default 1.0).</summary>
    public double Strength { get; set; } = 1.0;

    /// <summary>Corner radius of each tile in logical pixels (default 12, matching <c>RadiusStep12</c>).</summary>
    public float TileCornerRadius { get; set; } = 12f;

    /// <summary>Accessible name of the gravity well grid (default "Gravity well").</summary>
    public string Label { get; set; } = "Gravity well";

    /// <summary>Arbitrary child nodes; each child becomes one square tile in the gravity well grid.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Invoked whenever a shockwave pulse originates at a point in the grid.</summary>
    public Action<Point>? OnPulsed { get; set; }

    /// <summary>Typed event callback invoked whenever a shockwave pulse originates in the grid.</summary>
    public Action<GravityWellPulseEventArgs>? OnPulse { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to the active theme's <see cref="ArcMotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional inline CSS styles appended onto the root container.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The tile index the keyboard well currently sits on.</summary>
    public int CurrentIndex => _current;

    /// <summary>Number of columns in the current grid arrangement.</summary>
    public int ColumnCount => _columnCount;

    /// <summary>Side length of a single square tile in logical pixels.</summary>
    public double TileSize => _tileSize;

    internal GravityWellSimulation Simulation => _simulation;

    /// <summary>
    /// Sends a shockwave from <paramref name="origin"/> (in the grid's local coordinates), as a click
    /// there would, and invokes <see cref="OnPulsed"/> and <see cref="OnPulse"/>.
    /// </summary>
    public void Pulse(Point origin)
    {
        EnsureGeometrySynced();
        PulseAt(origin);
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
        _pointerDownInside = false;
    }

    protected override Node Build()
    {
        _simulation.Radius = double.IsFinite(Radius) ? Math.Max(1.0, Radius) : 150.0;
        _simulation.Strength = double.IsFinite(Strength) ? Math.Max(0.0, Strength) : 1.0;

        var motion = EffectiveMotionLevel();
        bool canMove = motion == ArcMotionLevel.Full;
        if (_simulation.CanMove != canMove)
        {
            _simulation.CanMove = canMove;
            if (!canMove)
            {
                _simulation.Rest(clearRings: motion == ArcMotionLevel.Off);
                if (IsMounted)
                {
                    ApplyCurrentPoses(force: true);
                }
            }
        }

        if (Children is { Count: > 0 } children)
        {
            _richMode = true;
            return BuildRichGrid(children);
        }

        _richMode = false;
        return BuildStandaloneCanvas();
    }

    private Node BuildRichGrid(NodeList children)
    {
        int count = children.Count;
        _tileCount = count;
        EnsureTileSlots(count);
        _current = Math.Clamp(_current, 0, Math.Max(0, count - 1));

        double gap = double.IsFinite(Gap) ? Math.Max(0.0, Gap) : 8.0;
        double minTile = double.IsFinite(MinTileSize) ? Math.Max(1.0, MinTileSize) : 56.0;
        float tileRadius = float.IsFinite(TileCornerRadius) ? MathF.Max(0f, TileCornerRadius) : 12f;
        float ringRadius = tileRadius > 0f ? tileRadius + 2f : 0f;

        string gridColsCss = _columns > 0
            ? FormattableString.Invariant($"repeat({_columns}, minmax(0, 1fr))")
            : FormattableString.Invariant($"repeat(auto-fill, minmax({minTile:0.##}px, 1fr))");

        var tokens = ArcThemeManager.Tokens;
        string accentCss = ArcSpecialParts.CssColor(tokens.Accent);
        string ringStyle = FormattableString.Invariant(
            $"position:absolute;inset:-2px;border:2px solid {accentCss};border-radius:{ringRadius:0.##}px;opacity:0;pointer-events:none;box-sizing:border-box;");
        string clipperStyle = FormattableString.Invariant(
            $"width:100%;height:100%;border-radius:{tileRadius:0.##}px;overflow:hidden;");

        var tileNodes = new NodeList(count);
        for (int i = 0; i < count; i++)
        {
            var ringEl = new Div
            {
                Ref = _ringRefs[i],
                Class = "pointer-events-none",
                Style = ringStyle,
            };
            ringEl.Attributes["data-slot"] = "arc-gravity-well-ring";
            ringEl.Attributes["aria-hidden"] = "true";

            var clipper = new Div
            {
                Class = "w-full h-full overflow-hidden bg-surface-muted",
                Style = clipperStyle,
                Children = [children[i]],
            };
            clipper.Attributes["data-slot"] = "arc-gravity-well-tile-content";

            var tile = new Div
            {
                Ref = _tileRefs[i],
                Class = "relative w-full select-none",
                Style = "aspect-ratio:1 / 1;transform-origin:50% 50%;overflow:visible;z-index:10;",
                Children = [clipper, ringEl],
            };
            tile.Attributes["data-slot"] = "arc-gravity-well-tile";
            tile.Attributes["data-index"] = i.ToString(CultureInfo.InvariantCulture);
            tileNodes.Add(tile);
        }

        var grid = new Div
        {
            Ref = _gridRef,
            Class = "w-full",
            Style = FormattableString.Invariant(
                $"display:grid;grid-template-columns:{gridColsCss};gap:{gap:0.##}px;overflow:visible;"),
            Children = tileNodes,
        };
        grid.Attributes["data-slot"] = "arc-gravity-well-grid";

        var overlay = new DrawingSurface(_paintRichOverlayCallback)
        {
            Ref = _surfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none",
            Style = "position:absolute;inset:0;width:100%;height:100%;z-index:20;pointer-events:none;",
            OnContentBoxChanged = _richLayoutChangedCallback,
        };
        overlay.Attributes["data-slot"] = "arc-gravity-well-overlay";
        overlay.Attributes["aria-hidden"] = "true";

        // Visual overrides survive rebuilds and stay on reused elements, so re-apply poses after every build.
        _buildVersion++;
        UseEffect(() =>
        {
            ApplyRichPoses(force: true);
            return null;
        }, _buildVersion);

        string rootWidthStyle = _hasExplicitWidth && float.IsFinite(_width) && _width > 0f
            ? FormattableString.Invariant($"width:{_width:0.##}px;")
            : "width:100%;";
        string rootStyle = string.IsNullOrWhiteSpace(Style)
            ? $"position:relative;overflow:visible;outline:none;{rootWidthStyle}"
            : $"position:relative;overflow:visible;outline:none;{rootWidthStyle}{Style}";

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Group,
            AriaLabel = Label,
            TabIndex = 0,
            Style = rootStyle,
            OnPointerMove = HandlePointerMove,
            OnPointerDown = HandlePointerDown,
            OnPointerUp = HandlePointerUp,
            OnPointerLeave = HandlePointerLeave,
            OnFocus = HandleFocus,
            OnBlur = HandleBlur,
            OnKeyDown = HandleKeyDown,
            Children = [grid, overlay],
        };
        root.Attributes["aria-roledescription"] = "gravity well";

        return ArcSpecialParts.Style(
            root,
            "arc-gravity-well",
            "block relative select-none outline-none",
            Class,
            Rest);
    }

    private Node BuildStandaloneCanvas()
    {
        float w = float.IsFinite(_width) ? MathF.Max(160f, _width) : 440f;
        float h = float.IsFinite(_height) ? MathF.Max(120f, _height) : 268f;
        int cols = _hasExplicitColumns && _columns > 0 ? Math.Clamp(_columns, 1, 16) : 6;
        int rows = Math.Clamp(Rows, 1, 12);
        double gap = double.IsFinite(Gap) ? Math.Clamp(Gap, 0.0, 28.0) : 8.0;

        EnsureStandaloneGrid(w, h, cols, rows, gap);

        var surface = new DrawingSurface(_paintStandaloneCallback)
        {
            Ref = _surfaceRef,
            Width = w,
            Height = h,
            ClipToBounds = false,
            TabIndex = 0,
            Role = Role.Group,
            AriaLabel = Label,
            Class = "block cursor-crosshair select-none outline-none rounded-panel",
            Style = FormattableString.Invariant($"width:{w:0.##}px;height:{h:0.##}px;"),
            OnPointerMove = HandlePointerMove,
            OnPointerDown = HandlePointerDown,
            OnPointerUp = HandlePointerUp,
            OnPointerLeave = HandlePointerLeave,
            OnFocus = HandleFocus,
            OnBlur = HandleBlur,
            OnKeyDown = HandleKeyDown,
        };
        surface.Attributes["data-slot"] = "arc-gravity-well-canvas";
        surface.Attributes["aria-roledescription"] = "gravity well";

        var pulseBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
            OnClick = _ => PulseAt(new Point(w * 0.5f, h * 0.5f)),
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Zap, "size-3 text-accent pointer-events-none"),
                new UIText("Pulse"),
            ],
        };
        pulseBtn.Attributes["type"] = "button";
        pulseBtn.Attributes["data-slot"] = "arc-gravity-well-pulse";

        var footer = new Div
        {
            Class = "flex items-center justify-between gap-2 text-xs text-muted",
            Style = FormattableString.Invariant($"width:{w:0.##}px;"),
            Children =
            [
                new UIText("Move pointer to bend tiles · click or Space for a shockwave"),
                pulseBtn,
            ],
        };

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Group,
            AriaLabel = Label,
            Style = Style ?? "",
            Children =
            [
                new Div
                {
                    Class = "rounded-panel border border-border bg-surface p-2 shadow-resting",
                    Style = "overflow:visible;",
                    Children = [surface],
                },
                footer,
            ],
        };
        root.Attributes["aria-roledescription"] = "gravity well";

        return ArcSpecialParts.Style(
            root,
            "arc-gravity-well",
            "inline-flex flex-col gap-2.5 rounded-surface border border-border bg-surface-raised p-3.5 text-foreground shadow-raised",
            Class,
            Rest);
    }

    private void EnsureTileSlots(int count)
    {
        if (_tileRefs.Length == count)
        {
            return;
        }
        _tileRefs = new Ref<Element>[count];
        _ringRefs = new Ref<Element>[count];
        _centersX = new double[count];
        _centersY = new double[count];
        _shownX = new double[count];
        _shownY = new double[count];
        _shownScale = new double[count];
        _shownOpacity = new double[count];
        _shownZ = new int[count];
        _shownRing = new double[count];
        for (int i = 0; i < count; i++)
        {
            _tileRefs[i] = new Ref<Element>();
            _ringRefs[i] = new Ref<Element>();
            _shownScale[i] = 1.0;
            _shownOpacity[i] = 1.0;
            _shownZ[i] = 10;
        }
    }

    private void EnsureStandaloneGrid(float w, float h, int cols, int rows, double gap)
    {
        if (_builtStandaloneCols == cols
            && _builtStandaloneRows == rows
            && MathF.Abs(_builtStandaloneW - w) < 0.5f
            && MathF.Abs(_builtStandaloneH - h) < 0.5f
            && Math.Abs(_builtStandaloneGap - gap) < 0.1)
        {
            return;
        }

        _builtStandaloneCols = cols;
        _builtStandaloneRows = rows;
        _builtStandaloneW = w;
        _builtStandaloneH = h;
        _builtStandaloneGap = gap;

        float fGap = (float)gap;
        float pad = 10f;
        float availW = MathF.Max(32f, w - pad * 2f - fGap * (cols - 1));
        float availH = MathF.Max(32f, h - pad * 2f - fGap * (rows - 1));
        float tile = MathF.Max(16f, MathF.Min(availW / cols, availH / rows));

        _columnCount = cols;
        _tileSize = tile;

        float totalW = cols * tile + (cols - 1) * fGap;
        float totalH = rows * tile + (rows - 1) * fGap;
        float startX = (w - totalW) * 0.5f + tile * 0.5f;
        float startY = (h - totalH) * 0.5f + tile * 0.5f;

        int count = cols * rows;
        _tileCount = count;
        _centersX = new double[count];
        _centersY = new double[count];
        _drawOrder = new int[count];

        int idx = 0;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                _centersX[idx] = startX + c * (tile + fGap);
                _centersY[idx] = startY + r * (tile + fGap);
                _drawOrder[idx] = idx;
                idx++;
            }
        }

        _simulation.SetTiles(_centersX, _centersY);
        _current = Math.Clamp(_current, 0, Math.Max(0, count - 1));
    }

    private void OnRichLayoutChanged()
    {
        if (!_richMode || !IsMounted)
        {
            return;
        }
        SyncRichGeometry();
        ApplyRichPoses(force: false);
    }

    private void EnsureGeometrySynced()
    {
        if (!_richMode)
        {
            return;
        }
        SyncRichGeometry();
    }

    private void SyncRichGeometry()
    {
        if (_gridRef.Current is not { } gridEl || _tileRefs.Length == 0)
        {
            return;
        }

        var gridRect = gridEl.BoundingRect;
        if (!gridRect.IsFinite || gridRect.Width <= 0f)
        {
            return;
        }

        int count = _tileRefs.Length;
        if (_centersX.Length != count)
        {
            _centersX = new double[count];
            _centersY = new double[count];
        }

        double firstTop = double.NaN;
        int firstRowCount = 0;
        double measuredTile = 0.0;

        for (int i = 0; i < count; i++)
        {
            var tileEl = _tileRefs[i].Current;
            if (tileEl is null)
            {
                continue;
            }
            var r = tileEl.BoundingRect;
            if (!r.IsFinite || r.Width <= 0f)
            {
                continue;
            }
            if (i == 0)
            {
                firstTop = r.Top;
                measuredTile = r.Width;
            }
            if (!double.IsNaN(firstTop) && Math.Abs(r.Top - firstTop) < 1.5)
            {
                firstRowCount++;
            }
            _centersX[i] = (r.Left - gridRect.Left) + r.Width * 0.5;
            _centersY[i] = (r.Top - gridRect.Top) + r.Height * 0.5;
        }

        double gap = double.IsFinite(Gap) ? Math.Max(0.0, Gap) : 8.0;
        double minTile = double.IsFinite(MinTileSize) ? Math.Max(1.0, MinTileSize) : 56.0;
        _columnCount = firstRowCount > 0
            ? firstRowCount
            : GravityWellSimulation.ColumnsFor(gridRect.Width, _columns, minTile, gap);
        _tileSize = measuredTile > 0.0
            ? measuredTile
            : Math.Max(0.0, (gridRect.Width - (_columnCount - 1) * gap) / _columnCount);

        _simulation.SetTiles(_centersX, _centersY);
        _current = Math.Clamp(_current, 0, Math.Max(0, count - 1));
    }

    private void HandlePointerMove(PointerEvent e)
    {
        // Touch pulls the well only while pressed so vertical scrolling continues uninterrupted.
        if (e.PointerType != PointerType.Mouse && !e.Buttons.HasFlag(PointerButtons.Left))
        {
            return;
        }
        EnsureGeometrySynced();
        var pt = ToGridPoint(e);
        _simulation.Aim(pt.X, pt.Y, _simulation.IsAbsent);
        Wake();
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left && !e.Buttons.HasFlag(PointerButtons.Left))
        {
            return;
        }
        _pointerDownInside = true;
        EnsureGeometrySynced();
        var pt = ToGridPoint(e);
        _simulation.Aim(pt.X, pt.Y, _simulation.IsAbsent);
        PulseAt(pt);
    }

    private void HandlePointerUp(PointerEvent e)
    {
        _pointerDownInside = false;
        if (e.PointerType != PointerType.Mouse)
        {
            Release();
        }
    }

    private void HandlePointerLeave(PointerEvent _)
    {
        _pointerDownInside = false;
        Release();
    }

    private void HandleFocus(FocusEvent _)
    {
        EnsureGeometrySynced();
        var focusEl = _richMode ? _rootRef.Current : _surfaceRef.Current;
        bool isPointerFocus = _pointerDownInside;
        _pointerDownInside = false;

        bool focusVisible = !isPointerFocus && focusEl is not null && focusEl.States.HasFlag(PseudoStates.FocusVisible);
        _keyboardFocused = focusVisible;

        // Keyboard Tab places the well on the current tile; pointer clicks already aim at the pointer.
        if (!isPointerFocus && focusVisible)
        {
            AimAtTile(_current);
        }
        InvalidateSurface();
    }

    private void HandleBlur(FocusEvent _)
    {
        _keyboardFocused = false;
        _pointerDownInside = false;
        InvalidateSurface();
        Release();
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented)
        {
            return;
        }
        EnsureGeometrySynced();
        int count = _centersX.Length;
        if (count == 0)
        {
            return;
        }

        int columns = Math.Max(1, _columnCount);
        int? delta = null;
        if (e.Key == "ArrowLeft" || e.PhysicalKey == PhysicalKey.ArrowLeft) delta = -1;
        else if (e.Key == "ArrowRight" || e.PhysicalKey == PhysicalKey.ArrowRight) delta = 1;
        else if (e.Key == "ArrowUp" || e.PhysicalKey == PhysicalKey.ArrowUp) delta = -columns;
        else if (e.Key == "ArrowDown" || e.PhysicalKey == PhysicalKey.ArrowDown) delta = columns;
        else if (e.Key == "Home" || e.PhysicalKey == PhysicalKey.Home) delta = -count;
        else if (e.Key == "End" || e.PhysicalKey == PhysicalKey.End) delta = count;

        if (delta is { } step)
        {
            e.PreventDefault();
            _keyboardFocused = true;
            AimAtTile(Math.Clamp(_current + step, 0, count - 1));
            InvalidateSurface();
            return;
        }

        if (e.Key is " " or "Space" or "Enter" || e.PhysicalKey is PhysicalKey.Space or PhysicalKey.Enter)
        {
            e.PreventDefault();
            if (_simulation.IsAbsent)
            {
                AimAtTile(_current);
            }
            int idx = Math.Clamp(_current, 0, count - 1);
            PulseAt(new Point((float)_centersX[idx], (float)_centersY[idx]));
        }
    }

    private void AimAtTile(int index)
    {
        if (_centersX.Length == 0)
        {
            return;
        }
        _current = Math.Clamp(index, 0, _centersX.Length - 1);
        _simulation.Aim(_centersX[_current], _centersY[_current], _simulation.IsAbsent);
        Wake();
    }

    private void PulseAt(Point origin)
    {
        var motion = EffectiveMotionLevel();
        if (motion != ArcMotionLevel.Off)
        {
            _simulation.CanMove = motion == ArcMotionLevel.Full;
            _simulation.Pulse(origin.X, origin.Y);
            Wake();
        }
        OnPulsed?.Invoke(origin);
        OnPulse?.Invoke(new GravityWellPulseEventArgs(origin));
    }

    private void Release()
    {
        _simulation.Release();
        Wake();
    }

    private ArcMotionLevel EffectiveMotionLevel() => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private void Wake()
    {
        var motion = EffectiveMotionLevel();
        if (motion == ArcMotionLevel.Off)
        {
            _simulation.CanMove = false;
            _simulation.Rest(clearRings: true);
            ApplyCurrentPoses(force: true);
            return;
        }

        _simulation.CanMove = motion == ArcMotionLevel.Full;
        if (!_simulation.CanMove)
        {
            // Keep rings alive in Reduced motion; only clear tile displacement/scale/depth.
            for (int i = 0; i < _simulation.Count; i++)
            {
                if (_simulation.OffsetX(i) != 0.0 || _simulation.OffsetY(i) != 0.0 || _simulation.Scale(i) != 1.0)
                {
                    _simulation.Rest(clearRings: false);
                    break;
                }
            }
        }

        if (_timer is not null || Root?.Clock is null)
        {
            return;
        }
        _lastTickTime = Root.Clock.Now;
        _timer = Root.Clock.Schedule(s_frameInterval, Step);
    }

    private void Step()
    {
        _timer = null;
        if (!IsMounted)
        {
            return;
        }

        var motion = EffectiveMotionLevel();
        if (motion == ArcMotionLevel.Off)
        {
            _simulation.CanMove = false;
            _simulation.Rest(clearRings: true);
            ApplyCurrentPoses(force: true);
            return;
        }

        _simulation.CanMove = motion == ArcMotionLevel.Full;
        _simulation.Radius = double.IsFinite(Radius) ? Math.Max(1.0, Radius) : 150.0;
        _simulation.Strength = double.IsFinite(Strength) ? Math.Max(0.0, Strength) : 1.0;

        double dt = 1.0 / 60.0;
        if (Root?.Clock is { } clock)
        {
            double elapsed = (clock.Now - _lastTickTime).TotalSeconds;
            _lastTickTime = clock.Now;
            if (elapsed > 0.0001)
            {
                dt = elapsed;
            }
        }

        bool moving = _simulation.Step(dt);
        ApplyCurrentPoses(force: false);

        if (moving && Root?.Clock is not null)
        {
            _timer = Root.Clock.Schedule(s_frameInterval, Step);
        }
    }

    private void ApplyCurrentPoses(bool force)
    {
        if (_richMode)
        {
            ApplyRichPoses(force);
        }
        else
        {
            InvalidateSurface();
        }
    }

    private void ApplyRichPoses(bool force)
    {
        int count = Math.Min(_tileRefs.Length, _simulation.Count);
        for (int i = 0; i < count; i++)
        {
            var tileEl = _tileRefs[i].Current;
            if (tileEl is null)
            {
                continue;
            }

            double ox = _simulation.OffsetX(i);
            double oy = _simulation.OffsetY(i);
            double sc = _simulation.Scale(i);
            double op = _simulation.Opacity(i);
            int z = _simulation.ZIndex(i);
            double ring = _simulation.Ring(i);

            bool atRest = ox == 0.0 && oy == 0.0 && sc == 1.0;
            bool transformDirty = force
                || (atRest && (_shownX[i] != 0.0 || _shownY[i] != 0.0 || _shownScale[i] != 1.0))
                || Math.Abs(ox - _shownX[i]) >= OffsetDeadband
                || Math.Abs(oy - _shownY[i]) >= OffsetDeadband
                || Math.Abs(sc - _shownScale[i]) >= ScaleDeadband;
            bool opacityDirty = force
                || (op != _shownOpacity[i] && (op >= 1.0 || Math.Abs(op - _shownOpacity[i]) >= OpacityDeadband));

            if (transformDirty || opacityDirty)
            {
                if (transformDirty)
                {
                    _shownX[i] = ox;
                    _shownY[i] = oy;
                    _shownScale[i] = sc;
                }
                if (opacityDirty)
                {
                    _shownOpacity[i] = op;
                }

                double sx = _shownX[i];
                double sy = _shownY[i];
                double ssc = _shownScale[i];
                double sop = _shownOpacity[i];

                if (sx == 0.0 && sy == 0.0 && ssc == 1.0 && sop >= 1.0)
                {
                    tileEl.ClearVisualOverride();
                }
                else
                {
                    tileEl.SetVisualOverride(new VisualProps
                    {
                        TranslateX = (float)sx,
                        TranslateY = (float)sy,
                        ScaleX = (float)ssc,
                        ScaleY = (float)ssc,
                        Opacity = (float)sop,
                    });
                }
            }

            if (force || z != _shownZ[i])
            {
                _shownZ[i] = z;
                string zStr = (uint)z < (uint)s_zStrings.Length
                    ? s_zStrings[z]
                    : z.ToString(CultureInfo.InvariantCulture);
                tileEl.SetStyleOverride("z-index", zStr);
            }

            if (_ringRefs[i].Current is { } ringEl)
            {
                if (force || (ring != _shownRing[i] && (ring <= 0.0 || Math.Abs(ring - _shownRing[i]) >= RingDeadband)))
                {
                    _shownRing[i] = ring;
                    ringEl.SetStyleOverride("opacity", ring <= 0.0 ? "0" : ring.ToString("0.###", CultureInfo.InvariantCulture));
                }
            }
        }
    }

    private void InvalidateSurface()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void PaintRichOverlay(DrawingContext dc, Rect rect, ArcDesignTokens tokens)
    {
        if (!_keyboardFocused || rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }

        // Exact TKCode.Arc GravityWellTheme focus ring: 2px FocusRing border 4px outside the grid.
        float r = float.IsFinite(TileCornerRadius) ? MathF.Max(0f, TileCornerRadius) : 12f;
        float focusRadius = r > 0f ? r + 4f : 0f;
        var focusRect = new Rect(rect.Left - 4f, rect.Top - 4f, rect.Width + 8f, rect.Height + 8f);
        dc.StrokeRoundRect(new RoundRect(focusRect, focusRadius), tokens.FocusRing, new Stroke(2f));
    }

    private void PaintStandalone(DrawingContext dc, Rect rect, ArcDesignTokens tokens)
    {
        int count = _simulation.Count;
        if (count == 0 || _drawOrder.Length != count)
        {
            return;
        }

        float ox = rect.Left;
        float oy = rect.Top;
        float tileSide = (float)_tileSize;
        float baseCorner = float.IsFinite(TileCornerRadius) ? MathF.Max(0f, TileCornerRadius) : 12f;

        // Sort by ascending ZIndex (deepest tiles paint first and slide under shallower neighbors).
        for (int i = 0; i < count; i++)
        {
            _drawOrder[i] = i;
        }
        Array.Sort(_drawOrder, (a, b) =>
        {
            int cmp = _simulation.ZIndex(a).CompareTo(_simulation.ZIndex(b));
            return cmp != 0 ? cmp : a.CompareTo(b);
        });

        for (int k = 0; k < count; k++)
        {
            int i = _drawOrder[k];
            float sc = Math.Clamp((float)_simulation.Scale(i), 0.35f, 1.35f);
            float op = Math.Clamp((float)_simulation.Opacity(i), 0f, 1f);
            float ring = Math.Clamp((float)_simulation.Ring(i), 0f, 1f);

            float sz = tileSide * sc;
            float cx = ox + (float)_simulation.HomeX(i) + (float)_simulation.OffsetX(i);
            float cy = oy + (float)_simulation.HomeY(i) + (float)_simulation.OffsetY(i);
            var tileRect = new Rect(cx - sz * 0.5f, cy - sz * 0.5f, sz, sz);
            float cr = MathF.Min(baseCorner * sc, sz * 0.45f);
            var rr = new RoundRect(tileRect, cr);

            // Clean tactile square tile tinted subtly with the Arc surface palette
            Color baseFill = tokens.SurfaceMuted;
            Color fill = ArcSpecialParts.LerpColor(baseFill, tokens.SurfaceRaised, 0.35f);
            dc.FillRoundRect(rr, ArcSpecialParts.WithAlpha(fill, op));
            dc.StrokeRoundRect(rr, ArcSpecialParts.WithAlpha(tokens.Border, op * 0.85f), new Stroke(1f));

            // Minimalist centered palette swatch dot
            Color swatch = ArcSpecialParts.SeriesColor(tokens, i);
            float dotR = MathF.Max(3f, sz * 0.14f);
            ArcSpecialParts.DrawCircle(dc, cx, cy, dotR, ArcSpecialParts.WithAlpha(swatch, op * 0.82f));

            // 2px outer accent shockwave ring (2px outside the tile, matching GravityWellTile PART_Ring)
            if (ring > 0.005f)
            {
                float outset = 2f * sc;
                var ringRect = new Rect(
                    tileRect.Left - outset,
                    tileRect.Top - outset,
                    tileRect.Width + outset * 2f,
                    tileRect.Height + outset * 2f);
                float ringCr = cr > 0f ? cr + outset : 0f;
                dc.StrokeRoundRect(
                    new RoundRect(ringRect, ringCr),
                    ArcSpecialParts.WithAlpha(tokens.Accent, ring * op),
                    new Stroke(2f * sc));
            }
        }

        if (_keyboardFocused)
        {
            float focusRadius = baseCorner > 0f ? baseCorner + 4f : 0f;
            var focusRect = new Rect(rect.Left - 4f, rect.Top - 4f, rect.Width + 8f, rect.Height + 8f);
            dc.StrokeRoundRect(new RoundRect(focusRect, focusRadius), tokens.FocusRing, new Stroke(2f));
        }
    }

    private Point ToGridPoint(PointerEvent e)
    {
        var reference = _richMode ? (_gridRef.Current ?? _rootRef.Current) : _surfaceRef.Current;
        if (reference is null)
        {
            return e.Position;
        }
        var b = reference.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f)
        {
            b = reference.GetBoundingClientRect();
        }
        return new Point(e.Position.X - b.Left, e.Position.Y - b.Top);
    }
}
