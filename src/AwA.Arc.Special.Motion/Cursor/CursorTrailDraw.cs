using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Active drawing tool for <see cref="CursorTrailDraw"/>.</summary>
public enum CursorTrailDrawTool
{
    /// <summary>Ink that stays on the board; rough shapes snap clean when snapping is on.</summary>
    Pen,

    /// <summary>A pointer that leaves a short trail which fades on its own; nothing is added to the board.</summary>
    Laser,
}

/// <summary>Recognized or freehand geometry type on a <see cref="CursorTrailDraw"/> board.</summary>
public enum CursorTrailDrawShape
{
    /// <summary>Freehand ink, kept as drawn.</summary>
    Stroke,

    /// <summary>A straight line (two points).</summary>
    Line,

    /// <summary>A circle (its outline as points).</summary>
    Circle,

    /// <summary>An ellipse (its outline as points).</summary>
    Ellipse,

    /// <summary>A rectangle (four corners).</summary>
    Rectangle,

    /// <summary>A square (four corners).</summary>
    Square,

    /// <summary>A triangle (three corners).</summary>
    Triangle,

    /// <summary>Any other four-sided shape (four corners).</summary>
    Quad,
}

/// <summary>Reason the items on a <see cref="CursorTrailDraw"/> board changed.</summary>
public enum CursorTrailDrawChange
{
    /// <summary>A freehand stroke landed.</summary>
    Added,

    /// <summary>A stroke landed and snapped to a clean shape.</summary>
    Snapped,

    /// <summary>A snapped shape went back to the stroke as drawn.</summary>
    KeptAsDrawn,

    /// <summary>The last item was removed.</summary>
    Undone,

    /// <summary>Every item was removed.</summary>
    Cleared,
}

/// <summary>
/// One committed stroke or snapped geometric shape on <see cref="CursorTrailDraw"/>.
/// Coordinates are board units: the board is always 1000 units wide so saved sketches scale cleanly.
/// </summary>
public sealed record CursorTrailDrawItem(
    string Id,
    CursorTrailDrawShape Shape,
    string InkId,
    double Width,
    IReadOnlyList<Point> Points);

/// <summary>
/// Ink swatch definition for <see cref="CursorTrailDraw"/>.
/// Without <see cref="Color"/>, an ink named <c>accent</c> uses the board accent, <c>red</c> uses danger,
/// and any other ink uses the theme foreground.
/// </summary>
public sealed record CursorTrailDrawInk(string Id, string Label, Color? Color = null)
{
    /// <summary>Whether this ink can be picked in the toolbar (default true).</summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>Whether this ink is shown in the toolbar (default true). Items drawn with a hidden ink keep their color.</summary>
    public bool IsVisible { get; init; } = true;
}

/// <summary>
/// Interactive whiteboard for quick sketches and live walkthroughs (1:1 port of <c>TKCode.Arc.CursorTrailDraw</c>).
/// Ink follows the pointer with sub-stepped exponential smoothing and takes its width from pen pressure or
/// pointer velocity (thinning with speed and tapering at both ends); the laser pointer leaves a thinning,
/// self-fading trail; and rough circles, ellipses, rectangles, squares, triangles, quads, and straight lines
/// spring into clean shapes on release with a floating chip offering "Keep original".
/// All per-frame animation renders directly onto <see cref="DrawingSurface"/> via <c>InvalidatePaint()</c>
/// with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class CursorTrailDraw : Component
{
    /// <summary>Board width in logical board units; heights follow the stage aspect ratio.</summary>
    public const double UnitsWide = 1000.0;

    private const double SubStep = 0.004;
    private const double PressureTime = 0.035;
    private const double StartTaperPx = 14.5;
    private const double EndTaperPx = 18.0;
    private const double SampleSpacingPx = 0.75;
    private const double SnapSwap = 0.68;
    private const double KeySpeedPx = 340.0;
    private const double KeySlowPx = 110.0;
    private const double FadeSeconds = 0.15;
    private const int MorphSamples = 96;
    private const double MinimumSnapPx = 24.0;
    private const double ChipEnterOpacityDuration = 0.30;
    private const double ChipExitOpacityDuration = 0.15;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly SpringSpec s_morphSpring = SpringSpec.FromPhysical(270.0, 19.1);
    private static readonly SpringSpec s_chipLiftSpring = SpringSpec.FromPhysical(644.0, 50.0);

    private static readonly CursorTrailDrawInk[] s_defaultInks =
    [
        new("ink", "Ink"),
        new("accent", "Accent"),
        new("red", "Red"),
    ];

    private readonly record struct LaserPoint(BoardPoint At, double Time);

    /// <summary>A snapping (or un-snapping) shape whose resampled points travel on one spring.</summary>
    internal sealed class Morph
    {
        private BoardPoint[] _from = [];
        private BoardPoint[] _to = [];
        private double[] _fromWidths = [];
        private double[] _toWidths = [];
        private BoardPoint[] _points = [];
        private double[] _widths = [];

        public double Time { get; set; }

        public bool ToClean { get; private set; }

        public static Morph Create(
            BoardPoint[] from,
            BoardPoint[] to,
            double[] fromWidths,
            double[] toWidths,
            bool toClean) => new()
        {
            _from = from,
            _to = to,
            _fromWidths = fromWidths,
            _toWidths = toWidths,
            _points = new BoardPoint[from.Length],
            _widths = new double[from.Length],
            ToClean = toClean,
        };

        /// <summary>Spring progress from 0 to 1 (overshooting about 10%).</summary>
        public double Progress => 1.0 + SpringSolver.Evaluate(s_morphSpring, -1.0, 0.0, Time).Displacement;

        public BoardPoint[] Current()
        {
            double s = Progress;
            for (int i = 0; i < _points.Length; i++)
            {
                _points[i] = new BoardPoint(
                    _from[i].X + (_to[i].X - _from[i].X) * s,
                    _from[i].Y + (_to[i].Y - _from[i].Y) * s);
            }
            return _points;
        }

        public double[] CurrentWidths()
        {
            double s = Math.Clamp(Progress, 0.0, 1.0);
            for (int i = 0; i < _widths.Length; i++)
            {
                _widths[i] = _fromWidths[i] + (_toWidths[i] - _fromWidths[i]) * s;
            }
            return _widths;
        }
    }

    /// <summary>One item on the board with its samples, widths, optional clean shape, morph state, and cached paths.</summary>
    internal sealed class BoardItem
    {
        public string Id { get; init; } = string.Empty;
        public CursorTrailDrawShape Shape { get; set; }
        public string InkId { get; init; } = string.Empty;
        public double Width { get; init; }
        public List<BoardPoint> Samples { get; init; } = new();
        public List<double> Widths { get; init; } = new();
        public CursorTrailDrawCleanShape? Clean { get; set; }
        public Morph? Morph { get; set; }
        public bool Removing { get; set; }
        public double Fade { get; set; } = 1.0;
        public VectorPath? InkPath { get; set; }
        public VectorPath? CleanPath { get; set; }

        public void Invalidate()
        {
            InkPath = null;
            CleanPath = null;
        }

        public CursorTrailDrawItem ToPublic()
        {
            Point[] points;
            if (Clean is { } clean)
            {
                BoardPoint[] center = clean.Centerline(48);
                points = new Point[center.Length];
                for (int i = 0; i < center.Length; i++)
                {
                    points[i] = center[i].ToPoint();
                }
            }
            else
            {
                points = new Point[Samples.Count];
                for (int i = 0; i < Samples.Count; i++)
                {
                    points[i] = Samples[i].ToPoint();
                }
            }

            double width = Clean is not null
                ? Width
                : (Widths.Count > 0 ? Widths.Average() : Width);
            return new CursorTrailDrawItem(Id, Shape, InkId, width, points);
        }

        public static BoardItem FromPublic(CursorTrailDrawItem item)
        {
            var points = new List<BoardPoint>(item.Points.Count);
            for (int i = 0; i < item.Points.Count; i++)
            {
                points.Add(BoardPoint.From(item.Points[i]));
            }
            CursorTrailDrawCleanShape? clean = null;
            if (item.Shape != CursorTrailDrawShape.Stroke && points.Count > 0)
            {
                clean = CursorTrailDrawRecognizer.FromPoints(item.Shape, points);
            }
            var widths = new List<double>(points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                widths.Add(item.Width);
            }
            return new BoardItem
            {
                Id = item.Id,
                Shape = item.Shape,
                InkId = item.InkId,
                Width = item.Width,
                Samples = points,
                Widths = widths,
                Clean = clean,
            };
        }
    }

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _hintRef = new();
    private readonly Ref<Element> _chipRef = new();
    private readonly Ref<Element> _toolbarRowRef = new();

    private readonly State<CursorTrailDrawTool> _tool = new(CursorTrailDrawTool.Pen);
    private readonly State<string?> _inkId = new((string?)null);
    private readonly State<bool> _snapEnabled = new(true);
    private readonly State<int> _uiVersion = new(0);
    private readonly State<int> _breakpoint = new(0); // 0 = normal, 1 = compact (<560), 2 = narrow (<360)

    private readonly List<BoardItem> _items = new();
    private readonly List<BoardPoint> _live = new(1024);
    private readonly List<double> _liveWidths = new(1024);
    private readonly List<BoardPoint> _outline = new(2048);
    private readonly List<LaserPoint> _laser = new(256);
    private readonly List<BoardPoint> _laserPoints = new(256);
    private readonly List<double> _laserWidths = new(256);
    private readonly HashSet<PhysicalKey> _held = new();
    private readonly CursorTrailDrawTexts _texts = new();
    private readonly PathBuilder _pathBuilder = new() { FillRule = FillRule.NonZero };

    private IReadOnlyList<CursorTrailDrawItem> _publicItems = Array.Empty<CursorTrailDrawItem>();
    private VectorPath? _livePath;
    private bool _liveDirty;
    private int _nextId;
    private double _clock;

    // Grid bitmap cache (one horizontal row strip tiled vertically)
    private Bitmap? _gridStripBitmap;
    private int _gridStripWidthPx;
    private int _gridStripHeightPx;
    private Color _gridStripColor;
    private float _gridStripDpi;

    // Surface measured box
    private Rect _surfaceBox = new(0f, 0f, 720f, 450f);
    private float _surfaceDpi = 1f;

    // Pointer / pen state (board units)
    private bool _down;
    private bool _downFromIntro;
    private long _activePointerId = -1;
    private PointerType _pointerType = PointerType.Mouse;
    private CursorTrailDrawTool _strokeTool;
    private string _strokeInk = string.Empty;
    private BoardPoint _target;
    private BoardPoint _previousTarget;
    private BoardPoint _tip;
    private double _pressure = 1.0;
    private double _pointerPressure = 0.5;
    private bool _usePointerPressure;

    // Cursor state
    private BoardPoint _cursor = new(500.0, 312.5);
    private bool _hovering;
    private bool _keyboard;
    private bool _keyboardPlaced;
    private bool _keyboardPen;
    private bool _shift;
    private double _ringOpacity;
    private double _nibOpacity;
    private double _ringTarget;
    private double _nibTarget;

    // Intro state
    private CursorTrailDrawIntro? _intro;
    private double _introTime;
    private int _introPart = -1;
    private CursorTrailDrawTool _introTool;
    private bool _introDone;
    private bool _lastAnimates = true;
    private bool _readyNotified;

    // Snap chip imperative animation state (zero DOM rebuilds per frame!)
    private BoardItem? _chipItem;
    private string _chipText = string.Empty;
    private bool _chipShown;
    private bool _chipAnimating;
    private bool _chipExiting;
    private double _chipElapsed;
    private double _chipOpacity;
    private double _chipLift;
    private double _chipStartOpacity;
    private double _chipDismissRemaining;
    private bool? _appliedChipShown;
    private bool? _appliedChipVisible;
    private bool? _appliedHintShown;

    // Accessibility live announcement
    private int _announceCount;
    private string _announcement = string.Empty;

    // Single frame loop
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastTickClock;
    private bool _hasLastTickClock;
    private Action? _onFrameTickDelegate;
    private Action<DrawingSurfacePaintContext>? _paintBoardDelegate;
    private int _buildVersion;

    /// <summary>Optional fixed canvas width in logical pixels. Leave 0 for responsive width up to <see cref="MaxWidth"/>.</summary>
    public float Width { get; set; }

    /// <summary>Optional fixed canvas height in logical pixels. Leave 0 to follow 16:10 (or 4:5 below 560 px) aspect ratio.</summary>
    public float Height { get; set; }

    /// <summary>Optional maximum card width in logical pixels (default 904, matching official ArcGallery).</summary>
    public float? MaxWidth { get; set; } = 904f;

    /// <summary>Optional controlled active tool.</summary>
    public CursorTrailDrawTool? Tool { get; set; }

    /// <summary>Optional controlled ink id.</summary>
    public string? SelectedInkId { get; set; }

    /// <summary>Optional controlled shape-snapping toggle.</summary>
    public bool? IsSnapEnabled { get; set; }

    /// <summary>Pen width in logical px at half pressure (default 4.0); strokes thin with speed and taper at both ends.</summary>
    public double PenSize { get; set; } = 4.0;

    /// <summary>How far the ink trails the pointer, from 0 (raw) to 1 (very smooth); default 0.5 (~21 ms).</summary>
    public double Smoothing { get; set; } = 0.5;

    /// <summary>How long laser trails linger before fading out (default 700 ms).</summary>
    public TimeSpan LaserFade { get; set; } = TimeSpan.FromMilliseconds(700);

    /// <summary>
    /// Whether the board plays a short sketch once when it starts empty (default true): a rough box and circle snap clean,
    /// an accent line joins them, then the laser sweeps under the circle.
    /// </summary>
    public bool PlaysIntro { get; set; } = true;

    /// <summary>Multiplies the speed of the snap spring, the laser fade, and the intro (default 1.0).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Stops all animation: shapes land at once and the laser shows only its dot. Drawing still works.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Optional override color for the accent ink, the laser, and the picked tool; null uses theme Accent.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Heading and accessible name of the board (default "Whiteboard").</summary>
    public string Label { get; set; } = "Whiteboard";

    /// <summary>Helper hint displayed centered on an empty board; empty string hides it.</summary>
    public string Hint { get; set; } = "Sketch a rough circle, box or line and it tidies itself up.";

    /// <summary>Available ink swatches; defaults to Ink, Accent, and Red.</summary>
    public IReadOnlyList<CursorTrailDrawInk>? Inks { get; set; }

    /// <summary>Invoked whenever strokes are added, snapped, reverted, undone, or cleared.</summary>
    public Action<CursorTrailDrawChange, CursorTrailDrawItem?, IReadOnlyList<CursorTrailDrawItem>>? OnItemsChanged { get; set; }

    /// <summary>Invoked once when this instance is mounted so parents can invoke <see cref="PlayIntro"/> or <see cref="SetItems"/>.</summary>
    public Action<CursorTrailDraw>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The items currently on the board, oldest first (excluding items fading out).</summary>
    public IReadOnlyList<CursorTrailDrawItem> Items => _publicItems;

    // --- Internal diagnostics / test inspection accessors ---
    internal bool IsIntroPlaying => _intro is not null;
    internal bool IsDrawing => _down;
    internal bool IsChipShown => _chipShown;
    internal double ChipOpacity => _chipOpacity;
    internal string LastAnnouncement { get; private set; } = string.Empty;
    internal int LaserPointCount => _laser.Count;
    internal bool IsKeyboardMode => _keyboard;
    internal Point CursorPosition => _cursor.ToPoint();
    internal double RingOpacity => _ringOpacity;
    internal double NibOpacity => _nibOpacity;
    internal IReadOnlyList<BoardItem> InternalItems => _items;
    internal IReadOnlyList<BoardPoint> LivePoints => _live;
    internal IReadOnlyList<double> LiveWidths => _liveWidths;
    internal double Scale => _surfaceBox.Width > 0f ? _surfaceBox.Width / UnitsWide : 0.72;
    internal double UnitsHigh => _surfaceBox.Width > 0f
        ? _surfaceBox.Height / Scale
        : UnitsWide / EffectiveAspect();

    internal CursorTrailDrawTool EffectiveTool => Tool ?? _tool.Peek();
    internal bool EffectiveSnap => IsSnapEnabled ?? _snapEnabled.Peek();
    internal IReadOnlyList<CursorTrailDrawInk> EffectiveInks => Inks is { Count: > 0 } custom ? custom : s_defaultInks;
    internal bool Animates => !IsPaused && EffectiveMotionLevel() == ArcMotionLevel.Full;
    private double EffectiveSpeed => Math.Max(0.05, Speed);

    internal string CurrentInkId
    {
        get
        {
            var inks = EffectiveInks;
            string? selected = SelectedInkId ?? _inkId.Peek();
            if (selected is not null)
            {
                for (int i = 0; i < inks.Count; i++)
                {
                    if (string.Equals(inks[i].Id, selected, StringComparison.Ordinal))
                    {
                        return selected;
                    }
                }
            }
            for (int i = 0; i < inks.Count; i++)
            {
                if (inks[i].IsVisible && inks[i].IsEnabled)
                {
                    return inks[i].Id;
                }
            }
            return inks.Count > 0 ? inks[0].Id : "ink";
        }
    }

    /// <summary>Effective pressure of a mouse or finger at a tip speed in px/s: 1 when slow, 0.35 above 2300 px/s.</summary>
    internal static double PressureForSpeed(double pxPerSecond)
    {
        double t = Math.Clamp((pxPerSecond - 200.0) / 2100.0, 0.0, 1.0);
        return 1.0 - 0.65 * t * t * (3.0 - 2.0 * t);
    }

    /// <summary>Time constant of the pen tip for smoothing in [0, 1]; 21.2 ms at 0.5.</summary>
    internal static double TipTime(double smoothing) => 0.06 * Math.Pow(Math.Clamp(smoothing, 0.0, 1.0), 1.5);

    // --- Public imperative API (1:1 with TKCode.Arc) ---

    /// <summary>Removes the last item.</summary>
    public void Undo()
    {
        StopIntro();
        BoardItem? last = null;
        for (int i = _items.Count - 1; i >= 0; i--)
        {
            if (!_items[i].Removing)
            {
                last = _items[i];
                break;
            }
        }
        if (last is null)
        {
            Announce(_texts.NothingToUndo);
            return;
        }
        CursorTrailDrawItem removed = last.ToPublic();
        if (ReferenceEquals(last, _chipItem))
        {
            HideChip();
        }
        if (Animates)
        {
            last.Removing = true;
            last.Fade = 1.0;
            EnsureFrameTimer();
        }
        else
        {
            _items.Remove(last);
        }
        Announce(string.Format(CultureInfo.InvariantCulture, _texts.Removed, _texts.ShapeName(removed.Shape)));
        Publish(CursorTrailDrawChange.Undone, removed);
        InvalidateBoard();
    }

    /// <summary>Removes every item.</summary>
    public void Clear()
    {
        StopIntro();
        HideChip();
        CancelStroke();
        if (Animates)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].Removing = true;
                _items[i].Fade = 1.0;
            }
            if (_items.Count > 0)
            {
                EnsureFrameTimer();
            }
        }
        else
        {
            _items.Clear();
        }
        Announce(_texts.Cleared);
        Publish(CursorTrailDrawChange.Cleared, null);
        InvalidateBoard();
    }

    /// <summary>Turns the shape that snapped last back into the stroke as drawn (what the chip button does).</summary>
    public void KeepAsDrawn()
    {
        if (_chipItem is null || _chipItem.Clean is null || _chipItem.Removing)
        {
            return;
        }
        BoardItem item = _chipItem;
        HideChip();
        if (Animates && item.Samples.Count > 1)
        {
            BoardPoint[] from = item.Morph is { } running
                ? running.Current()
                : item.Clean.Value.Sample(MorphSamples, item.Samples[0]);
            item.Morph = Morph.Create(
                from,
                CursorTrailDrawInkGeometry.Resample(item.Samples, MorphSamples),
                Fill(MorphSamples, item.Width),
                CursorTrailDrawInkGeometry.ResampleWidths(item.Samples, item.Widths, MorphSamples),
                toClean: false);
            EnsureFrameTimer();
        }
        else
        {
            item.Morph = null;
        }
        item.Clean = null;
        item.Shape = CursorTrailDrawShape.Stroke;
        item.Invalidate();
        Announce(_texts.Kept);
        Publish(CursorTrailDrawChange.KeptAsDrawn, item.ToPublic());
        InvalidateBoard();
    }

    /// <summary>Replaces the items on the board, e.g. with a saved sketch; does not raise <see cref="OnItemsChanged"/>.</summary>
    public void SetItems(IEnumerable<CursorTrailDrawItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        StopIntro();
        _introDone = true;
        HideChip();
        CancelStroke();
        _items.Clear();
        foreach (CursorTrailDrawItem item in items)
        {
            _items.Add(BoardItem.FromPublic(item));
            _nextId = Math.Max(_nextId, ParseId(item.Id) + 1);
        }
        SyncPublicItems();
        BumpUi();
        SyncHintAndChipVisuals();
        InvalidateBoard();
    }

    /// <summary>Plays the intro sketch again on an empty board (or shows it at once without motion).</summary>
    public void PlayIntro()
    {
        _introDone = true;
        if (LiveItemCount() > 0)
        {
            return;
        }
        if (Animates)
        {
            StartIntro();
        }
        else
        {
            PlaceIntroSketch();
        }
        BumpUi();
        SyncHintAndChipVisuals();
        InvalidateBoard();
    }

    // --- Lifecycle ---

    protected override void OnMount()
    {
        if (!_readyNotified)
        {
            _readyNotified = true;
            OnReady?.Invoke(this);
        }
        BeginIntroIfWanted();
        if (NeedsFrameLoop())
        {
            EnsureFrameTimer();
        }
        SyncHintAndChipVisuals();
    }

    protected override void OnUnmount()
    {
        StopFrameTimer();
        _gridStripBitmap?.Dispose();
        _gridStripBitmap = null;
        _held.Clear();
        _appliedChipShown = null;
        _appliedChipVisible = null;
        _appliedHintShown = null;
    }

    protected override Node Build()
    {
        _ = _uiVersion.Value;
        int bp = _breakpoint.Value;
        bool isCompact = bp >= 1;
        bool isNarrow = bp >= 2;

        var tokens = ArcThemeManager.Tokens;
        var ct = CursorTrailDrawTokens.Resolve(tokens);
        CursorTrailDrawTool tool = Tool ?? _tool.Value;
        string inkId = ResolveSelectedInkId(SelectedInkId ?? _inkId.Value);
        bool snap = IsSnapEnabled ?? _snapEnabled.Value;
        var inks = EffectiveInks;
        Color effectiveAccent = AccentColor ?? tokens.Accent;

        bool animates = Animates;
        if (animates != _lastAnimates)
        {
            _lastAnimates = animates;
            OnAnimatesChanged(animates);
        }

        // Start intro if mounted and not yet started
        if (IsMounted)
        {
            BeginIntroIfWanted();
        }

        _buildVersion++;
        UseEffect(() =>
        {
            ApplyChipStyles();
            return null;
        }, _buildVersion);

        int liveCount = LiveItemCount();
        string countText = string.Format(
            CultureInfo.InvariantCulture,
            liveCount == 1 ? _texts.CountOne : _texts.CountMany,
            liveCount);

        // Live region (sr-only polite announcements)
        var statusNode = new UIText(_announcement)
        {
            Style = "position:absolute;width:1px;height:1px;opacity:0;overflow:hidden;pointer-events:none;",
        };
        statusNode.Attributes["aria-live"] = "polite";
        statusNode.Attributes["data-slot"] = "arc-cursor-trail-draw-status";

        // Header: Title + tabular item count
        string headerPad = isCompact ? "8px 12px 4px 12px" : "8px 16px 4px 16px";
        var titleNode = new UIText(Label)
        {
            Role = Role.Heading,
            Class = "truncate font-medium text-foreground select-none",
            Style = FormattableString.Invariant(
                $"font-size:{CursorTrailDrawTokens.TitleFontSize:0.##}px;letter-spacing:{CursorTrailDrawTokens.TitleLetterSpacing:0.##}px;line-height:20px;"),
        };
        titleNode.Attributes["aria-level"] = "3";
        titleNode.Attributes["data-slot"] = "arc-cursor-trail-draw-title";

        var countNode = new UIText(countText)
        {
            Class = "shrink-0 text-secondary select-none",
            Style = FormattableString.Invariant(
                $"margin-left:16px;font-size:{CursorTrailDrawTokens.SmallFontSize:0.##}px;font-variant-numeric:tabular-nums;line-height:18px;"),
        };
        countNode.Attributes["data-slot"] = "arc-cursor-trail-draw-count";

        var header = new Div
        {
            Class = "flex w-full items-end justify-between",
            Style = $"padding:{headerPad};",
            Children = [titleNode, countNode],
        };
        header.Attributes["data-slot"] = "arc-cursor-trail-draw-header";

        // Drawing surface (1000-unit board)
        float explicitW = Width > 0f ? MathF.Max(200f, Width) : 0f;
        float explicitH = Height > 0f ? MathF.Max(140f, Height) : 0f;

        var surface = new DrawingSurface(_paintBoardDelegate ??= PaintBoard)
        {
            Key = "board-surface",
            Ref = _surfaceRef,
            AlwaysRepaint = false,
            ClipToBounds = true,
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = string.Format(CultureInfo.InvariantCulture, _texts.CanvasName, Label),
            Class = "block w-full select-none outline-none",
            Style = BuildSurfaceStyle(explicitW, explicitH),
            Measure = ctx => MeasureBoard(ctx, explicitW, explicitH),
            OnContentBoxChanged = HandleSurfaceBoxChanged,
            OnPointerEnter = HandlePointerEnter,
            OnPointerLeave = HandlePointerLeave,
            OnPointerDown = HandlePointerDown,
            OnPointerMove = HandlePointerMove,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            OnFocus = HandleBoardFocus,
            OnBlur = HandleBoardBlur,
            OnKeyDown = HandleBoardKeyDown,
            OnKeyUp = HandleBoardKeyUp,
        };
        surface.Attributes["data-slot"] = "arc-cursor-trail-draw-canvas";
        surface.Attributes["aria-description"] = _texts.Help + " " + _texts.Summary(_items.Where(static i => !i.Removing).Select(static i => i.Shape));

        // Hint (centered over empty board, clear of toolbar)
        bool showHint = liveCount == 0 && _intro is null && !_down && !string.IsNullOrEmpty(Hint);
        string hintOpacity = showHint ? "1" : "0";
        string hintTransition = animates ? "transition:opacity 150ms cubic-bezier(0.22,1,0.36,1);" : "";
        var hintOverlay = new Div
        {
            Ref = _hintRef,
            Class = "pointer-events-none absolute inset-0 flex items-center justify-center text-center select-none",
            Style = FormattableString.Invariant(
                $"padding:0 20px {CursorTrailDrawTokens.HintMarginBottom:0}px 20px;opacity:{hintOpacity};{hintTransition}"),
            Children =
            [
                new UIText(Hint)
                {
                    Class = "text-muted",
                    Style = FormattableString.Invariant($"font-size:{CursorTrailDrawTokens.SmallFontSize:0.##}px;line-height:18px;"),
                },
            ],
        };
        hintOverlay.Attributes["data-slot"] = "arc-cursor-trail-draw-hint";
        hintOverlay.Attributes["aria-hidden"] = "true";

        // Floating Snap Chip (top center, always mounted for zero-DOM-rebuild animations)
        var keepBtn = new UIButton
        {
            Class = "inline-flex shrink-0 whitespace-nowrap items-center justify-center rounded-pill bg-surface-muted text-foreground hover:bg-control-track cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant(
                $"height:{CursorTrailDrawTokens.ChipButtonHeight:0}px;padding:0 {CursorTrailDrawTokens.ChipButtonPaddingX:0}px;font-size:{CursorTrailDrawTokens.SmallFontSize:0.##}px;font-weight:500;"),
            OnClick = _ => KeepAsDrawn(),
            Children = [new UIText("Keep original")],
        };
        keepBtn.Attributes["type"] = "button";
        keepBtn.Attributes["data-slot"] = "arc-cursor-trail-draw-keep";

        var chipCheck = ArcSpecialParts.Glyph(ArcIcons.Check, "shrink-0 pointer-events-none");
        chipCheck.Style = FormattableString.Invariant(
            $"width:{CursorTrailDrawTokens.ChipCheckSize:0}px;height:{CursorTrailDrawTokens.ChipCheckSize:0}px;color:{ArcSpecialParts.CssColor(effectiveAccent)};");

        var chip = new Div
        {
            Ref = _chipRef,
            Class = "absolute flex flex-nowrap whitespace-nowrap items-center rounded-pill select-none",
            Style = BuildChipStyle(ct),
            Children =
            [
                chipCheck,
                new UIText(string.IsNullOrEmpty(_chipText) ? "Tidied into a shape" : _chipText)
                {
                    Class = "shrink-0 whitespace-nowrap text-foreground",
                    Style = FormattableString.Invariant($"font-size:{CursorTrailDrawTokens.SmallFontSize:0.##}px;line-height:18px;"),
                },
                keepBtn,
            ],
        };
        chip.Attributes["data-slot"] = "arc-cursor-trail-draw-chip";
        chip.Attributes["data-shown"] = _chipShown ? "true" : "false";

        // Floating Bottom Toolbar
        double toolPx = isNarrow
            ? CursorTrailDrawTokens.ToolSizeNarrow
            : isCompact ? CursorTrailDrawTokens.ToolSizeCompact : CursorTrailDrawTokens.ToolSize;
        double swatchW = isNarrow ? CursorTrailDrawTokens.SwatchWidthNarrow : toolPx;
        double tbPad = isNarrow ? CursorTrailDrawTokens.ToolbarPaddingNarrow : CursorTrailDrawTokens.ToolbarPadding;
        double tbGap = isNarrow ? 0.0 : CursorTrailDrawTokens.ToolbarSpacing;
        double divMarginX = isNarrow ? CursorTrailDrawTokens.DividerMarginXNarrow : CursorTrailDrawTokens.DividerMarginX;

        var penBtn = BuildToolButton(
            slot: "arc-cursor-trail-draw-pen",
            ariaLabel: "Pen",
            tooltip: "Pen (P)",
            icon: ArcIcons.PenLine,
            sizePx: toolPx,
            isToggle: true,
            isChecked: tool == CursorTrailDrawTool.Pen,
            disabled: false,
            accent: effectiveAccent,
            tokens: tokens,
            ct: ct,
            onClick: () => PickTool(CursorTrailDrawTool.Pen));

        var laserBtn = BuildToolButton(
            slot: "arc-cursor-trail-draw-laser",
            ariaLabel: "Laser pointer",
            tooltip: "Laser pointer (L)",
            icon: CursorTrailDrawIcons.Wand,
            sizePx: toolPx,
            isToggle: true,
            isChecked: tool == CursorTrailDrawTool.Laser,
            disabled: false,
            accent: effectiveAccent,
            tokens: tokens,
            ct: ct,
            onClick: () => PickTool(CursorTrailDrawTool.Laser));

        var swatchNodes = new NodeList();
        for (int i = 0; i < inks.Count; i++)
        {
            CursorTrailDrawInk swatch = inks[i];
            if (!swatch.IsVisible)
            {
                continue;
            }
            bool selected = string.Equals(inkId, swatch.Id, StringComparison.Ordinal);
            Color swatchColor = ResolveInkColor(swatch.Id, inks, tokens, effectiveAccent);
            swatchNodes.Add(BuildSwatchButton(swatch, swatchColor, selected, swatchW, toolPx, ct, animates));
        }

        string swatchGroupOpacity = tool == CursorTrailDrawTool.Laser
            ? CursorTrailDrawTokens.DimmedGroupOpacity.ToString("0.##", CultureInfo.InvariantCulture)
            : "1";
        string swatchGroupTransition = animates ? "transition:opacity 150ms cubic-bezier(0.22,1,0.36,1);" : "";

        var swatchesGroup = new Div
        {
            Class = "flex items-center",
            Style = FormattableString.Invariant($"gap:{tbGap:0}px;opacity:{swatchGroupOpacity};{swatchGroupTransition}"),
            Children = swatchNodes,
        };
        swatchesGroup.Attributes["data-slot"] = "arc-cursor-trail-draw-swatches";

        var snapBtn = BuildToolButton(
            slot: "arc-cursor-trail-draw-snap",
            ariaLabel: "Snap shapes",
            tooltip: "Snap shapes (S)",
            icon: CursorTrailDrawIcons.Shapes,
            sizePx: toolPx,
            isToggle: true,
            isChecked: snap,
            disabled: false,
            accent: effectiveAccent,
            tokens: tokens,
            ct: ct,
            onClick: ToggleSnap);

        var undoBtn = BuildToolButton(
            slot: "arc-cursor-trail-draw-undo",
            ariaLabel: "Undo last item",
            tooltip: "Undo (Ctrl or Cmd+Z)",
            icon: ArcIcons.Undo2,
            sizePx: toolPx,
            isToggle: false,
            isChecked: false,
            disabled: liveCount == 0,
            accent: effectiveAccent,
            tokens: tokens,
            ct: ct,
            onClick: Undo);

        var clearBtn = BuildToolButton(
            slot: "arc-cursor-trail-draw-clear",
            ariaLabel: "Clear the board",
            tooltip: "Clear the board",
            icon: ArcIcons.Trash2,
            sizePx: toolPx,
            isToggle: false,
            isChecked: false,
            disabled: liveCount == 0,
            accent: effectiveAccent,
            tokens: tokens,
            ct: ct,
            onClick: Clear);

        var toolbarRow = new Div
        {
            Ref = _toolbarRowRef,
            Role = Role.Toolbar,
            AriaLabel = "Drawing tools",
            Class = "flex items-center",
            Style = FormattableString.Invariant($"gap:{tbGap:0}px;"),
            OnKeyDown = HandleToolbarKeyDown,
            Children =
            [
                new Div { Class = "flex items-center", Style = FormattableString.Invariant($"gap:{tbGap:0}px;"), Children = [penBtn, laserBtn] },
                BuildToolbarDivider(divMarginX),
                swatchesGroup,
                BuildToolbarDivider(divMarginX),
                new Div { Class = "flex items-center", Style = FormattableString.Invariant($"gap:{tbGap:0}px;"), Children = [snapBtn, undoBtn, clearBtn] },
            ],
        };

        var toolbar = new Div
        {
            Class = "absolute flex items-center rounded-pill",
            Style = FormattableString.Invariant(
                $"bottom:{CursorTrailDrawTokens.ToolbarMarginBottom:0}px;left:50%;transform:translateX(-50%);padding:{tbPad:0}px;background-color:{ArcSpecialParts.CssColor(ct.ToolbarBackground)};box-shadow:{ct.ToolbarBoxShadow};"),
            Children = [toolbarRow],
        };
        toolbar.Attributes["data-slot"] = "arc-cursor-trail-draw-toolbar";

        // Stage frame
        var stage = new Div
        {
            Class = "relative w-full overflow-hidden rounded-[16px] border border-border-subtle",
            Style = FormattableString.Invariant(
                $"background-color:{ArcSpecialParts.CssColor(ct.StageBackground)};box-shadow:{ct.StageHighlightShadow};"),
            Children = [surface, hintOverlay, chip, toolbar],
        };
        stage.Attributes["data-slot"] = "arc-cursor-trail-draw-stage";

        // Root card
        string rootStyle = BuildRootStyle(explicitW);
        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Group,
            AriaLabel = Label,
            Style = rootStyle,
            OnKeyDown = HandleRootKeyDown,
            OnPointerDownCapture = _ => StopIntro(),
            Children = [statusNode, header, stage],
        };
        root.Attributes["data-tool"] = tool == CursorTrailDrawTool.Laser ? "laser" : "pen";
        root.Attributes["data-snap"] = snap ? "true" : "false";
        root.Attributes["data-compact"] = isCompact ? "true" : "false";
        root.Attributes["data-narrow"] = isNarrow ? "true" : "false";
        root.Attributes["data-count"] = liveCount.ToString(CultureInfo.InvariantCulture);

        return ArcSpecialParts.Style(
            root,
            "arc-cursor-trail-draw",
            "relative flex w-full flex-col rounded-[24px] border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private string BuildRootStyle(float explicitW)
    {
        var sb = new StringBuilder();
        sb.Append(FormattableString.Invariant($"padding:{CursorTrailDrawTokens.CardPadding:0}px;gap:{CursorTrailDrawTokens.CardSpacing:0}px;"));
        if (explicitW > 0f)
        {
            // Explicit canvas width + card padding (16px) + border (2px)
            float totalW = explicitW + 18f;
            sb.Append(FormattableString.Invariant($"width:{totalW:0.##}px;"));
        }
        else if (MaxWidth is { } mw && float.IsFinite(mw) && mw > 0f)
        {
            sb.Append(FormattableString.Invariant($"max-width:{mw:0.##}px;"));
        }
        return sb.ToString();
    }

    private static string BuildSurfaceStyle(float explicitW, float explicitH)
    {
        var sb = new StringBuilder("cursor:none;");
        if (explicitW > 0f)
        {
            sb.Append(FormattableString.Invariant($"width:{explicitW:0.##}px;"));
        }
        if (explicitH > 0f)
        {
            sb.Append(FormattableString.Invariant($"height:{explicitH:0.##}px;"));
        }
        return sb.ToString();
    }

    private Size MeasureBoard(DrawingSurfaceMeasureContext ctx, float explicitW, float explicitH)
    {
        float w;
        if (explicitW > 0f)
        {
            w = explicitW;
        }
        else if (float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f)
        {
            w = ctx.AvailableWidth;
        }
        else
        {
            w = 720f;
        }

        double aspect = w < CursorTrailDrawTokens.CompactWidth
            ? CursorTrailDrawTokens.StageAspectCompact
            : CursorTrailDrawTokens.StageAspect;
        float h = explicitH > 0f ? explicitH : MathF.Max(160f, (float)(w / aspect));
        return new Size(w, h);
    }

    private string BuildChipStyle(CursorTrailDrawTokens ct)
    {
        double op = Math.Clamp(_chipOpacity, 0.0, 1.0);
        string pe = _chipShown ? "auto" : "none";
        string vis = op > 0.002 ? "visible" : "hidden";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"top:{CursorTrailDrawTokens.ChipMarginTop:0}px;left:50%;height:{CursorTrailDrawTokens.ChipHeight:0}px;padding:4px 4px 4px 12px;gap:{CursorTrailDrawTokens.ChipSpacing:0}px;background-color:{ArcSpecialParts.CssColor(ct.ToolbarBackground)};box-shadow:{ct.ToolbarBoxShadow};pointer-events:{pe};visibility:{vis};transform:translateX(-50%);");
    }

    private static Div BuildToolbarDivider(double marginX) => new()
    {
        Class = "shrink-0 bg-border",
        Style = FormattableString.Invariant($"width:1px;height:{CursorTrailDrawTokens.DividerHeight:0}px;margin:0 {marginX:0}px;"),
    };

    private static UIButton BuildToolButton(
        string slot,
        string ariaLabel,
        string tooltip,
        SvgDocument icon,
        double sizePx,
        bool isToggle,
        bool isChecked,
        bool disabled,
        Color accent,
        ArcDesignTokens tokens,
        CursorTrailDrawTokens ct,
        Action onClick)
    {
        Color bg = isChecked ? Oklch.WithAlpha(accent, CursorTrailDrawTokens.HighlightOpacity) : Color.Transparent;
        Color fg = isChecked ? accent : tokens.TextSecondary;
        double opacity = disabled ? CursorTrailDrawTokens.DisabledOpacity : 1.0;

        var glyph = ArcSpecialParts.Glyph(icon, "pointer-events-none shrink-0");
        glyph.Style = FormattableString.Invariant(
            $"width:{CursorTrailDrawTokens.IconSize:0}px;height:{CursorTrailDrawTokens.IconSize:0}px;");

        var btn = new UIButton
        {
            AriaLabel = ariaLabel,
            Disabled = disabled,
            Class = ArcSpecialParts.Cn(
                "relative inline-flex shrink-0 items-center justify-center rounded-pill transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                disabled ? "pointer-events-none" : "cursor-pointer hover:text-foreground"),
            Style = FormattableString.Invariant(
                $"width:{sizePx:0}px;height:{sizePx:0}px;background-color:{ArcSpecialParts.CssColor(bg)};color:{ArcSpecialParts.CssColor(fg)};opacity:{opacity:0.##};"),
            OnClick = _ => onClick(),
            Children = [glyph],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        btn.Attributes["title"] = tooltip;
        if (isToggle)
        {
            btn.Attributes["aria-pressed"] = isChecked ? "true" : "false";
        }
        return btn;
    }

    private UIButton BuildSwatchButton(
        CursorTrailDrawInk swatch,
        Color swatchColor,
        bool selected,
        double widthPx,
        double heightPx,
        CursorTrailDrawTokens ct,
        bool animates)
    {
        string name = string.Format(CultureInfo.InvariantCulture, _texts.InkName, swatch.Label);
        double scale = selected ? CursorTrailDrawTokens.SwatchSelectedScale : 1.0;
        string ringBorder = selected
            ? FormattableString.Invariant($"{CursorTrailDrawTokens.SwatchRingThickness:0.##}px solid {ArcSpecialParts.CssColor(swatchColor)}")
            : FormattableString.Invariant($"{CursorTrailDrawTokens.SwatchRingThickness:0.##}px solid transparent");
        string dotBorder = selected
            ? "none"
            : FormattableString.Invariant($"1px solid {ArcSpecialParts.CssColor(ct.SwatchEdge)}");
        string dotTransition = animates ? "transition:transform 200ms cubic-bezier(0.22,1,0.36,1);" : "";

        var dot = new Div
        {
            Class = "rounded-pill pointer-events-none",
            Style = string.Create(
                CultureInfo.InvariantCulture,
                $"width:{CursorTrailDrawTokens.SwatchSize:0}px;height:{CursorTrailDrawTokens.SwatchSize:0}px;background-color:{ArcSpecialParts.CssColor(swatchColor)};border:{dotBorder};"),
        };

        var ring = new Div
        {
            Class = "inline-flex items-center justify-center rounded-pill pointer-events-none",
            Style = string.Create(
                CultureInfo.InvariantCulture,
                $"width:{CursorTrailDrawTokens.SwatchRingSize:0}px;height:{CursorTrailDrawTokens.SwatchRingSize:0}px;border:{ringBorder};transform:scale({scale:0.##});{dotTransition}"),
            Children = [dot],
        };

        double opacity = swatch.IsEnabled ? 1.0 : CursorTrailDrawTokens.DisabledOpacity;
        var btn = new UIButton
        {
            Key = "ink-" + swatch.Id,
            AriaLabel = name,
            Disabled = !swatch.IsEnabled,
            Class = ArcSpecialParts.Cn(
                "relative inline-flex shrink-0 items-center justify-center rounded-pill outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                swatch.IsEnabled ? "cursor-pointer" : "pointer-events-none"),
            Style = FormattableString.Invariant($"width:{widthPx:0}px;height:{heightPx:0}px;opacity:{opacity:0.##};"),
            OnClick = _ => PickInk(swatch),
            Children = [ring],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-cursor-trail-draw-ink";
        btn.Attributes["data-ink-id"] = swatch.Id;
        btn.Attributes["aria-pressed"] = selected ? "true" : "false";
        btn.Attributes["title"] = name;
        return btn;
    }

    // --- Layout / Breakpoints ---

    private void HandleSurfaceBoxChanged(Rect box, float dpiScale)
    {
        bool widthChanged = MathF.Abs(box.Width - _surfaceBox.Width) > 0.5f;
        _surfaceBox = box;
        _surfaceDpi = float.IsFinite(dpiScale) && dpiScale > 0f ? Math.Clamp(dpiScale, 0.5f, 4f) : 1f;

        if (widthChanged)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].Invalidate();
            }
        }

        int nextBp = box.Width > 0f && box.Width < CursorTrailDrawTokens.NarrowWidth
            ? 2
            : box.Width > 0f && box.Width < CursorTrailDrawTokens.CompactWidth
                ? 1
                : 0;
        if (nextBp != _breakpoint.Peek())
        {
            _breakpoint.Value = nextBp;
        }
    }

    private double EffectiveAspect() => _breakpoint.Peek() >= 1
        ? CursorTrailDrawTokens.StageAspectCompact
        : CursorTrailDrawTokens.StageAspect;

    private ArcMotionLevel EffectiveMotionLevel() => MotionLevelOverride ?? ArcThemeManager.MotionLevel;

    private void OnAnimatesChanged(bool animates)
    {
        if (!animates)
        {
            if (_intro is not null)
            {
                StopIntro();
                _items.Clear();
                PlaceIntroSketch();
            }
            _laser.Clear();
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Morph is not null)
                {
                    _items[i].Morph = null;
                    _items[i].Invalidate();
                }
            }
            _items.RemoveAll(static i => i.Removing);
            if (_chipShown)
            {
                _chipOpacity = 1.0;
                _chipLift = 1.0;
                _chipAnimating = false;
                _chipExiting = false;
            }
            else
            {
                _chipOpacity = 0.0;
                _chipLift = 0.0;
                _chipAnimating = false;
                _chipExiting = false;
            }
            UpdateCursorTargets();
            SyncHintAndChipVisuals();
            InvalidateBoard();
        }
    }

    // --- Toolbar actions & keyboard shortcuts ---

    private void PickTool(CursorTrailDrawTool tool)
    {
        StopIntro();
        _tool.Value = tool;
        UpdateCursorTargets();
        Announce(tool == CursorTrailDrawTool.Pen ? _texts.PenPicked : _texts.LaserPicked);
        InvalidateBoard();
    }

    private void ToggleSnap()
    {
        bool next = !EffectiveSnap;
        _snapEnabled.Value = next;
        Announce(next ? _texts.SnapOn : _texts.SnapOff);
    }

    private void PickInk(CursorTrailDrawInk ink)
    {
        StopIntro();
        _inkId.Value = ink.Id;
        Announce(string.Format(CultureInfo.InvariantCulture, _texts.InkPicked, ink.Label));
        InvalidateBoard();
    }

    private void HandleRootKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented)
        {
            return;
        }
        bool command = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (command && (e.PhysicalKey == PhysicalKey.KeyZ || string.Equals(e.Key, "z", StringComparison.OrdinalIgnoreCase))
            && (e.Modifiers & KeyModifiers.Shift) == 0)
        {
            e.PreventDefault();
            Undo();
            return;
        }
        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Alt)) != 0)
        {
            return;
        }
        if (e.PhysicalKey == PhysicalKey.KeyP || string.Equals(e.Key, "p", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            PickTool(CursorTrailDrawTool.Pen);
        }
        else if (e.PhysicalKey == PhysicalKey.KeyL || string.Equals(e.Key, "l", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            PickTool(CursorTrailDrawTool.Laser);
        }
        else if (e.PhysicalKey == PhysicalKey.KeyS || string.Equals(e.Key, "s", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            StopIntro();
            ToggleSnap();
        }
    }

    private void HandleToolbarKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || e.Modifiers != KeyModifiers.None || _toolbarRowRef.Current is null)
        {
            return;
        }
        bool isNav = e.PhysicalKey is PhysicalKey.ArrowLeft or PhysicalKey.ArrowRight or PhysicalKey.Home or PhysicalKey.End
            || e.Key is "ArrowLeft" or "ArrowRight" or "Home" or "End";
        if (!isNav)
        {
            return;
        }

        var buttons = new List<Element>();
        CollectEnabledButtons(_toolbarRowRef.Current, buttons);
        if (buttons.Count == 0)
        {
            return;
        }
        int current = -1;
        for (int i = 0; i < buttons.Count; i++)
        {
            if (IsAncestorOrSelf(buttons[i], e.Target))
            {
                current = i;
                break;
            }
        }
        int next = e.PhysicalKey switch
        {
            PhysicalKey.ArrowRight => current < 0 ? 0 : Math.Min(buttons.Count - 1, current + 1),
            PhysicalKey.ArrowLeft => current < 0 ? 0 : Math.Max(0, current - 1),
            PhysicalKey.Home => 0,
            PhysicalKey.End => buttons.Count - 1,
            _ => e.Key switch
            {
                "ArrowRight" => current < 0 ? 0 : Math.Min(buttons.Count - 1, current + 1),
                "ArrowLeft" => current < 0 ? 0 : Math.Max(0, current - 1),
                "Home" => 0,
                "End" => buttons.Count - 1,
                _ => -1,
            },
        };
        if (next >= 0)
        {
            e.PreventDefault();
            buttons[next].Focus();
        }
    }

    private static bool IsAncestorOrSelf(Element ancestor, Element? node)
    {
        for (Element? cur = node; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, ancestor))
            {
                return true;
            }
        }
        return false;
    }

    private static void CollectEnabledButtons(Element root, List<Element> result)
    {
        for (int i = 0; i < root.Children.Count; i++)
        {
            Element child = root.Children[i];
            if (child is ButtonElement btn)
            {
                if (!btn.IsDisabled)
                {
                    result.Add(btn);
                }
            }
            else
            {
                CollectEnabledButtons(child, result);
            }
        }
    }

    // --- Board pointer & keyboard input ---

    private void HandlePointerEnter(PointerEvent e)
    {
        UpdateHover(e);
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (!_down)
        {
            _hovering = false;
            UpdateCursorTargets();
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        e.PreventDefault();
        StopIntro();
        _surfaceRef.Current?.Focus();
        _keyboard = false;
        _keyboardPen = false;
        _activePointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        _pointerType = e.PointerType;
        _hovering = _pointerType != PointerType.Touch;
        BoardPoint units = ToUnits(ToLocalPoint(e));
        _cursor = units;
        bool usePenPressure = _pointerType == PointerType.Pen && e.Pressure > 0f;
        BeginStroke(units, usePenPressure ? e.Pressure : 0.5, usePenPressure, EffectiveTool, fromIntro: false);
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (_keyboard && !_down)
        {
            _keyboard = false;
        }
        _pointerType = e.PointerType;
        BoardPoint units = ToUnits(ToLocalPoint(e));
        if (_down && !_downFromIntro && e.PointerId == _activePointerId)
        {
            MoveStroke(units, _usePointerPressure ? e.Pressure : 0.5);
        }
        UpdateHover(e, units);
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (_down && !_downFromIntro && e.PointerId == _activePointerId)
        {
            e.PreventDefault();
            MoveStroke(ToUnits(ToLocalPoint(e)), _pointerPressure);
            EndStroke();
            e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
            _activePointerId = -1;
        }
        if (e.PointerType == PointerType.Touch)
        {
            _hovering = false;
            UpdateCursorTargets();
        }
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (_down && !_downFromIntro && e.PointerId == _activePointerId)
        {
            e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
            _activePointerId = -1;
            EndStroke();
        }
    }

    private void UpdateHover(PointerEvent e, BoardPoint? precomputedUnits = null)
    {
        Point local = ToLocalPoint(e);
        bool inside = local.X >= 0f && local.Y >= 0f && local.X <= _surfaceBox.Width && local.Y <= _surfaceBox.Height;
        _hovering = e.PointerType != PointerType.Touch && (inside || _down);
        if (!_keyboard && _intro is null)
        {
            _cursor = precomputedUnits ?? ToUnits(local);
        }
        UpdateCursorTargets();
        InvalidateBoard();
    }

    private void HandleBoardFocus(FocusEvent e)
    {
        if (e.Origin == FocusOrigin.Keyboard)
        {
            EnterKeyboardMode();
        }
    }

    private void HandleBoardBlur(FocusEvent e)
    {
        _held.Clear();
        if (_down && !_downFromIntro && _keyboardPen)
        {
            EndStroke();
        }
        _keyboard = false;
        _keyboardPen = false;
        UpdateCursorTargets();
    }

    private void EnterKeyboardMode()
    {
        _keyboard = true;
        if (!_keyboardPlaced)
        {
            _keyboardPlaced = true;
            _cursor = new BoardPoint(500.0, Math.Min(312.5, UnitsHigh / 2.0));
        }
        UpdateCursorTargets();
        InvalidateBoard();
    }

    private void HandleBoardKeyDown(KeyEvent e)
    {
        _shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        if (e.DefaultPrevented || (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
        {
            return;
        }
        PhysicalKey key = ResolveArrowOrActionKey(e);
        switch (key)
        {
            case PhysicalKey.ArrowLeft:
            case PhysicalKey.ArrowRight:
            case PhysicalKey.ArrowUp:
            case PhysicalKey.ArrowDown:
                e.PreventDefault();
                StopIntro();
                if (!_keyboard)
                {
                    EnterKeyboardMode();
                }
                _held.Add(key);
                EnsureFrameTimer();
                break;

            case PhysicalKey.Space:
            case PhysicalKey.Enter:
                e.PreventDefault();
                StopIntro();
                if (!_keyboard)
                {
                    EnterKeyboardMode();
                }
                if (_down && _keyboardPen)
                {
                    EndStroke();
                    _keyboardPen = false;
                    Announce(_texts.PenUp);
                }
                else if (!_down)
                {
                    _keyboardPen = true;
                    _pointerType = PointerType.Mouse;
                    BeginStroke(_cursor, 0.5, usePressure: false, EffectiveTool, fromIntro: false);
                    Announce(_texts.PenDown);
                }
                break;

            case PhysicalKey.Escape:
                if (_down && !_downFromIntro)
                {
                    e.PreventDefault();
                    CancelStroke();
                    Announce(_texts.Cancelled);
                }
                break;
        }
    }

    private void HandleBoardKeyUp(KeyEvent e)
    {
        _shift = (e.Modifiers & KeyModifiers.Shift) != 0
            && e.PhysicalKey is not (PhysicalKey.ShiftLeft or PhysicalKey.ShiftRight);
        PhysicalKey key = ResolveArrowOrActionKey(e);
        if (_held.Remove(key))
        {
            e.PreventDefault();
        }
    }

    private static PhysicalKey ResolveArrowOrActionKey(KeyEvent e)
    {
        if (e.PhysicalKey != PhysicalKey.Unknown)
        {
            return e.PhysicalKey;
        }
        return e.Key switch
        {
            "ArrowLeft" => PhysicalKey.ArrowLeft,
            "ArrowRight" => PhysicalKey.ArrowRight,
            "ArrowUp" => PhysicalKey.ArrowUp,
            "ArrowDown" => PhysicalKey.ArrowDown,
            " " or "Space" => PhysicalKey.Space,
            "Enter" => PhysicalKey.Enter,
            "Escape" => PhysicalKey.Escape,
            _ => PhysicalKey.Unknown,
        };
    }

    // --- Stroke lifecycle (1:1 with CursorTrailDrawBoard) ---

    private void BeginStroke(BoardPoint units, double pressure, bool usePressure, CursorTrailDrawTool tool, bool fromIntro, string? ink = null)
    {
        _down = true;
        _downFromIntro = fromIntro;
        _strokeTool = tool;
        _strokeInk = ink ?? CurrentInkId;
        _usePointerPressure = usePressure;
        _pointerPressure = usePressure ? pressure : 0.5;
        _target = _previousTarget = _tip = units;
        _pressure = usePressure ? pressure : 0.85;
        _live.Clear();
        _liveWidths.Clear();
        if (tool == CursorTrailDrawTool.Pen)
        {
            _live.Add(units);
            _liveWidths.Add(WidthUnits(_pressure));
            _liveDirty = true;
        }
        else
        {
            AddLaserPoint(units);
        }
        HideChip();
        SyncHintVisual();
        UpdateCursorTargets();
        EnsureFrameTimer();
        InvalidateBoard();
    }

    private void MoveStroke(BoardPoint units, double pressure)
    {
        _target = units;
        _cursor = units;
        if (_usePointerPressure)
        {
            _pointerPressure = pressure;
        }
        EnsureFrameTimer();
    }

    private void EndStroke()
    {
        if (!_down)
        {
            return;
        }
        _down = false;
        bool fromIntro = _downFromIntro;
        _downFromIntro = false;
        UpdateCursorTargets();
        if (_strokeTool == CursorTrailDrawTool.Laser)
        {
            AddLaserPoint(_target);
            EnsureFrameTimer();
            SyncHintVisual();
            return;
        }
        // Complete straight to the release point at once.
        _previousTarget = _target;
        _tip = _target;
        if (_live.Count > 0 && CursorTrailDrawInkGeometry.Distance(_live[^1], _target) > 1e-6)
        {
            _live.Add(_target);
            _liveWidths.Add(WidthUnits(_pressure));
        }
        Land(fromIntro);
        _live.Clear();
        _liveWidths.Clear();
        _livePath = null;
        InvalidateBoard();
    }

    private void CancelStroke()
    {
        if (!_down)
        {
            return;
        }
        _down = false;
        _downFromIntro = false;
        _keyboardPen = false;
        _live.Clear();
        _liveWidths.Clear();
        _livePath = null;
        UpdateCursorTargets();
        SyncHintVisual();
        InvalidateBoard();
    }

    private void Land(bool fromIntro)
    {
        if (_live.Count == 0)
        {
            return;
        }
        double scale = Scale;
        var item = new BoardItem
        {
            Id = "s" + _nextId++.ToString(CultureInfo.InvariantCulture),
            InkId = _strokeInk,
            Shape = CursorTrailDrawShape.Stroke,
            Samples = new List<BoardPoint>(_live),
            Widths = new List<double>(_liveWidths),
            Width = CursorTrailDrawTokens.CleanWidth / scale,
        };
        CursorTrailDrawCleanShape? clean = EffectiveSnap
            ? CursorTrailDrawRecognizer.Recognize(item.Samples, MinimumSnapPx / scale)
            : null;
        if (clean is { } shape)
        {
            item.Clean = shape;
            item.Shape = shape.Shape;
            if (Animates && item.Samples.Count > 1)
            {
                item.Morph = Morph.Create(
                    CursorTrailDrawInkGeometry.Resample(item.Samples, MorphSamples),
                    shape.Sample(MorphSamples, item.Samples[0]),
                    CursorTrailDrawInkGeometry.ResampleWidths(item.Samples, item.Widths, MorphSamples),
                    Fill(MorphSamples, item.Width),
                    toClean: true);
                EnsureFrameTimer();
            }
        }
        _items.Add(item);

        bool snapped = item.Clean is not null;
        CursorTrailDrawItem published = item.ToPublic();
        if (snapped)
        {
            ShowChip(item);
            if (!fromIntro)
            {
                Announce(string.Format(CultureInfo.InvariantCulture, _texts.Snapped, _texts.ShapeName(item.Shape)));
            }
        }
        else if (!fromIntro)
        {
            Announce(_texts.Added);
        }
        Publish(snapped ? CursorTrailDrawChange.Snapped : CursorTrailDrawChange.Added, published);
    }

    private double WidthUnits(double pressure) =>
        Math.Max(0.4, PenSize * (0.49 + 0.74 * Math.Clamp(pressure, 0.0, 1.0))) / Scale;

    private void StepPen(double dt)
    {
        if (dt <= 0.0)
        {
            return;
        }
        double tau = TipTime(Smoothing);
        double scale = Scale;
        int steps = Math.Max(1, (int)Math.Ceiling(dt / SubStep));
        double h = dt / steps;
        BoardPoint from = _previousTarget;
        for (int k = 1; k <= steps; k++)
        {
            double frac = (double)k / steps;
            var target = new BoardPoint(
                from.X + (_target.X - from.X) * frac,
                from.Y + (_target.Y - from.Y) * frac);
            BoardPoint before = _tip;
            if (tau <= 1e-4)
            {
                _tip = target;
            }
            else
            {
                double alpha = 1.0 - Math.Exp(-h / tau);
                _tip = new BoardPoint(
                    _tip.X + (target.X - _tip.X) * alpha,
                    _tip.Y + (target.Y - _tip.Y) * alpha);
            }
            double moved = CursorTrailDrawInkGeometry.Distance(before, _tip) * scale;
            double pressureTarget = _usePointerPressure ? _pointerPressure : PressureForSpeed(moved / h);
            _pressure += (pressureTarget - _pressure) * (1.0 - Math.Exp(-h / PressureTime));
            if (_strokeTool == CursorTrailDrawTool.Pen && _live.Count > 0
                && CursorTrailDrawInkGeometry.Distance(_live[^1], _tip) * scale >= SampleSpacingPx)
            {
                _live.Add(_tip);
                _liveWidths.Add(WidthUnits(_pressure));
                _liveDirty = true;
            }
        }
        _previousTarget = _target;
        if (_strokeTool == CursorTrailDrawTool.Laser)
        {
            AddLaserPoint(_target);
        }
    }

    private void AddLaserPoint(BoardPoint units)
    {
        if (!Animates)
        {
            return;
        }
        if (_laser.Count > 0 && CursorTrailDrawInkGeometry.Distance(_laser[^1].At, units) * Scale < 0.5)
        {
            return;
        }
        _laser.Add(new LaserPoint(units, _clock));
    }

    // --- Intro sketch ---

    private void BeginIntroIfWanted()
    {
        if (_introDone || !PlaysIntro || _items.Count > 0)
        {
            return;
        }
        _introDone = true;
        if (Animates)
        {
            StartIntro();
        }
        else
        {
            PlaceIntroSketch();
        }
    }

    private void StartIntro()
    {
        _intro = CursorTrailDrawIntro.For(UnitsHigh);
        _introTime = 0.0;
        _introPart = -1;
        _introTool = CursorTrailDrawTool.Pen;
        _cursor = _intro.Parts[0].Path[0];
        UpdateCursorTargets();
        EnsureFrameTimer();
    }

    internal void StopIntro()
    {
        if (_intro is null)
        {
            return;
        }
        _intro = null;
        _introPart = -1;
        if (_down && _downFromIntro)
        {
            if (_strokeTool == CursorTrailDrawTool.Laser)
            {
                _down = false;
                _downFromIntro = false;
            }
            else
            {
                CancelStroke();
            }
        }
        UpdateCursorTargets();
        SyncHintVisual();
        InvalidateBoard();
    }

    private void PlaceIntroSketch()
    {
        var intro = CursorTrailDrawIntro.For(UnitsHigh);
        double scale = Scale;
        foreach (CursorTrailDrawIntro.Part part in intro.Strokes)
        {
            CursorTrailDrawCleanShape? clean = CursorTrailDrawRecognizer.Recognize(part.Path);
            var widths = new List<double>(part.Path.Length);
            double w = WidthUnits(0.75);
            for (int i = 0; i < part.Path.Length; i++)
            {
                widths.Add(w);
            }
            var item = new BoardItem
            {
                Id = "s" + _nextId++.ToString(CultureInfo.InvariantCulture),
                InkId = IntroInkId(part.Ink),
                Samples = new List<BoardPoint>(part.Path),
                Widths = widths,
                Width = CursorTrailDrawTokens.CleanWidth / scale,
                Clean = clean,
                Shape = clean?.Shape ?? CursorTrailDrawShape.Stroke,
            };
            _items.Add(item);
        }
        SyncPublicItems();
        SyncHintVisual();
        InvalidateBoard();
    }

    private string IntroInkId(int index)
    {
        var inks = EffectiveInks;
        if (index == 1)
        {
            for (int i = 0; i < inks.Count; i++)
            {
                if (string.Equals(inks[i].Id, "accent", StringComparison.Ordinal))
                {
                    return inks[i].Id;
                }
            }
            return inks.Count > 1 ? inks[1].Id : CurrentInkId;
        }
        return inks.Count > 0 ? inks[0].Id : CurrentInkId;
    }

    private void StepIntro(double dt)
    {
        if (_intro is null)
        {
            return;
        }
        _introTime += dt * EffectiveSpeed;
        var (position, part) = _intro.Sample(_introTime);
        _cursor = position;
        if (part != _introPart)
        {
            if (_introPart >= 0 && _intro.Parts[_introPart].Down && _down && _downFromIntro)
            {
                MoveStroke(_intro.Parts[_introPart].Path[^1], 0.5);
                EndStroke();
            }
            _introPart = part;
            if (part >= 0)
            {
                CursorTrailDrawIntro.Part p = _intro.Parts[part];
                _introTool = p.Tool;
                if (p.Down)
                {
                    BeginStroke(position, 0.5, usePressure: false, p.Tool, fromIntro: true, ink: IntroInkId(p.Ink));
                }
            }
            UpdateCursorTargets();
        }
        else if (_down && _downFromIntro)
        {
            MoveStroke(position, 0.5);
        }
        if (_intro is not null && _introTime > _intro.End + 0.05)
        {
            _intro = null;
            _introPart = -1;
            UpdateCursorTargets();
            SyncHintVisual();
        }
    }

    // --- Snap Chip imperative animation (zero DOM rebuilds per frame) ---

    private void ShowChip(BoardItem item)
    {
        _chipItem = item;
        _chipText = string.Format(CultureInfo.InvariantCulture, _texts.ChipText, _texts.ShapeName(item.Shape));
        bool wasShown = _chipShown;
        _chipShown = true;
        _chipExiting = false;
        _chipDismissRemaining = CursorTrailDrawTokens.ChipLifetime.TotalSeconds;
        if (!Animates)
        {
            _chipOpacity = 1.0;
            _chipLift = 1.0;
            _chipAnimating = false;
            ApplyChipStyles();
            return;
        }
        _chipElapsed = 0.0;
        _chipStartOpacity = wasShown ? _chipOpacity : 0.0;
        if (!wasShown)
        {
            _chipOpacity = 0.0;
            _chipLift = 0.0;
        }
        _chipAnimating = true;
        ApplyChipStyles();
        EnsureFrameTimer();
    }

    private void HideChip()
    {
        _chipItem = null;
        _chipDismissRemaining = 0.0;
        if (!_chipShown)
        {
            return;
        }
        _chipShown = false;
        if (!Animates)
        {
            _chipOpacity = 0.0;
            _chipLift = 0.0;
            _chipAnimating = false;
            _chipExiting = false;
            ApplyChipStyles();
            return;
        }
        _chipExiting = true;
        _chipElapsed = 0.0;
        _chipStartOpacity = _chipOpacity;
        _chipLift = 1.0;
        _chipAnimating = true;
        ApplyChipStyles();
        EnsureFrameTimer();
    }

    private bool StepChip(double dt)
    {
        bool active = false;
        if (_chipShown && _chipDismissRemaining > 0.0)
        {
            _chipDismissRemaining -= dt;
            if (_chipDismissRemaining <= 0.0)
            {
                HideChip();
            }
            else
            {
                active = true;
            }
        }

        if (_chipAnimating)
        {
            _chipElapsed += dt;
            if (_chipExiting)
            {
                double t = Math.Clamp(_chipElapsed / ChipExitOpacityDuration, 0.0, 1.0);
                double eased = EaseExit(t);
                _chipOpacity = _chipStartOpacity * (1.0 - eased);
                if (t >= 1.0)
                {
                    _chipOpacity = 0.0;
                    _chipExiting = false;
                    _chipAnimating = false;
                }
                else
                {
                    active = true;
                }
            }
            else
            {
                double tOp = Math.Clamp(_chipElapsed / ChipEnterOpacityDuration, 0.0, 1.0);
                _chipOpacity = _chipStartOpacity + (1.0 - _chipStartOpacity) * EaseStandard(tOp);
                var (dx, vel) = SpringSolver.Evaluate(s_chipLiftSpring, -1.0, 0.0, _chipElapsed);
                _chipLift = 1.0 + dx;
                bool springDone = Math.Abs(dx) < 0.002 && Math.Abs(vel) < 0.01;
                if (tOp >= 1.0 && springDone)
                {
                    _chipOpacity = 1.0;
                    _chipLift = 1.0;
                    _chipAnimating = false;
                }
                else
                {
                    active = true;
                }
            }
            ApplyChipStyles();
        }

        return active;
    }

    private void ApplyChipStyles()
    {
        Element? chip = _chipRef.Current;
        if (chip is null)
        {
            return;
        }
        double op = Math.Clamp(_chipOpacity, 0.0, 1.0);
        double ty = _chipExiting ? -6.0 * (1.0 - op) : -8.0 * (1.0 - _chipLift);
        double sc = _chipExiting ? 1.0 : 0.96 + 0.04 * _chipLift;
        bool visible = op > 0.002;

        var vp = new VisualProps
        {
            TranslateY = (float)ty,
            ScaleX = (float)sc,
            ScaleY = (float)sc,
            Opacity = (float)op,
            OriginX = 0f,
            OriginY = 0.5f,
        };
        chip.SetVisualOverride(in vp);

        if (_appliedChipShown != _chipShown)
        {
            _appliedChipShown = _chipShown;
            chip.SetStyleOverride("pointer-events", _chipShown ? "auto" : "none");
            chip.SetAttributeOverride("data-shown", _chipShown ? "true" : "false");
        }
        if (_appliedChipVisible != visible)
        {
            _appliedChipVisible = visible;
            chip.SetStyleOverride("visibility", visible ? "visible" : "hidden");
        }
    }

    private void SyncHintVisual()
    {
        Element? hint = _hintRef.Current;
        if (hint is null)
        {
            return;
        }
        bool showHint = LiveItemCount() == 0 && _intro is null && !_down && !string.IsNullOrEmpty(Hint);
        if (_appliedHintShown != showHint)
        {
            _appliedHintShown = showHint;
            hint.SetStyleOverride("opacity", showHint ? "1" : "0");
        }
    }

    private void SyncHintAndChipVisuals()
    {
        SyncHintVisual();
        ApplyChipStyles();
    }

    // --- Single Frame Loop ---

    private bool NeedsFrameLoop()
    {
        if (_down || _intro is not null || _held.Count > 0 || _laser.Count > 0)
        {
            return true;
        }
        if (_chipAnimating || (_chipShown && _chipDismissRemaining > 0.0))
        {
            return true;
        }
        if (Math.Abs(_ringOpacity - _ringTarget) > 1e-3 || Math.Abs(_nibOpacity - _nibTarget) > 1e-3)
        {
            return true;
        }
        for (int i = 0; i < _items.Count; i++)
        {
            if (_items[i].Morph is not null || _items[i].Removing)
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureFrameTimer()
    {
        if (_frameTimer is not null || Root?.Clock is null || !IsMounted)
        {
            return;
        }
        _hasLastTickClock = true;
        _lastTickClock = Root.Clock.Now;
        _onFrameTickDelegate ??= OnFrameTick;
        _frameTimer = Root.Clock.Schedule(s_frameInterval, _onFrameTickDelegate);
    }

    private void StopFrameTimer()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastTickClock = false;
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            return;
        }
        if (DemoViewport.Enabled && _intro is not null && _activePointerId < 0 &&
            (!_down || _downFromIntro) &&
            (_viewport ??= new(_rootRef, EnsureFrameTimer)).WaitIfHidden(Root))
            return;

        double dt = s_frameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            if (_hasLastTickClock)
            {
                double elapsed = (clock.Now - _lastTickClock).TotalSeconds;
                if (elapsed > 0.0)
                {
                    dt = elapsed;
                }
            }
            _lastTickClock = clock.Now;
            _hasLastTickClock = true;
        }

        if (Step(dt))
        {
            EnsureFrameTimer();
        }
    }

    /// <summary>Advances the board simulation by <paramref name="dt"/> seconds; returns true while anything still moves.</summary>
    internal bool Step(double dt)
    {
        dt = Math.Clamp(dt, 0.0, 0.1);
        _clock += dt;

        BoardPoint prevCursor = _cursor;
        double prevRing = _ringOpacity;
        double prevNib = _nibOpacity;
        int prevLaserCount = _laser.Count;
        bool prevIntro = _intro is not null;
        bool prevLiveDirty = _liveDirty;

        StepIntro(dt);
        StepKeyboard(dt);
        if (_down)
        {
            StepPen(dt);
        }

        bool moving = _down || _intro is not null || _held.Count > 0;
        bool visualChanged = _cursor != prevCursor || (_liveDirty && !prevLiveDirty) || prevIntro != (_intro is not null);

        // Laser: points older than LaserFade / Speed drop off the tail.
        double fade = Math.Max(0.05, LaserFade.TotalSeconds) / EffectiveSpeed;
        int drop = 0;
        while (drop < _laser.Count && _clock - _laser[drop].Time > fade)
        {
            drop++;
        }
        if (drop > 0)
        {
            _laser.RemoveRange(0, drop);
        }
        if (_laser.Count > 0 || prevLaserCount > 0)
        {
            visualChanged = true;
        }
        if (_laser.Count > 0)
        {
            moving = true;
        }

        // Snap/keep springs and undo/clear item fade-outs.
        for (int i = 0; i < _items.Count; i++)
        {
            BoardItem item = _items[i];
            if (item.Morph is { } morph)
            {
                morph.Time += dt * EffectiveSpeed;
                visualChanged = true;
                if (morph.Time >= SnapSwap)
                {
                    item.Morph = null;
                    item.Invalidate();
                }
                else
                {
                    moving = true;
                }
            }
            if (item.Removing)
            {
                item.Fade -= dt / FadeSeconds;
                visualChanged = true;
                if (item.Fade <= 0.0)
                {
                    _items.RemoveAt(i);
                    i--;
                    continue;
                }
                moving = true;
            }
        }

        if (StepCursorFade(dt))
        {
            moving = true;
        }
        if (Math.Abs(_ringOpacity - prevRing) > 1e-5 || Math.Abs(_nibOpacity - prevNib) > 1e-5)
        {
            visualChanged = true;
        }
        if (StepChip(dt))
        {
            moving = true;
        }

        if (visualChanged)
        {
            InvalidateBoard();
        }
        return moving;
    }

    private void StepKeyboard(double dt)
    {
        if (_held.Count == 0)
        {
            return;
        }
        int x = (_held.Contains(PhysicalKey.ArrowRight) ? 1 : 0) - (_held.Contains(PhysicalKey.ArrowLeft) ? 1 : 0);
        int y = (_held.Contains(PhysicalKey.ArrowDown) ? 1 : 0) - (_held.Contains(PhysicalKey.ArrowUp) ? 1 : 0);
        if (x == 0 && y == 0)
        {
            return;
        }
        double speed = (_shift ? KeySlowPx : KeySpeedPx) / Scale;
        double length = Math.Sqrt(x * x + y * y);
        var next = new BoardPoint(
            Math.Clamp(_cursor.X + x / length * speed * dt, 0.0, UnitsWide),
            Math.Clamp(_cursor.Y + y / length * speed * dt, 0.0, UnitsHigh));
        _cursor = next;
        if (_down && !_downFromIntro)
        {
            MoveStroke(next, 0.5);
        }
    }

    private void UpdateCursorTargets()
    {
        CursorTrailDrawTool tool = _intro is not null ? _introTool : (_down ? _strokeTool : EffectiveTool);
        bool virtualCursor = _intro is not null || _keyboard;
        bool shown = virtualCursor || (_hovering && _pointerType != PointerType.Touch);
        if (!shown)
        {
            _ringTarget = 0.0;
            _nibTarget = 0.0;
        }
        else if (tool == CursorTrailDrawTool.Laser)
        {
            _ringTarget = _down ? 0.5 : 0.32;
            _nibTarget = 0.92;
        }
        else
        {
            _ringTarget = virtualCursor ? (_down && !_downFromIntro ? 0.5 : 0.32) : 0.0;
            _nibTarget = 0.55;
        }
        if (!Animates)
        {
            _ringOpacity = _ringTarget;
            _nibOpacity = _nibTarget;
        }
        if (Math.Abs(_ringOpacity - _ringTarget) > 1e-3 || Math.Abs(_nibOpacity - _nibTarget) > 1e-3)
        {
            EnsureFrameTimer();
        }
        InvalidateBoard();
    }

    private bool StepCursorFade(double dt)
    {
        double rate = dt / FadeSeconds;
        _ringOpacity = Approach(_ringOpacity, _ringTarget, rate);
        _nibOpacity = Approach(_nibOpacity, _nibTarget, rate);
        return Math.Abs(_ringOpacity - _ringTarget) > 1e-3 || Math.Abs(_nibOpacity - _nibTarget) > 1e-3;
    }

    private static double Approach(double value, double target, double rate)
    {
        double next = value + (target - value) * Math.Min(1.0, rate * 3.0);
        return Math.Abs(next - target) < 0.004 ? target : next;
    }

    // --- Painting on DrawingSurface ---

    private void PaintBoard(DrawingSurfacePaintContext ctx)
    {
        Rect rect = ctx.ContentBox;
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }

        _surfaceBox = rect;
        if (float.IsFinite(ctx.Scale) && ctx.Scale > 0f)
        {
            _surfaceDpi = Math.Clamp(ctx.Scale, 0.5f, 4f);
        }

        DrawingContext dc = ctx.DrawingContext;
        ArcDesignTokens tokens = ArcThemeManager.PeekTokens();
        IReadOnlyList<CursorTrailDrawInk> inks = EffectiveInks;
        Color effectiveAccent = AccentColor ?? tokens.Accent;

        DrawGrid(dc, rect, tokens.Border, _surfaceDpi);

        double scale = rect.Width / UnitsWide;
        dc.Save();
        dc.Translate(rect.Left, rect.Top);
        dc.Transform(Matrix3x2.CreateScale((float)scale, (float)scale));

        for (int i = 0; i < _items.Count; i++)
        {
            DrawItem(dc, _items[i], scale, inks, tokens, effectiveAccent);
        }
        DrawLive(dc, scale, inks, tokens, effectiveAccent);
        DrawLaser(dc, scale, effectiveAccent);
        DrawCursor(dc, scale, inks, tokens, effectiveAccent);

        dc.Restore();
    }

    private void DrawGrid(DrawingContext dc, Rect rect, Color gridColor, float dpi)
    {
        const double spacing = CursorTrailDrawTokens.GridSpacing;
        const double radius = CursorTrailDrawTokens.GridDotRadius;

        int stripW = Math.Clamp((int)Math.Ceiling(rect.Width * dpi), 1, 4096);
        int stripH = Math.Clamp((int)Math.Round(spacing * dpi), 8, 128);

        if (_gridStripBitmap is null || _gridStripBitmap.IsDisposed
            || _gridStripWidthPx != stripW || _gridStripHeightPx != stripH
            || _gridStripColor != gridColor || MathF.Abs(_gridStripDpi - dpi) > 1e-3f)
        {
            RebuildGridStrip(stripW, stripH, gridColor, spacing, radius, dpi);
        }

        if (_gridStripBitmap is not null)
        {
            float logicalRowH = (float)spacing;
            for (float y = rect.Top; y < rect.Bottom; y += logicalRowH)
            {
                float rowH = MathF.Min(logicalRowH, rect.Bottom - y);
                float srcH = rowH / logicalRowH * stripH;
                dc.DrawImage(
                    _gridStripBitmap,
                    new Rect(0f, 0f, stripW, srcH),
                    new Rect(rect.Left, y, rect.Width, rowH),
                    ImageSampling.Nearest);
            }
        }
    }

    private void RebuildGridStrip(int stripW, int stripH, Color color, double spacing, double radius, float dpi)
    {
        var bmp = new Bitmap(new PixelSize(stripW, stripH), PixelFormat.Bgra8888);
        double stepPx = spacing * dpi;
        double cy = stripH * 0.5;
        double rPx = radius * (stripH / spacing);
        double baseAlpha = Math.Clamp((double)color.A, 0.0, 1.0);
        int[] rowBuf = new int[stripW];

        // Clear all rows first, then splat only the pixels around each dot center
        for (int y = 0; y < stripH; y++)
        {
            bmp.GetRow(y).Clear();
        }

        int dotSpan = (int)Math.Ceiling(rPx + 1.0);
        int yMin = Math.Max(0, (int)Math.Floor(cy - dotSpan));
        int yMax = Math.Min(stripH - 1, (int)Math.Ceiling(cy + dotSpan));

        for (int y = yMin; y <= yMax; y++)
        {
            Array.Clear(rowBuf, 0, stripW);
            double dy = (y + 0.5) - cy;
            double dySq = dy * dy;
            for (double cx = stepPx * 0.5; cx < stripW + dotSpan; cx += stepPx)
            {
                int xMin = Math.Max(0, (int)Math.Floor(cx - dotSpan));
                int xMax = Math.Min(stripW - 1, (int)Math.Ceiling(cx + dotSpan));
                for (int x = xMin; x <= xMax; x++)
                {
                    double dx = (x + 0.5) - cx;
                    double dist = Math.Sqrt(dx * dx + dySq);
                    double cov = Math.Clamp(rPx + 0.5 - dist, 0.0, 1.0);
                    double a = baseAlpha * cov;
                    if (a > 0.001)
                    {
                        int ai = Math.Clamp((int)Math.Round(a * 255.0), 0, 255);
                        int ri = Math.Min(ai, (int)Math.Round(color.R * 255.0 * a));
                        int gi = Math.Min(ai, (int)Math.Round(color.G * 255.0 * a));
                        int bi = Math.Min(ai, (int)Math.Round(color.B * 255.0 * a));
                        rowBuf[x] = (ai << 24) | (ri << 16) | (gi << 8) | bi;
                    }
                }
            }
            CopyRow(rowBuf, bmp.GetRow(y));
        }

        bmp.Invalidate();
        _gridStripBitmap?.Dispose();
        _gridStripBitmap = bmp;
        _gridStripWidthPx = stripW;
        _gridStripHeightPx = stripH;
        _gridStripColor = color;
        _gridStripDpi = dpi;
    }

    private static void CopyRow(int[] src, Span<byte> dst)
    {
        if (BitConverter.IsLittleEndian)
        {
            MemoryMarshal.AsBytes(src.AsSpan()).CopyTo(dst);
            return;
        }
        for (int x = 0; x < src.Length; x++)
        {
            int px = src[x];
            int o = x * 4;
            dst[o] = (byte)px;
            dst[o + 1] = (byte)(px >> 8);
            dst[o + 2] = (byte)(px >> 16);
            dst[o + 3] = (byte)(px >> 24);
        }
    }

    private void DrawItem(
        DrawingContext dc,
        BoardItem item,
        double scale,
        IReadOnlyList<CursorTrailDrawInk> inks,
        ArcDesignTokens tokens,
        Color effectiveAccent)
    {
        Color color = ResolveInkColor(item.InkId, inks, tokens, effectiveAccent);
        if (item.Removing)
        {
            double alpha = Math.Clamp(1.0 - EaseExit(Math.Clamp(1.0 - item.Fade, 0.0, 1.0)), 0.0, 1.0);
            if (alpha <= 0.002)
            {
                return;
            }
            color = ArcSpecialParts.WithAlpha(color, (float)(color.A * alpha));
        }

        if (item.Morph is { } morph)
        {
            BoardPoint[] points = morph.Current();
            double[] widths = morph.CurrentWidths();
            CursorTrailDrawInkGeometry.Build(
                points,
                widths,
                points.Length,
                StartTaperPx / scale,
                morph.ToClean ? 0.0 : EndTaperPx / scale,
                _outline);
            if (CursorTrailDrawInkGeometry.ToPath(_outline, _pathBuilder) is { } morphPath)
            {
                dc.FillPath(morphPath, color);
            }
            return;
        }

        if (item.Clean is { } clean)
        {
            item.CleanPath ??= CursorTrailDrawInkGeometry.CenterlinePath(clean.Centerline(), clean.IsClosed);
            dc.StrokePath(item.CleanPath, color, new Stroke((float)item.Width, StrokeCap.Round, StrokeJoin.Round));
            return;
        }

        if (item.InkPath is null)
        {
            CursorTrailDrawInkGeometry.Build(
                item.Samples,
                item.Widths,
                item.Samples.Count,
                StartTaperPx / scale,
                EndTaperPx / scale,
                _outline);
            item.InkPath = CursorTrailDrawInkGeometry.ToPath(_outline, _pathBuilder);
        }
        if (item.InkPath is not null)
        {
            dc.FillPath(item.InkPath, color);
        }
    }

    private void DrawLive(
        DrawingContext dc,
        double scale,
        IReadOnlyList<CursorTrailDrawInk> inks,
        ArcDesignTokens tokens,
        Color effectiveAccent)
    {
        if (!_down || _strokeTool != CursorTrailDrawTool.Pen || _live.Count == 0)
        {
            return;
        }
        if (_liveDirty || _livePath is null)
        {
            _liveDirty = false;
            CursorTrailDrawInkGeometry.Build(_live, _liveWidths, _live.Count, StartTaperPx / scale, 0.0, _outline);
            _livePath = CursorTrailDrawInkGeometry.ToPath(_outline, _pathBuilder);
        }
        if (_livePath is not null)
        {
            Color color = ResolveInkColor(_strokeInk, inks, tokens, effectiveAccent);
            dc.FillPath(_livePath, color);
        }
    }

    private void DrawLaser(DrawingContext dc, double scale, Color effectiveAccent)
    {
        if (_laser.Count < 2)
        {
            return;
        }
        double fade = Math.Max(0.05, LaserFade.TotalSeconds) / EffectiveSpeed;
        double head = CursorTrailDrawTokens.LaserWidth / scale;
        _laserPoints.Clear();
        _laserWidths.Clear();
        for (int i = 0; i < _laser.Count; i++)
        {
            LaserPoint point = _laser[i];
            double age = Math.Clamp((_clock - point.Time) / fade, 0.0, 1.0);
            _laserPoints.Add(point.At);
            _laserWidths.Add(head * (1.0 - age));
        }
        CursorTrailDrawInkGeometry.Build(_laserPoints, _laserWidths, _laserPoints.Count, 0.0, 0.0, _outline);
        if (CursorTrailDrawInkGeometry.ToPath(_outline, _pathBuilder) is { } path)
        {
            dc.FillPath(path, ArcSpecialParts.WithAlpha(effectiveAccent, (float)(effectiveAccent.A * 0.9)));
        }
    }

    private void DrawCursor(
        DrawingContext dc,
        double scale,
        IReadOnlyList<CursorTrailDrawInk> inks,
        ArcDesignTokens tokens,
        Color effectiveAccent)
    {
        if (_ringOpacity <= 0.003 && _nibOpacity <= 0.003)
        {
            return;
        }
        CursorTrailDrawTool tool = _intro is not null ? _introTool : (_down ? _strokeTool : EffectiveTool);
        bool laser = tool == CursorTrailDrawTool.Laser;
        Color color = laser
            ? effectiveAccent
            : ResolveInkColor(_intro is not null && _down ? _strokeInk : CurrentInkId, inks, tokens, effectiveAccent);

        float cx = (float)_cursor.X;
        float cy = (float)_cursor.Y;
        float ring = (float)((laser ? CursorTrailDrawTokens.LaserRingRadius : CursorTrailDrawTokens.PenRingRadius) / scale);
        float nib = (float)((laser ? CursorTrailDrawTokens.LaserDotRadius : CursorTrailDrawTokens.PenNibRadius) / scale);

        if (_ringOpacity > 0.003)
        {
            Color ringColor = ArcSpecialParts.WithAlpha(color, (float)(color.A * _ringOpacity));
            ArcSpecialParts.StrokeCircle(dc, cx, cy, ring, ringColor, new Stroke((float)(CursorTrailDrawTokens.CursorThickness / scale)));
        }
        if (_nibOpacity > 0.003)
        {
            Color nibColor = ArcSpecialParts.WithAlpha(color, (float)(color.A * _nibOpacity));
            ArcSpecialParts.DrawCircle(dc, cx, cy, nib, nibColor);
        }
    }

    // --- Helpers ---

    private void Publish(CursorTrailDrawChange change, CursorTrailDrawItem? item)
    {
        SyncPublicItems();
        BumpUi();
        SyncHintAndChipVisuals();
        OnItemsChanged?.Invoke(change, item, _publicItems);
    }

    private void SyncPublicItems()
    {
        var list = new List<CursorTrailDrawItem>(_items.Count);
        for (int i = 0; i < _items.Count; i++)
        {
            if (!_items[i].Removing)
            {
                list.Add(_items[i].ToPublic());
            }
        }
        _publicItems = list;
    }

    private int LiveItemCount()
    {
        int count = 0;
        for (int i = 0; i < _items.Count; i++)
        {
            if (!_items[i].Removing)
            {
                count++;
            }
        }
        return count;
    }

    private void Announce(string message)
    {
        LastAnnouncement = message;
        _announceCount++;
        _announcement = (_announceCount % 2 == 0) ? message + "\u200B" : message;
    }

    private void BumpUi()
    {
        if (IsMounted)
        {
            _uiVersion.Update(static v => v + 1);
        }
    }

    private void InvalidateBoard() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private string ResolveSelectedInkId(string? selected)
    {
        var inks = EffectiveInks;
        if (selected is not null)
        {
            for (int i = 0; i < inks.Count; i++)
            {
                if (string.Equals(inks[i].Id, selected, StringComparison.Ordinal))
                {
                    return selected;
                }
            }
        }
        for (int i = 0; i < inks.Count; i++)
        {
            if (inks[i].IsVisible && inks[i].IsEnabled)
            {
                return inks[i].Id;
            }
        }
        return inks.Count > 0 ? inks[0].Id : "ink";
    }

    private static Color ResolveInkColor(
        string id,
        IReadOnlyList<CursorTrailDrawInk> inks,
        ArcDesignTokens tokens,
        Color effectiveAccent)
    {
        for (int i = 0; i < inks.Count; i++)
        {
            if (string.Equals(inks[i].Id, id, StringComparison.Ordinal) && inks[i].Color is { } inkColor)
            {
                return inkColor;
            }
        }
        if (string.Equals(id, "accent", StringComparison.OrdinalIgnoreCase))
        {
            return effectiveAccent;
        }
        if (string.Equals(id, "red", StringComparison.OrdinalIgnoreCase))
        {
            return tokens.Danger;
        }
        return tokens.Foreground;
    }

    private Point ToLocalPoint(PointerEvent e)
    {
        Element? el = _surfaceRef.Current ?? e.CurrentTarget;
        if (el is null)
        {
            return e.Position;
        }
        Rect b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f)
        {
            b = el.GetBoundingClientRect();
        }
        return new Point(
            Math.Clamp(e.Position.X - b.Left, 0f, MathF.Max(0f, b.Width)),
            Math.Clamp(e.Position.Y - b.Top, 0f, MathF.Max(0f, b.Height)));
    }

    private BoardPoint ToUnits(Point px)
    {
        double s = Scale;
        return new BoardPoint(px.X / s, px.Y / s);
    }

    private static double[] Fill(int n, double value)
    {
        var values = new double[n];
        Array.Fill(values, value);
        return values;
    }

    private static int ParseId(string id) =>
        id.Length > 1 && id[0] == 's' && int.TryParse(id.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int n)
            ? n
            : -1;

    // Cubic-bezier(0.22, 1, 0.36, 1) standard Arc deceleration curve
    private static double EaseStandard(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return CubicBezierY(0.22, 1.0, 0.36, 1.0, t);
    }

    // Cubic-bezier(0.4, 0, 1, 1) Arc exit curve
    private static double EaseExit(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return CubicBezierY(0.4, 0.0, 1.0, 1.0, t);
    }

    private static double CubicBezierY(double x1, double y1, double x2, double y2, double x)
    {
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6)
            {
                break;
            }
            u = Math.Clamp(u - (bx - x) / dx, 0.0, 1.0);
        }
        double iu = 1.0 - u;
        return 3.0 * iu * iu * u * y1 + 3.0 * iu * u * u * y2 + u * u * u;
    }
}
