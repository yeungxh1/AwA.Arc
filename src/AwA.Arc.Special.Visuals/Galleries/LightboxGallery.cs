using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Threading;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIPortal = AwAUI.UI.Portal;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One photograph entry inside <see cref="LightboxGallery"/>.</summary>
public sealed class LightboxGalleryImage
{
    private double _aspectRatio = 1.45;

    /// <summary>Stable identifier for the photo entry.</summary>
    public string Id { get; set; } = "";

    /// <summary>Short title of the photograph.</summary>
    public string Title { get; set; } = "";

    /// <summary>Caption line shown under the picture in the lightbox.</summary>
    public string? Caption { get; set; }

    /// <summary>Accessible description read by assistive technology; falls back to <see cref="Caption"/> or <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Optional full-resolution bitmap shown in the lightbox.</summary>
    public Bitmap? Source { get; set; }

    /// <summary>Optional smaller bitmap for the grid tile; null uses <see cref="Source"/>.</summary>
    public Bitmap? Thumbnail { get; set; }

    /// <summary>Optional custom vector painter invoked when no <see cref="Source"/> bitmap is provided.</summary>
    public Action<DrawingContext, Rect>? Painter { get; set; }

    /// <summary>Optional offline ArcGallery landscape scene index (0..11) for procedural artwork.</summary>
    public int? SceneIndex { get; set; }

    /// <summary>Optional sky/accent tint override for procedural artwork.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Natural width divided by height; shapes the lightbox photo frame.</summary>
    public double AspectRatio
    {
        get => _aspectRatio;
        set
        {
            _aspectRatio = value;
            HasExplicitAspectRatio = true;
        }
    }

    internal bool HasExplicitAspectRatio { get; private set; }

    /// <summary>Arbitrary caller payload associated with this image.</summary>
    public object? Tag { get; set; }
}

/// <summary>
/// A responsive grid of photographs that opens any tile into a full-viewport lightbox with shared-element
/// crop-expanding zoom flight, backdrop-blurred dark scrim, 3-slot horizontal swipe carousel with momentum
/// projection and rubber-band ends, anchored wheel/double-click/button zoom with rubber-banded pan &amp; coast,
/// vertical pull-to-dismiss, full keyboard navigation, and Full/Reduced/Off motion compliance.
/// All per-frame motion paints directly on <see cref="DrawingSurface"/> and imperative style overrides
/// with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class LightboxGallery : Component
{
    private enum LightboxPhase
    {
        Closed,
        Opening,
        Open,
        Closing,
    }

    private enum DragMode
    {
        None,
        Swipe,
        Dismiss,
        Pan,
    }

    private const float DragSlopPx = 5f;
    private const double DoubleTapMaxMs = 320.0;
    private const float DoubleTapMaxDistPx = 18f;
    private const int VelocitySampleCapacity = 6;
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly Filter s_backdropBlurFilter = CreateBackdropBlurFilter(10f, 1.05f);

    // Discrete structural/chrome triggers (NEVER mutated inside the 60fps animation tick!).
    private readonly State<int> _layoutRevision = new(0);
    private readonly State<int> _portalRevision = new(0);
    private readonly State<int> _chromeRevision = new(0);

    // Element refs for imperative zero-rebuild updates.
    private static int s_nextId;
    private readonly string _idBase = "arc-lightbox-gallery-" + Interlocked.Increment(ref s_nextId).ToString(CultureInfo.InvariantCulture);
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _lightboxSurfaceRef = new();
    private readonly Ref<Element> _viewerRef = new();
    private readonly Ref<Element> _chromeRef = new();
    private readonly List<Ref<Element>> _tileButtonRefs = new();
    private readonly List<Ref<Element>> _tileFaceRefs = new();
    private readonly List<Ref<Element>> _tileMediaRefs = new();

    // Responsive sizing state.
    private double _gridWidth;
    private Size _viewportSize = new(960f, 640f);
    private int _renderedColumns = 3;

    // Lifecycle & open state.
    private bool _initialized;
    private int? _lastControlledOpenIndex;
    private LightboxPhase _phase = LightboxPhase.Closed;
    private int _shownIndex = -1;
    private int _prevSlotIndex = -1;
    private int _nextSlotIndex = -1;
    private int _hiddenTileIndex = -1;
    private int _focusIndex;
    private bool _flies;
    private bool _isZoomedFlag;
    private int _rotationDegrees;

    // Shared-element flight state.
    private Rect _flightSourceRect;
    private Rect _closeStartRect;
    private bool _hasCloseStartRect;
    private double _flightProgress;
    private double _flightVel;
    private double _flightTarget;
    private SpringSpec _flightSpring = LightboxFlightMath.OpenSpring;
    private bool _flightAnimating;

    // Tweened scrim, chrome, view fade, and reduced-motion photo cross-fade.
    private double _scrimProgress;
    private double _scrimStart;
    private double _scrimTarget;
    private double _scrimElapsedMs;
    private double _scrimDurationMs;
    private bool _scrimAnimating;

    private double _chromeProgress;
    private double _chromeStart;
    private double _chromeTarget;
    private double _chromeElapsedMs;
    private double _chromeDelayMs;
    private double _chromeDurationMs;
    private bool _chromeAnimating;

    private double _viewFade = 1.0;
    private double _viewFadeStart = 1.0;
    private double _viewFadeTarget = 1.0;
    private double _viewFadeElapsedMs;
    private double _viewFadeDurationMs;
    private bool _viewFadeAnimating;

    private double _photoFade = 1.0;
    private double _photoFadeElapsedMs;
    private bool _photoFadeAnimating;

    // Horizontal swipe slide spring.
    private double _slideOffset;
    private double _slideVel;
    private bool _slideAnimating;

    // Vertical pull-to-dismiss spring.
    private double _dismissOffset;
    private double _dismissVel;
    private bool _dismissAnimating;

    // Anchored pan & zoom spring.
    private LightboxPanZoom _panZoom = LightboxPanZoom.Identity;
    private LightboxPanZoom _zoomFrom = LightboxPanZoom.Identity;
    private LightboxPanZoom _zoomTo = LightboxPanZoom.Identity;
    private double _zoomProgress = 1.0;
    private double _zoomVel;
    private bool _zoomAnimating;

    // Tile hover scale animations (imperative visual slots, zero DOM rebuilds or restyles).
    private double[] _tileHoverScale = Array.Empty<double>();
    private double[] _tileHoverTarget = Array.Empty<double>();
    private int _hoveredTileIndex = -1;
    private int _pressedTileIndex = -1;
    private int _buildVersion;

    // Active pointer gesture tracking on lightbox viewport.
    private bool _pointerDown;
    private long _pointerId = -1;
    private Point _pointerDownPos;
    private Point _pointerLastPos;
    private bool _dragActive;
    private DragMode _dragMode;
    private double _dragStartScalar;
    private LightboxPanZoom _panStart = LightboxPanZoom.Identity;
    private readonly (double TimeMs, float X, float Y)[] _velSamples = new (double, float, float)[VelocitySampleCapacity];
    private int _velSampleCount;
    private int _velSampleHead;

    // Double-tap / double-click tracker.
    private double _lastTapMs = -10000.0;
    private Point _lastTapPos;

    // Frame loop timer.
    private IDisposable? _animTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    // Snapshot of currently rendered images for pointer/paint handlers.
    private IReadOnlyList<LightboxGalleryImage> _renderedImages = LightboxGalleryArt.DefaultLandscapes;

    /// <summary>The pictures to display; defaults to the twelve official ArcGallery landscapes.</summary>
    public IReadOnlyList<LightboxGalleryImage>? Images { get; set; }

    /// <summary>Controlled index of the open picture (-1 when closed); null uses internal state.</summary>
    public int? OpenIndex { get; set; }

    /// <summary>Initial open picture index when uncontrolled (default -1, closed).</summary>
    public int DefaultOpenIndex { get; set; } = -1;

    /// <summary>Fixed column count; 0 (default) fits as many columns as <see cref="MinTileWidth"/> allows.</summary>
    public int Columns { get; set; }

    /// <summary>Minimum tile width in px before the responsive grid drops a column (default 160).</summary>
    public double MinTileWidth { get; set; } = 160.0;

    /// <summary>Tile width divided by height (default 1.0 for square tiles; 1.5 for 3:2 wide tiles).</summary>
    public double TileAspectRatio { get; set; } = 1.0;

    /// <summary>Gap between grid tiles in px (default 8, matching <c>LightboxGalleryToken.TileSpacing</c>).</summary>
    public double Spacing { get; set; } = LightboxTokens.TileSpacing;

    /// <summary>Maximum zoom multiple of the fitted photo size (default 4.0, clamped to 1..16).</summary>
    public double MaxZoom { get; set; } = 4.0;

    /// <summary>Optional maximum width of the tile grid container in px.</summary>
    public double? MaxWidth { get; set; }

    /// <summary>Optional custom lightbox backdrop color; null uses official <c>#F00B0B0D</c> near-black.</summary>
    public Color? Backdrop { get; set; }

    /// <summary>Whether to show a subtle thumbnail filmstrip in the lightbox bottom bar (default false).</summary>
    public bool ShowFilmstrip { get; set; }

    /// <summary>When true, disables backdrop blur behind the dark lightbox scrim.</summary>
    public bool ReduceTransparency { get; set; }

    /// <summary>Optional motion level override for testing/demos; null reads <see cref="ArcThemeManager"/>.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Accessible name of the gallery and lightbox dialog (default "Photos").</summary>
    public string Label { get; set; } = "Photos";

    /// <summary>Format announcing a photo; {0} is 1-based position and {1} is count.</summary>
    public string ImageNameFormat { get; set; } = "Photo {0} of {1}";

    /// <summary>Accessible label of the close button (default "Close").</summary>
    public string CloseLabel { get; set; } = "Close";

    /// <summary>Accessible label of the previous button (default "Previous photo").</summary>
    public string PreviousLabel { get; set; } = "Previous photo";

    /// <summary>Accessible label of the next button (default "Next photo").</summary>
    public string NextLabel { get; set; } = "Next photo";

    /// <summary>Accessible label of the zoom in button (default "Zoom in").</summary>
    public string ZoomInLabel { get; set; } = "Zoom in";

    /// <summary>Accessible label of the zoom out button (default "Zoom out").</summary>
    public string ZoomOutLabel { get; set; } = "Zoom out";

    /// <summary>Accessible label of the rotate counter-clockwise button (default "Rotate counter-clockwise").</summary>
    public string RotateLeftLabel { get; set; } = "Rotate counter-clockwise";

    /// <summary>Accessible label of the rotate clockwise button (default "Rotate clockwise").</summary>
    public string RotateRightLabel { get; set; } = "Rotate clockwise";

    /// <summary>Invoked whenever the open photo index changes (-1 and null when closed).</summary>
    public Action<int, LightboxGalleryImage?>? OnOpenIndexChanged { get; set; }

    /// <summary>Invoked whenever the zoomed state flips between 1x and zoomed in.</summary>
    public Action<bool>? OnZoomChanged { get; set; }

    /// <summary>Invoked with this gallery instance when mounted, for code-driven <see cref="Open"/> calls.</summary>
    public Action<LightboxGallery>? OnReady { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>True while the lightbox is open or opening.</summary>
    public bool IsOpen => _phase is LightboxPhase.Opening or LightboxPhase.Open;

    /// <summary>True while the currently open picture is zoomed beyond 1x.</summary>
    public bool IsZoomed => _isZoomedFlag;

    /// <summary>Index of the currently open photo, or -1 when closed.</summary>
    public int CurrentOpenIndex => IsOpen ? _shownIndex : -1;

    /// <summary>Current clockwise rotation angle of the open photo in degrees (0, 90, 180, or 270).</summary>
    public int RotationDegrees => _rotationDegrees;

    /// <summary>Total number of pictures currently bound to the gallery.</summary>
    public int Count => ResolveImages().Count;

    // Internal inspection hooks for unit & fidelity tests.
    internal double FlightProgress => _flightProgress;
    internal double ScrimProgress => _scrimProgress;
    internal double ChromeProgress => _chromeProgress;
    internal double SlideOffset => _slideOffset;
    internal double DismissOffset => _dismissOffset;
    internal LightboxPanZoom CurrentView => _panZoom;
    internal int RenderedColumnCount => _renderedColumns;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private double EffectiveMaxZoom => double.IsFinite(MaxZoom) ? Math.Clamp(MaxZoom, 1.0, 16.0) : 4.0;

    private double EffectiveSpacing => double.IsFinite(Spacing) && Spacing >= 0.0 ? Spacing : LightboxTokens.TileSpacing;

    private double EffectiveMinTileWidth => double.IsFinite(MinTileWidth) && MinTileWidth > 0.0 ? MinTileWidth : 160.0;

    private double EffectiveTileAspectRatio => double.IsFinite(TileAspectRatio) && TileAspectRatio > 0.0 ? TileAspectRatio : 1.0;

    private double Pitch => Math.Max(1.0, _viewportSize.Width) + LightboxTokens.SlideGap;

    private IReadOnlyList<LightboxGalleryImage> ResolveImages()
        => Images is { Count: > 0 } custom ? custom : LightboxGalleryArt.DefaultLandscapes;

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    /// <summary>Opens the lightbox on <paramref name="index"/>, or moves to it when already open.</summary>
    public void Open(int index)
    {
        var images = ResolveImages();
        if (index < 0 || index >= images.Count)
        {
            return;
        }
        OpenOrMoveCore(index, images, fromSwipe: false, swipeOffset: 0.0, swipeVelocity: 0.0);
    }

    /// <summary>Closes the lightbox; under Full motion the picture flies back into its grid tile.</summary>
    public void Close() => CloseCore(restoreFocus: true);

    /// <summary>Advances to the next picture; returns false at the end or while closed.</summary>
    public bool ShowNext() => MoveRelative(1);

    /// <summary>Moves to the previous picture; returns false at the first picture or while closed.</summary>
    public bool ShowPrevious() => MoveRelative(-1);

    /// <summary>Zooms about the center of the lightbox viewport by <paramref name="factor"/>.</summary>
    public void ZoomBy(double factor)
        => ZoomByCore(factor, _viewportSize.Width * 0.5, _viewportSize.Height * 0.5, animate: true);

    /// <summary>Resets zoom and pan back to the fitted full frame.</summary>
    public void ResetZoom() => GoToZoom(LightboxPanZoom.Identity, animate: true);

    /// <summary>Rotates the currently open photo 90° clockwise.</summary>
    public void RotateClockwise() => SetRotation((_rotationDegrees + 90) % 360);

    /// <summary>Rotates the currently open photo 90° counter-clockwise.</summary>
    public void RotateCounterClockwise() => SetRotation((_rotationDegrees + 270) % 360);

    /// <summary>Resets the open photo's rotation back to 0°.</summary>
    public void ResetRotation() => SetRotation(0);

    private void SetRotation(int degrees)
    {
        int normalized = ((degrees % 360) + 360) % 360;
        if (!IsOpen || normalized == _rotationDegrees)
        {
            return;
        }
        _rotationDegrees = normalized;
        _panZoom = ClampPanZoom(_panZoom);
        UpdateRootAttributes();
        InvalidateViewport();
    }

    private bool MoveRelative(int delta)
    {
        var images = ResolveImages();
        if (!IsOpen)
        {
            return false;
        }
        int target = _shownIndex + delta;
        if (target < 0 || target >= images.Count || target == _shownIndex)
        {
            return false;
        }
        OpenOrMoveCore(target, images, fromSwipe: false, swipeOffset: 0.0, swipeVelocity: 0.0);
        return true;
    }

    protected override Node Build()
    {
        _ = _layoutRevision.Value;
        _ = _portalRevision.Value;
        _ = _chromeRevision.Value;

        var images = ResolveImages();
        _renderedImages = images;
        int count = images.Count;
        var tokens = ArcThemeManager.Tokens;

        EnsureTileArrays(count);

        // Initialize or synchronize controlled OpenIndex.
        if (!_initialized)
        {
            _initialized = true;
            _lastControlledOpenIndex = OpenIndex;
            int initialOpen = OpenIndex ?? DefaultOpenIndex;
            if (initialOpen >= 0 && initialOpen < count)
            {
                SnapOpenAtRest(initialOpen, count);
            }
        }
        else if (OpenIndex != _lastControlledOpenIndex)
        {
            _lastControlledOpenIndex = OpenIndex;
            if (OpenIndex is { } controlled)
            {
                if (controlled < 0)
                {
                    if (IsOpen)
                    {
                        CloseCore(restoreFocus: false);
                    }
                }
                else
                {
                    int clamped = Math.Clamp(controlled, 0, count - 1);
                    if (!IsOpen || _shownIndex != clamped)
                    {
                        OpenOrMoveCore(clamped, images, fromSwipe: false, swipeOffset: 0.0, swipeVelocity: 0.0);
                    }
                }
            }
        }

        // Clamp shown index if items shrunk.
        if (_shownIndex >= count)
        {
            if (count == 0)
            {
                _phase = LightboxPhase.Closed;
                _shownIndex = -1;
            }
            else
            {
                _shownIndex = count - 1;
                _prevSlotIndex = _shownIndex - 1;
                _nextSlotIndex = _shownIndex + 1;
            }
        }

        _focusIndex = Math.Clamp(_focusIndex, 0, Math.Max(0, count - 1));

        double effectiveWidth = _gridWidth > 1.0
            ? _gridWidth
            : (MaxWidth is { } mw && double.IsFinite(mw) && mw > 0.0 ? mw : 640.0);
        double spacing = EffectiveSpacing;
        var (_, tileHeight, cols) = LightboxGalleryGridMath.ComputeTile(
            effectiveWidth,
            Columns,
            EffectiveMinTileWidth,
            EffectiveTileAspectRatio,
            spacing);
        _renderedColumns = cols;

        // Zero-height width observer for responsive column count without layout thrash.
        var widthObserver = new DrawingSurface(static _ => { })
        {
            Key = "lb-width-observer",
            AlwaysRepaint = false,
            Style = "display: block; width: 100%; height: 0px; pointer-events: none;",
            OnContentBoxChanged = (box, _) => HandleGridWidthChanged(box.Width),
        };
        widthObserver.Attributes["aria-hidden"] = "true";

        // Build tile grid.
        var tileNodes = new NodeList(count);
        for (int i = 0; i < count; i++)
        {
            tileNodes.Add(BuildTile(i, images[i], count, tileHeight, tokens));
        }

        // Visual overrides survive rebuilds and stay on reused elements, so re-apply tile hover poses after every build.
        _buildVersion++;
        UseEffect(() =>
        {
            for (int i = 0; i < _tileMediaRefs.Count && i < _tileHoverScale.Length; i++)
            {
                ApplyTileHoverTransformImperative(i);
            }
            return null;
        }, _buildVersion);

        var grid = new Div
        {
            Key = "lb-grid",
            Style = FormattableString.Invariant(
                $"display: grid; grid-template-columns: repeat({cols}, minmax(0, 1fr)); gap: {spacing:0.##}px; width: 100%;"),
            Children = tileNodes,
        };
        grid.Attributes["data-slot"] = "arc-lightbox-gallery-grid";
        grid.Attributes["data-columns"] = cols.ToString(CultureInfo.InvariantCulture);

        var rootChildren = new NodeList(3) { widthObserver, grid };
        if (_phase != LightboxPhase.Closed && _shownIndex >= 0 && _shownIndex < count)
        {
            rootChildren.Add(BuildLightboxPortal(images, _shownIndex, tokens));
        }

        string rootWidthStyle = MaxWidth is { } maxW && double.IsFinite(maxW) && maxW > 0.0
            ? FormattableString.Invariant($"width: 100%; max-width: {maxW:0.##}px;")
            : "width: 100%;";

        var root = new Div
        {
            Ref = _rootRef,
            Style = rootWidthStyle,
            OnKeyDown = e => HandleRootKeyDown(e, images),
            Children = rootChildren,
        };
        root.Attributes["role"] = "list";
        root.Attributes["aria-label"] = Label;
        root.Attributes["data-open"] = IsOpen ? "true" : "false";
        root.Attributes["data-zoomed"] = _isZoomedFlag ? "true" : "false";
        root.Attributes["data-open-index"] = CurrentOpenIndex.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-rotation"] = _rotationDegrees.ToString(CultureInfo.InvariantCulture);

        return ArcSpecialParts.Style(
            root,
            "arc-lightbox-gallery",
            "relative flex flex-col",
            Class,
            Rest);
    }

    private Node BuildTile(int index, LightboxGalleryImage img, int totalCount, double tileHeight, ArcDesignTokens tokens)
    {
        bool isHiddenByFlight = _hiddenTileIndex == index;
        double faceOpacity = isHiddenByFlight
            ? 0.0
            : (_pressedTileIndex == index ? LightboxTokens.TilePressedOpacity : 1.0);

        var artSurface = new DrawingSurface(ctx =>
        {
            LightboxGalleryArt.PaintCropped(ctx.DrawingContext, ctx.ContentBox, img, index, preferThumbnail: true);
            Rect inset = new(ctx.ContentBox.X + 0.5f, ctx.ContentBox.Y + 0.5f, MathF.Max(0f, ctx.ContentBox.Width - 1f), MathF.Max(0f, ctx.ContentBox.Height - 1f));
            if (inset.Width > 2f && inset.Height > 2f)
            {
                float r = (float)LightboxTokens.TileCornerRadius - 0.5f;
                ctx.DrawingContext.StrokeRoundRect(new RoundRect(inset, r), ArcSpecialParts.WithAlpha(ArcThemeManager.PeekTokens().Foreground, 0.08f), new Stroke(1f));
            }
        })
        {
            Key = FormattableString.Invariant($"lb-tile-art-{index}"),
            AlwaysRepaint = false,
            Class = "block h-full w-full pointer-events-none select-none",
            Style = "width: 100%; height: 100%;",
        };
        artSurface.Attributes["aria-hidden"] = "true";

        var mediaWrap = new Div
        {
            Ref = _tileMediaRefs[index],
            Class = "h-full w-full pointer-events-none",
            Style = "width: 100%; height: 100%; transform-origin: 50% 50%;",
            Children = [artSurface],
        };

        var face = new Div
        {
            Ref = _tileFaceRefs[index],
            Class = "h-full w-full overflow-hidden",
            Style = FormattableString.Invariant(
                $"width: 100%; height: 100%; border-radius: {LightboxTokens.TileCornerRadius:0.##}px; background: {ArcSpecialParts.CssColor(tokens.SurfaceMuted)}; opacity: {faceOpacity:0.###};"),
            Children = [mediaWrap],
        };
        face.Attributes["data-slot"] = "arc-lightbox-gallery-tile-face";

        var tile = new UIButton
        {
            Key = FormattableString.Invariant($"lb-tile-{index}"),
            Ref = _tileButtonRefs[index],
            TabIndex = index == _focusIndex ? 0 : -1,
            Class = "group relative block w-full cursor-pointer border-0 bg-transparent p-0 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = FormattableString.Invariant(
                $"height: {Math.Max(32.0, tileHeight):0.##}px; border-radius: {LightboxTokens.TileCornerRadius:0.##}px;"),
            OnPointerEnter = _ => HandleTileHover(index, true),
            OnPointerLeave = _ => HandleTileHover(index, false),
            OnPointerDown = _ => HandleTilePressed(index, true),
            OnPointerUp = _ => HandleTilePressed(index, false),
            OnPointerCancel = _ => HandleTilePressed(index, false),
            OnFocus = _ => HandleTileFocused(index),
            OnKeyDown = e => HandleTileKeyDown(e, index, totalCount),
            OnClick = _ => Open(index),
            Children = [face],
        };
        tile.Attributes["type"] = "button";
        tile.Attributes["role"] = "listitem";
        tile.Attributes["aria-label"] = NameOf(index, img, totalCount);
        tile.Attributes["data-slot"] = "arc-lightbox-gallery-tile";
        tile.Attributes["data-index"] = index.ToString(CultureInfo.InvariantCulture);
        return tile;
    }

    private Node BuildLightboxPortal(IReadOnlyList<LightboxGalleryImage> images, int index, ArcDesignTokens tokens)
    {
        int count = images.Count;
        var current = images[index];
        bool isSingle = count <= 1;
        bool isCompact = _viewportSize.Width < LightboxTokens.CompactBreakpoint;
        double dismissP = LightboxFlightMath.DismissProgress(_dismissOffset, _viewportSize.Height);
        double effectiveChromeOp = LightboxFlightMath.ChromeAlpha(_chromeProgress, dismissP) * Math.Clamp(_viewFade, 0.0, 1.0);

        // 1. Full-viewport DrawingSurface: blurred dark scrim + 3-slot pooled carousel + shared-element flight morph.
        var viewportSurface = new DrawingSurface(PaintLightboxViewport)
        {
            Key = "lb-viewport-surface",
            Ref = _lightboxSurfaceRef,
            AlwaysRepaint = false,
            Class = "block h-full w-full select-none",
            Style = FormattableString.Invariant(
                $"position: fixed; inset: 0; width: 100%; height: 100%; cursor: {(_isZoomedFlag ? "grab" : "default")};"),
            OnContentBoxChanged = (box, _) => HandleViewportResized(box.Size),
            OnPointerDown = OnViewportPointerDown,
            OnPointerMove = OnViewportPointerMove,
            OnPointerUp = OnViewportPointerUp,
            OnPointerCancel = OnViewportPointerCancel,
            OnWheel = OnViewportWheel,
        };
        viewportSurface.Attributes["data-slot"] = "arc-lightbox-gallery-viewport";
        viewportSurface.Attributes["aria-label"] = NameOf(index, current, count);

        // 2. Top bar: Counter (left) + ZoomOut / ZoomIn / Close disc buttons (right).
        bool canZoomOut = _isZoomedFlag;
        bool canZoomIn = (_zoomAnimating ? _zoomTo.Zoom : _panZoom.Zoom) < EffectiveMaxZoom - 1e-3;
        bool canPrev = index > 0;
        bool canNext = index < count - 1;

        var counterNode = new UIText(isSingle ? "" : FormattableString.Invariant($"{index + 1} / {count}"))
        {
            Class = "select-none pointer-events-none",
            Style = FormattableString.Invariant(
                $"font-size: {tokens.TypeSM:0.##}px; font-variant-numeric: tabular-nums; color: {ArcSpecialParts.CssColor(LightboxTokens.ChromeMutedColor)}; display: {(isSingle ? "none" : "block")};"),
        };
        counterNode.Attributes["data-slot"] = "arc-lightbox-gallery-counter";

        var topRightButtons = new Div
        {
            Class = "flex items-center pointer-events-auto",
            Style = FormattableString.Invariant($"gap: {LightboxTokens.BarSpacing:0.##}px;"),
            Children =
            [
                BuildPhotosIconButton(
                    ArcIcons.RotateCcw,
                    RotateLeftLabel,
                    "arc-lightbox-gallery-rotate-ccw",
                    enabled: true,
                    RotateCounterClockwise),
                BuildPhotosIconButton(
                    ArcIcons.RotateCw,
                    RotateRightLabel,
                    "arc-lightbox-gallery-rotate-cw",
                    enabled: true,
                    RotateClockwise),
                BuildPhotosIconButton(
                    ArcIcons.ZoomOut,
                    ZoomOutLabel,
                    "arc-lightbox-gallery-zoom-out",
                    canZoomOut,
                    () => ZoomBy(1.0 / LightboxTokens.ZoomButtonFactor)),
                BuildPhotosIconButton(
                    ArcIcons.ZoomIn,
                    ZoomInLabel,
                    "arc-lightbox-gallery-zoom-in",
                    canZoomIn,
                    () => ZoomBy(LightboxTokens.ZoomButtonFactor)),
                BuildPhotosIconButton(
                    ArcIcons.X,
                    CloseLabel,
                    "arc-lightbox-gallery-close",
                    enabled: true,
                    () => Close()),
            ],
        };

        var topBar = new Div
        {
            Class = "pointer-events-none absolute left-0 right-0 top-0 flex items-center justify-between",
            Style = FormattableString.Invariant(
                $"padding: {LightboxTokens.BarPaddingY:0.##}px {LightboxTokens.BarPaddingX:0.##}px;"),
            Children = [counterNode, topRightButtons],
        };

        var chromeChildren = new NodeList(5) { topBar };

        // 3. Side Previous / Next disc arrows (hidden when single or compact < 640px).
        if (!isSingle && !isCompact)
        {
            var prevWrap = new Div
            {
                Class = "pointer-events-auto absolute flex items-center",
                Style = FormattableString.Invariant(
                    $"left: {LightboxTokens.ArrowMargin:0.##}px; top: 50%; transform: translateY(-50%);"),
                Children =
                [
                    BuildPhotosIconButton(
                        ArcIcons.ChevronLeft,
                        PreviousLabel,
                        "arc-lightbox-gallery-prev",
                        canPrev,
                        () => ShowPrevious()),
                ],
            };
            var nextWrap = new Div
            {
                Class = "pointer-events-auto absolute flex items-center",
                Style = FormattableString.Invariant(
                    $"right: {LightboxTokens.ArrowMargin:0.##}px; top: 50%; transform: translateY(-50%);"),
                Children =
                [
                    BuildPhotosIconButton(
                        ArcIcons.ChevronRight,
                        NextLabel,
                        "arc-lightbox-gallery-next",
                        canNext,
                        () => ShowNext()),
                ],
            };
            chromeChildren.Add(prevWrap);
            chromeChildren.Add(nextWrap);
        }

        // 4. Optional thumbnail filmstrip pill row + Bottom caption.
        var bottomStackChildren = new NodeList(2);
        if (ShowFilmstrip && !isSingle)
        {
            bottomStackChildren.Add(BuildFilmstrip(images, index));
        }

        string? captionId = null;
        if (!string.IsNullOrEmpty(current.Caption))
        {
            captionId = _idBase + "-caption";
            var captionNode = new UIText(current.Caption)
            {
                Class = "pointer-events-none text-center select-none",
                Style = FormattableString.Invariant(
                    $"font-size: {tokens.TypeSM:0.##}px; line-height: 20px; max-width: 600px; color: {ArcSpecialParts.CssColor(LightboxTokens.ChromeTextColor)};"),
            };
            captionNode.Attributes["id"] = captionId;
            captionNode.Attributes["data-slot"] = "arc-lightbox-gallery-caption";
            bottomStackChildren.Add(captionNode);
        }

        if (bottomStackChildren.Count > 0)
        {
            var bottomWrap = new Div
            {
                Class = "pointer-events-none absolute left-0 right-0 bottom-0 flex flex-col items-center gap-2.5",
                Style = FormattableString.Invariant(
                    $"padding: 0 {LightboxTokens.CaptionMarginX:0.##}px {LightboxTokens.CaptionMarginBottom:0.##}px {LightboxTokens.CaptionMarginX:0.##}px;"),
                Children = bottomStackChildren,
            };
            chromeChildren.Add(bottomWrap);
        }

        var chrome = new Div
        {
            Key = "lb-chrome",
            Ref = _chromeRef,
            Class = "pointer-events-none fixed inset-0",
            Style = FormattableString.Invariant($"opacity: {effectiveChromeOp:0.####};"),
            Children = chromeChildren,
        };
        chrome.Attributes["data-slot"] = "arc-lightbox-gallery-chrome";

        string titleId = _idBase + "-title";
        var srTitle = new Span
        {
            Class = "sr-only",
            Children = [new UIText(Label)],
        };
        srTitle.Attributes["id"] = titleId;

        var viewer = new Div
        {
            Key = "lb-viewer",
            Ref = _viewerRef,
            TabIndex = -1,
            Class = "fixed inset-0 z-50 outline-none",
            OnKeyDown = e => HandleLightboxKeyDown(e, images),
            Children = [srTitle, viewportSurface, chrome],
        };
        viewer.Attributes["role"] = "dialog";
        viewer.Attributes["aria-modal"] = "true";
        viewer.Attributes["aria-labelledby"] = titleId;
        if (captionId is not null)
        {
            viewer.Attributes["aria-describedby"] = captionId;
        }
        viewer.Attributes["data-slot"] = "arc-lightbox-gallery-viewer";
        viewer.Attributes["data-open-index"] = index.ToString(CultureInfo.InvariantCulture);
        viewer.Attributes["data-zoomed"] = _isZoomedFlag ? "true" : "false";
        viewer.Attributes["data-rotation"] = _rotationDegrees.ToString(CultureInfo.InvariantCulture);

        bool trapActive = IsOpen;
        var focusScope = new FocusScope
        {
            Active = trapActive,
            Loop = trapActive,
            Trapped = trapActive,
            OnMountAutoFocus = e =>
            {
                e.PreventDefault();
                _viewerRef.Current?.Focus();
            },
            OnUnmountAutoFocus = e =>
            {
                // CloseCore restores focus directly to the originating grid tile.
                e.PreventDefault();
            },
            Children = [viewer],
        };

        return new UIPortal
        {
            ZOrder = OverlayZOrder.Default,
            Children = [focusScope],
        };
    }

    private Node BuildFilmstrip(IReadOnlyList<LightboxGalleryImage> images, int activeIndex)
    {
        var stripChildren = new NodeList(images.Count);
        for (int i = 0; i < images.Count; i++)
        {
            int idx = i;
            var img = images[i];
            bool selected = i == activeIndex;
            var thumbSurface = new DrawingSurface(ctx =>
                LightboxGalleryArt.PaintCropped(ctx.DrawingContext, ctx.ContentBox, img, idx, preferThumbnail: true, cornerRadius: 4f))
            {
                Key = FormattableString.Invariant($"lb-strip-{idx}"),
                AlwaysRepaint = false,
                Width = 36f,
                Height = 26f,
                Class = "block pointer-events-none",
            };

            var btn = new UIButton
            {
                Class = "relative block cursor-pointer overflow-hidden border-0 bg-transparent p-0 outline-none transition-transform active:scale-95",
                Style = selected
                    ? "width: 36px; height: 26px; border-radius: 5px; box-shadow: 0 0 0 2px rgba(255,255,255,0.92); opacity: 1;"
                    : "width: 36px; height: 26px; border-radius: 5px; opacity: 0.56;",
                OnPointerDown = e => e.StopPropagation(),
                OnClick = e =>
                {
                    e.StopPropagation();
                    Open(idx);
                },
                Children = [thumbSurface],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = NameOf(idx, img, images.Count);
            btn.Attributes["data-slot"] = "arc-lightbox-gallery-filmstrip-item";
            stripChildren.Add(btn);
        }

        var strip = new Div
        {
            Class = "pointer-events-auto flex items-center gap-1.5 rounded-full px-2.5 py-1.5",
            Style = "background: rgba(18, 18, 22, 0.72); border: 1px solid rgba(255, 255, 255, 0.12);",
            Children = stripChildren,
        };
        strip.Attributes["data-slot"] = "arc-lightbox-gallery-filmstrip";
        return strip;
    }

    private static UIButton BuildPhotosIconButton(
        SvgDocument glyph,
        string ariaLabel,
        string slot,
        bool enabled,
        Action onClick)
    {
        // 1:1 visual match of TKCode.Arc PhotosIconButtonTheme:
        // 32x32 (ControlSizeSM) raised circular disc with SurfaceRaised, ShadowResting, TextSecondary -> Foreground.
        var btn = new UIButton
        {
            Disabled = !enabled,
            Class = enabled
                ? "flex size-8 items-center justify-center rounded-full border-0 bg-surface-raised text-secondary hover:text-foreground shadow-resting transition-transform active:scale-95 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "flex size-8 items-center justify-center rounded-full border-0 bg-surface-raised text-secondary opacity-40 shadow-resting cursor-default outline-none",
            OnPointerDown = e => e.StopPropagation(),
            OnClick = e =>
            {
                e.StopPropagation();
                if (enabled)
                {
                    onClick();
                }
            },
            Children = [ArcSpecialParts.Glyph(glyph, "size-4 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    // Open / Move / Close State Machine ---------------------------------------------------------------------------

    private void SnapOpenAtRest(int index, int count)
    {
        _phase = LightboxPhase.Open;
        _shownIndex = index;
        _prevSlotIndex = index - 1;
        _nextSlotIndex = index + 1;
        _flies = EffectiveMotionLevel == ArcMotionLevel.Full;
        _hiddenTileIndex = _flies ? index : -1;
        _flightProgress = 1.0;
        _flightVel = 0.0;
        _flightTarget = 1.0;
        _flightAnimating = false;
        _scrimProgress = 1.0;
        _scrimTarget = 1.0;
        _scrimAnimating = false;
        _chromeProgress = 1.0;
        _chromeTarget = 1.0;
        _chromeAnimating = false;
        _viewFade = 1.0;
        _viewFadeTarget = 1.0;
        _viewFadeAnimating = false;
        _photoFade = 1.0;
        _photoFadeAnimating = false;
        _slideOffset = 0.0;
        _slideVel = 0.0;
        _slideAnimating = false;
        _dismissOffset = 0.0;
        _dismissVel = 0.0;
        _dismissAnimating = false;
        _panZoom = LightboxPanZoom.Identity;
        _zoomFrom = LightboxPanZoom.Identity;
        _zoomTo = LightboxPanZoom.Identity;
        _zoomProgress = 1.0;
        _zoomAnimating = false;
        _isZoomedFlag = false;
        _rotationDegrees = 0;
        _focusIndex = Math.Clamp(index, 0, Math.Max(0, count - 1));
    }

    private void OpenOrMoveCore(int index, IReadOnlyList<LightboxGalleryImage> images, bool fromSwipe, double swipeOffset, double swipeVelocity)
    {
        if (index < 0 || index >= images.Count)
        {
            return;
        }

        if (_phase == LightboxPhase.Closed)
        {
            OpenFromClosed(index, images);
            return;
        }

        if (_phase == LightboxPhase.Closing)
        {
            // Reverse mid-flight back to Open!
            _phase = LightboxPhase.Opening;
            _hasCloseStartRect = false;
            if (_shownIndex != index)
            {
                SetHiddenTile(index);
                _shownIndex = index;
                _prevSlotIndex = index - 1;
                _nextSlotIndex = index + 1;
                _flightSourceRect = CaptureTileRect(index);
            }
            if (_flies)
            {
                _flightTarget = 1.0;
                _flightSpring = LightboxFlightMath.OpenSpring;
                _flightAnimating = true;
                StartScrimTween(1.0, LightboxTokens.ScrimInMs);
                StartChromeTween(1.0, LightboxTokens.ChromeInMs, delayMs: 0.0);
                EnsureAnimClock();
            }
            else if (EffectiveMotionLevel == ArcMotionLevel.Reduced)
            {
                StartScrimTween(1.0, LightboxTokens.FadeMs);
                StartViewFadeTween(1.0, LightboxTokens.FadeMs);
                _chromeProgress = 1.0;
                EnsureAnimClock();
            }
            else
            {
                SnapOpenAtRest(index, images.Count);
            }

            _chromeRevision.Update(v => v + 1);
            OnOpenIndexChanged?.Invoke(index, images[index]);
            InvalidateViewport();
            return;
        }

        // Already Open or Opening -> move to another picture.
        if (index == _shownIndex)
        {
            return;
        }

        int previous = _shownIndex;
        int direction = Math.Sign(index - previous);
        _shownIndex = index;
        _focusIndex = index;

        // Reset zoom, rotation & pull for the new photo.
        ResetZoomStateImmediate(notifyChrome: false);
        _rotationDegrees = 0;
        _dismissOffset = 0.0;
        _dismissVel = 0.0;
        _dismissAnimating = false;

        // Keep the outgoing photo in the slot it exits through so non-adjacent jumps slide smoothly.
        _prevSlotIndex = direction > 0 ? previous : index - 1;
        _nextSlotIndex = direction < 0 ? previous : index + 1;

        if (_flies)
        {
            SetHiddenTile(index);
            _flightSourceRect = CaptureTileRect(index);
        }

        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Full && _viewportSize.Width > 0f)
        {
            _slideOffset = (fromSwipe ? swipeOffset : 0.0) + direction * Pitch;
            _slideVel = fromSwipe ? swipeVelocity : 0.0;
            _slideAnimating = true;
            _photoFade = 1.0;
            _photoFadeAnimating = false;
            EnsureAnimClock();
        }
        else if (motion == ArcMotionLevel.Reduced)
        {
            _slideOffset = 0.0;
            _slideVel = 0.0;
            _slideAnimating = false;
            _photoFade = 0.0;
            _photoFadeElapsedMs = 0.0;
            _photoFadeAnimating = true;
            EnsureAnimClock();
        }
        else
        {
            _slideOffset = 0.0;
            _slideVel = 0.0;
            _slideAnimating = false;
            _photoFade = 1.0;
            _photoFadeAnimating = false;
            RestoreTrueNeighbors();
        }

        _chromeRevision.Update(v => v + 1);
        OnOpenIndexChanged?.Invoke(index, images[index]);
        InvalidateViewport();
        UpdateRootAttributes();
    }

    private void OpenFromClosed(int index, IReadOnlyList<LightboxGalleryImage> images)
    {
        var motion = EffectiveMotionLevel;
        _shownIndex = index;
        _prevSlotIndex = index - 1;
        _nextSlotIndex = index + 1;
        _focusIndex = index;
        _hasCloseStartRect = false;

        _slideOffset = 0.0;
        _slideVel = 0.0;
        _slideAnimating = false;
        _dismissOffset = 0.0;
        _dismissVel = 0.0;
        _dismissAnimating = false;
        _photoFade = 1.0;
        _photoFadeAnimating = false;
        ResetZoomStateImmediate(notifyChrome: false);

        _flightSourceRect = CaptureTileRect(index);
        _flies = motion == ArcMotionLevel.Full && _flightSourceRect.Width > 0.5f && _flightSourceRect.Height > 0.5f;

        if (_flies)
        {
            _phase = LightboxPhase.Opening;
            _flightProgress = 0.0;
            _flightVel = 0.0;
            _flightTarget = 1.0;
            _flightSpring = LightboxFlightMath.OpenSpring;
            _flightAnimating = true;

            _scrimProgress = 0.0;
            StartScrimTween(1.0, LightboxTokens.ScrimInMs);

            _chromeProgress = 0.0;
            StartChromeTween(1.0, LightboxTokens.ChromeInMs, LightboxTokens.ChromeInDelayMs);

            _viewFade = 1.0;
            _viewFadeAnimating = false;

            SetHiddenTile(index);
            EnsureAnimClock();
        }
        else if (motion == ArcMotionLevel.Reduced)
        {
            _phase = LightboxPhase.Opening;
            _flightProgress = 1.0;
            _flightAnimating = false;

            _scrimProgress = 0.0;
            StartScrimTween(1.0, LightboxTokens.FadeMs);

            _chromeProgress = 1.0;
            _chromeAnimating = false;

            _viewFade = 0.0;
            StartViewFadeTween(1.0, LightboxTokens.FadeMs);
            EnsureAnimClock();
        }
        else
        {
            SnapOpenAtRest(index, images.Count);
        }

        _portalRevision.Update(v => v + 1);
        OnOpenIndexChanged?.Invoke(index, images[index]);
        UpdateRootAttributes();

        // Schedule focus onto the viewer once mounted.
        if (Root?.Clock is { } clock)
        {
            clock.Schedule(TimeSpan.Zero, () =>
            {
                if (IsMounted && IsOpen)
                {
                    _viewerRef.Current?.Focus();
                }
            });
        }
    }

    private void CloseCore(bool restoreFocus)
    {
        if (_phase == LightboxPhase.Closed || _phase == LightboxPhase.Closing)
        {
            return;
        }

        int closingIndex = _shownIndex;
        CancelActiveDrag();
        _slideAnimating = false;
        _dismissAnimating = false;
        _zoomAnimating = false;

        // Capture current on-screen rect of the photo (including any vertical dismiss pull or pan/zoom)
        // so the closing flight starts seamlessly from where the photo actually sits right now.
        if (closingIndex >= 0 && closingIndex < _renderedImages.Count)
        {
            _closeStartRect = ComputeCurrentPhotoVisualRect(_renderedImages[closingIndex]);
            _hasCloseStartRect = _closeStartRect.Width > 1f && _closeStartRect.Height > 1f;
            _flightSourceRect = CaptureTileRect(closingIndex);
        }
        else
        {
            _hasCloseStartRect = false;
        }

        bool canFlyBack = _flies && _flightSourceRect.Width > 0.5f && _flightSourceRect.Height > 0.5f;
        var motion = EffectiveMotionLevel;

        if (canFlyBack)
        {
            _phase = LightboxPhase.Closing;
            _flightProgress = Math.Clamp(_flightProgress, 0.0, 1.0);
            _flightTarget = 0.0;
            _flightSpring = LightboxFlightMath.CloseSpring;
            _flightAnimating = true;

            // Absorb current pull fade into scrim/chrome start so close doesn't pop brighter.
            double pullP = LightboxFlightMath.DismissProgress(_dismissOffset, _viewportSize.Height);
            _scrimProgress = LightboxFlightMath.ScrimAlpha(_scrimProgress, pullP);
            _chromeProgress = LightboxFlightMath.ChromeAlpha(_chromeProgress, pullP);
            _dismissOffset = 0.0;
            _dismissVel = 0.0;

            StartScrimTween(0.0, LightboxTokens.ScrimOutMs);
            StartChromeTween(0.0, LightboxTokens.ChromeOutMs, delayMs: 0.0);
            EnsureAnimClock();
            InvalidateViewport();
            ApplyChromeOpacityImperative();
        }
        else if (motion == ArcMotionLevel.Reduced)
        {
            _phase = LightboxPhase.Closing;
            double pullP = LightboxFlightMath.DismissProgress(_dismissOffset, _viewportSize.Height);
            _scrimProgress = LightboxFlightMath.ScrimAlpha(_scrimProgress, pullP);
            _chromeProgress = LightboxFlightMath.ChromeAlpha(_chromeProgress, pullP);
            _dismissOffset = 0.0;
            StartScrimTween(0.0, LightboxTokens.FadeMs);
            StartChromeTween(0.0, LightboxTokens.FadeMs, delayMs: 0.0);
            StartViewFadeTween(0.0, LightboxTokens.FadeMs);
            EnsureAnimClock();
            InvalidateViewport();
            ApplyChromeOpacityImperative();
        }
        else
        {
            CompleteCloseImmediate();
        }

        OnOpenIndexChanged?.Invoke(-1, null);
        UpdateRootAttributes();

        if (restoreFocus && closingIndex >= 0 && closingIndex < _tileButtonRefs.Count)
        {
            _focusIndex = closingIndex;
            _tileButtonRefs[closingIndex].Current?.Focus();
        }
    }

    private void CompleteCloseImmediate()
    {
        SetHiddenTile(-1);
        _phase = LightboxPhase.Closed;
        _shownIndex = -1;
        _prevSlotIndex = -1;
        _nextSlotIndex = -1;
        _hasCloseStartRect = false;
        _flightProgress = 0.0;
        _flightVel = 0.0;
        _flightAnimating = false;
        _scrimProgress = 0.0;
        _scrimAnimating = false;
        _chromeProgress = 0.0;
        _chromeAnimating = false;
        _viewFade = 1.0;
        _viewFadeAnimating = false;
        _photoFade = 1.0;
        _photoFadeAnimating = false;
        _slideOffset = 0.0;
        _slideVel = 0.0;
        _slideAnimating = false;
        _dismissOffset = 0.0;
        _dismissVel = 0.0;
        _dismissAnimating = false;
        _rotationDegrees = 0;
        ResetZoomStateImmediate(notifyChrome: false);
        _portalRevision.Update(v => v + 1);
        UpdateRootAttributes();
    }

    private void RestoreTrueNeighbors()
    {
        if (_shownIndex >= 0)
        {
            _prevSlotIndex = _shownIndex - 1;
            _nextSlotIndex = _shownIndex + 1;
        }
    }

    // Pan & Zoom Operations ---------------------------------------------------------------------------------------

    private void ResetZoomStateImmediate(bool notifyChrome)
    {
        _zoomAnimating = false;
        _zoomProgress = 1.0;
        _zoomVel = 0.0;
        _panZoom = LightboxPanZoom.Identity;
        _zoomFrom = LightboxPanZoom.Identity;
        _zoomTo = LightboxPanZoom.Identity;
        SetZoomedFlag(false, notifyChrome);
    }

    private void SetZoomedFlag(bool zoomed, bool notifyChrome)
    {
        if (_isZoomedFlag == zoomed)
        {
            return;
        }
        _isZoomedFlag = zoomed;
        ApplyViewportCursorImperative();
        UpdateRootAttributes();
        OnZoomChanged?.Invoke(zoomed);
        if (notifyChrome)
        {
            _chromeRevision.Update(v => v + 1);
        }
    }

    private void ZoomByCore(double factor, double anchorX, double anchorY, bool animate)
    {
        if (!IsOpen || _shownIndex < 0 || _shownIndex >= _renderedImages.Count)
        {
            return;
        }
        LightboxPanZoom baseView = _zoomAnimating ? _zoomTo : _panZoom;
        LightboxPanZoom raw = baseView.ZoomBy(factor, anchorX, anchorY, 1.0, EffectiveMaxZoom);
        LightboxPanZoom clamped = ClampPanZoom(raw);
        GoToZoom(clamped, animate);
    }

    private void PanByKeyboard(double dx, double dy)
    {
        if (!_isZoomedFlag || !IsOpen)
        {
            return;
        }
        LightboxPanZoom baseView = _zoomAnimating ? _zoomTo : _panZoom;
        GoToZoom(ClampPanZoom(baseView.PanBy(dx, dy)), animate: true);
    }

    private void GoToZoom(LightboxPanZoom target, bool animate)
    {
        bool prevCanZoomIn = (_zoomAnimating ? _zoomTo.Zoom : _panZoom.Zoom) < EffectiveMaxZoom - 1e-3;
        bool nextCanZoomIn = target.Zoom < EffectiveMaxZoom - 1e-3;
        bool nextZoomed = target.IsZoomed;

        if (animate && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _zoomFrom = _panZoom;
            _zoomTo = target;
            _zoomProgress = 0.0;
            _zoomVel = 0.0;
            _zoomAnimating = true;
            EnsureAnimClock();
        }
        else
        {
            _zoomAnimating = false;
            _zoomFrom = target;
            _zoomTo = target;
            _zoomProgress = 1.0;
            _zoomVel = 0.0;
            _panZoom = target;
            InvalidateViewport();
        }

        bool flagChanged = _isZoomedFlag != nextZoomed;
        SetZoomedFlag(nextZoomed, notifyChrome: true);
        if (!flagChanged && prevCanZoomIn != nextCanZoomIn)
        {
            _chromeRevision.Update(v => v + 1);
        }
    }

    private LightboxPanZoom ClampPanZoom(LightboxPanZoom view)
    {
        if (_shownIndex < 0 || _shownIndex >= _renderedImages.Count)
        {
            return view;
        }
        Rect fitted = ComputeFittedRectFor(_renderedImages[_shownIndex]);
        return LightboxPanZoom.Clamp(view, fitted, _viewportSize);
    }

    // Viewport Pointer & Wheel Gestures ---------------------------------------------------------------------------

    private void OnViewportPointerDown(PointerEvent e)
    {
        if (!IsOpen)
        {
            return;
        }
        if (e.Button != PointerButtons.Left)
        {
            return;
        }

        Point localPos = ToViewportLocal(e.Position);
        _pointerDown = true;
        _pointerId = e.PointerId;
        _pointerDownPos = localPos;
        _pointerLastPos = localPos;
        _dragActive = false;
        _dragMode = DragMode.None;
        _velSampleCount = 0;
        _velSampleHead = 0;
        RecordVelocitySample(localPos);
        _lightboxSurfaceRef.Current?.SetPointerCapture(e.PointerId);
        e.PreventDefault();
    }

    private void OnViewportPointerMove(PointerEvent e)
    {
        if (!_pointerDown || e.PointerId != _pointerId)
        {
            return;
        }

        Point pos = ToViewportLocal(e.Position);
        float totalDx = pos.X - _pointerDownPos.X;
        float totalDy = pos.Y - _pointerDownPos.Y;
        _pointerLastPos = pos;
        RecordVelocitySample(pos);

        if (!_dragActive)
        {
            if (MathF.Sqrt(totalDx * totalDx + totalDy * totalDy) < DragSlopPx)
            {
                return;
            }

            // Commit drag mode once slop is crossed (exact LightboxGalleryViewport.OnDragStarted).
            _dragActive = true;
            _slideAnimating = false;
            _dismissAnimating = false;
            if (_zoomAnimating && !_isZoomedFlag)
            {
                _panZoom = _zoomTo;
            }
            _zoomAnimating = false;
            _zoomFrom = _zoomTo = _panZoom;

            if (_isZoomedFlag && _panZoom.IsZoomed)
            {
                _dragMode = DragMode.Pan;
                _panStart = _panZoom;
                ApplyViewportCursorImperative();
            }
            else if (MathF.Abs(totalDx) >= MathF.Abs(totalDy) && _renderedImages.Count > 1)
            {
                _dragMode = DragMode.Swipe;
                _dragStartScalar = _slideOffset;
                _photoFade = 1.0;
                _photoFadeAnimating = false;
            }
            else
            {
                _dragMode = DragMode.Dismiss;
                _dragStartScalar = _dismissOffset;
            }
        }

        switch (_dragMode)
        {
            case DragMode.Pan:
            {
                LightboxPanZoom raw = _panStart.PanBy(totalDx, totalDy);
                LightboxPanZoom clamped = ClampPanZoom(raw);
                var (rx, ry) = raw.WorldToScreen(0.0, 0.0);
                var (cx, cy) = clamped.WorldToScreen(0.0, 0.0);
                double softX = RubberBand.Apply(rx - cx, Math.Max(1.0, _viewportSize.Width));
                double softY = RubberBand.Apply(ry - cy, Math.Max(1.0, _viewportSize.Height));
                _panZoom = clamped.PanBy(softX, softY);
                InvalidateViewport();
                break;
            }
            case DragMode.Swipe:
            {
                int count = _renderedImages.Count;
                double min = _shownIndex >= count - 1 ? 0.0 : -Pitch;
                double max = _shownIndex <= 0 ? 0.0 : Pitch;
                _slideOffset = RubberBand.Clamp(_dragStartScalar + totalDx, min, max, Math.Max(1.0, _viewportSize.Width));
                InvalidateViewport();
                break;
            }
            case DragMode.Dismiss:
            {
                _dismissOffset = _dragStartScalar + totalDy;
                ApplyChromeOpacityImperative();
                InvalidateViewport();
                break;
            }
        }
    }

    private void OnViewportPointerUp(PointerEvent e)
    {
        if (!_pointerDown || e.PointerId != _pointerId)
        {
            return;
        }

        Point pos = ToViewportLocal(e.Position);
        _lightboxSurfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        _pointerDown = false;
        _pointerId = -1;

        if (!_dragActive)
        {
            HandleViewportTap(pos);
            return;
        }

        var (vx, vy) = ComputeReleaseVelocity();
        DragMode finishedMode = _dragMode;
        _dragActive = false;
        _dragMode = DragMode.None;
        ApplyViewportCursorImperative();

        switch (finishedMode)
        {
            case DragMode.Pan:
            {
                double coastX = MomentumProjector.Project(vx, 0.995);
                double coastY = MomentumProjector.Project(vy, 0.995);
                GoToZoom(ClampPanZoom(_panZoom.PanBy(coastX, coastY)), animate: true);
                break;
            }
            case DragMode.Swipe:
            {
                int count = _renderedImages.Count;
                int target = LightboxFlightMath.SelectSwipeTarget(_shownIndex, count, _slideOffset, vx, Pitch);
                if (target == _shownIndex)
                {
                    if (EffectiveMotionLevel == ArcMotionLevel.Full)
                    {
                        _slideVel = vx;
                        _slideAnimating = true;
                        EnsureAnimClock();
                    }
                    else
                    {
                        _slideOffset = 0.0;
                        _slideVel = 0.0;
                        InvalidateViewport();
                    }
                }
                else
                {
                    OpenOrMoveCore(target, _renderedImages, fromSwipe: true, swipeOffset: _slideOffset, swipeVelocity: vx);
                }
                break;
            }
            case DragMode.Dismiss:
            {
                if (LightboxFlightMath.ShouldDismiss(_dismissOffset, vy, _viewportSize.Height))
                {
                    CloseCore(restoreFocus: true);
                }
                else if (EffectiveMotionLevel == ArcMotionLevel.Full)
                {
                    _dismissVel = vy;
                    _dismissAnimating = true;
                    EnsureAnimClock();
                }
                else
                {
                    _dismissOffset = 0.0;
                    _dismissVel = 0.0;
                    ApplyChromeOpacityImperative();
                    InvalidateViewport();
                }
                break;
            }
        }
    }

    private void OnViewportPointerCancel(PointerEvent e)
    {
        if (!_pointerDown || e.PointerId != _pointerId)
        {
            return;
        }
        CancelActiveDrag();
        if (Math.Abs(_slideOffset) > 0.5)
        {
            _slideAnimating = true;
            EnsureAnimClock();
        }
        if (Math.Abs(_dismissOffset) > 0.5)
        {
            _dismissAnimating = true;
            EnsureAnimClock();
        }
    }

    private void CancelActiveDrag()
    {
        if (_pointerDown && _pointerId >= 0)
        {
            _lightboxSurfaceRef.Current?.ReleasePointerCapture(_pointerId);
        }
        _pointerDown = false;
        _pointerId = -1;
        _dragActive = false;
        _dragMode = DragMode.None;
        ApplyViewportCursorImperative();
    }

    private void HandleViewportTap(Point pos)
    {
        double nowMs = NowMs();
        float tapDx = pos.X - _lastTapPos.X;
        float tapDy = pos.Y - _lastTapPos.Y;
        float dist = MathF.Sqrt(tapDx * tapDx + tapDy * tapDy);
        bool isDoubleTap = (nowMs - _lastTapMs) <= DoubleTapMaxMs && dist <= DoubleTapMaxDistPx;

        if (isDoubleTap)
        {
            _lastTapMs = -10000.0;
            if (_panZoom.IsZoomed)
            {
                ResetZoom();
            }
            else
            {
                ZoomByCore(LightboxTokens.DoubleTapZoom, pos.X, pos.Y, animate: true);
            }
            return;
        }

        _lastTapMs = nowMs;
        _lastTapPos = pos;

        // Single click on the dark backdrop beside the photo closes immediately (when not zoomed).
        if (!_panZoom.IsZoomed && _shownIndex >= 0 && _shownIndex < _renderedImages.Count)
        {
            Rect photoRect = ComputeCurrentPhotoVisualRect(_renderedImages[_shownIndex]);
            if (!photoRect.Contains(pos))
            {
                CloseCore(restoreFocus: true);
            }
        }
    }

    private void OnViewportWheel(WheelEvent e)
    {
        if (!IsOpen || Math.Abs(_slideOffset) >= 0.5)
        {
            return;
        }
        e.PreventDefault();

        // Standard mouse wheel / trackpad scroll-to-zoom about pointer (negative DeltaY zooms in).
        double delta = -e.DeltaY;
        if (Math.Abs(delta) < 1e-4)
        {
            return;
        }
        double factor = Math.Exp(delta * 0.0025);
        Point local = ToViewportLocal(e.Position);
        ZoomByCore(factor, local.X, local.Y, animate: false);
    }

    // Keyboard Handlers -------------------------------------------------------------------------------------------

    private void HandleTileFocused(int index)
    {
        if (_focusIndex == index)
        {
            return;
        }
        _focusIndex = index;
        // Roving tabindex imperatively: keep one tab stop for the entire grid.
        for (int i = 0; i < _tileButtonRefs.Count; i++)
        {
            if (_tileButtonRefs[i].Current is { } el)
            {
                el.SetAttributeOverride("tabindex", i == index ? "0" : "-1");
            }
        }
    }

    private void HandleTileKeyDown(KeyEvent e, int index, int totalCount)
    {
        if (IsOpen || e.Modifiers != KeyModifiers.None)
        {
            return;
        }
        int cols = Math.Max(1, _renderedColumns);
        int target = e.Key switch
        {
            "ArrowLeft" => index - 1,
            "ArrowRight" => index + 1,
            "ArrowUp" => index - cols,
            "ArrowDown" => index + cols,
            "Home" => 0,
            "End" => totalCount - 1,
            _ => int.MinValue,
        };
        if (target == int.MinValue)
        {
            return;
        }
        e.PreventDefault();
        if (target >= 0 && target < _tileButtonRefs.Count)
        {
            HandleTileFocused(target);
            _tileButtonRefs[target].Current?.Focus();
        }
    }

    private void HandleRootKeyDown(KeyEvent e, IReadOnlyList<LightboxGalleryImage> images)
    {
        if (IsOpen)
        {
            HandleLightboxKeyDown(e, images);
        }
    }

    private void HandleLightboxKeyDown(KeyEvent e, IReadOnlyList<LightboxGalleryImage> images)
    {
        if (!IsOpen)
        {
            return;
        }
        if (e.Modifiers != KeyModifiers.None && e.Modifiers != KeyModifiers.Shift)
        {
            return;
        }

        const double step = LightboxTokens.KeyboardPanStep;
        switch (e.Key)
        {
            case "Escape":
                e.PreventDefault();
                CloseCore(restoreFocus: true);
                break;
            case "ArrowLeft" when _isZoomedFlag:
                e.PreventDefault();
                PanByKeyboard(step, 0.0);
                break;
            case "ArrowRight" when _isZoomedFlag:
                e.PreventDefault();
                PanByKeyboard(-step, 0.0);
                break;
            case "ArrowUp" when _isZoomedFlag:
                e.PreventDefault();
                PanByKeyboard(0.0, step);
                break;
            case "ArrowDown" when _isZoomedFlag:
                e.PreventDefault();
                PanByKeyboard(0.0, -step);
                break;
            case "ArrowLeft":
                e.PreventDefault();
                ShowPrevious();
                break;
            case "ArrowRight":
                e.PreventDefault();
                ShowNext();
                break;
            case "Home":
                e.PreventDefault();
                if (images.Count > 0) Open(0);
                break;
            case "End":
                e.PreventDefault();
                if (images.Count > 0) Open(images.Count - 1);
                break;
            case "+" or "=":
                e.PreventDefault();
                ZoomBy(LightboxTokens.ZoomButtonFactor);
                break;
            case "-" or "_":
                e.PreventDefault();
                ZoomBy(1.0 / LightboxTokens.ZoomButtonFactor);
                break;
            case "0":
                e.PreventDefault();
                ResetZoom();
                break;
            case "r" or "R":
                e.PreventDefault();
                if ((e.Modifiers & KeyModifiers.Shift) != 0 || string.Equals(e.Key, "R", StringComparison.Ordinal))
                {
                    RotateCounterClockwise();
                }
                else
                {
                    RotateClockwise();
                }
                break;
        }
    }

    // Tile Hover & Press (Imperative Zero-Rebuild) ----------------------------------------------------------------

    private void HandleTileHover(int index, bool entered)
    {
        if (index < 0 || index >= _tileHoverTarget.Length)
        {
            return;
        }
        _hoveredTileIndex = entered ? index : (_hoveredTileIndex == index ? -1 : _hoveredTileIndex);
        if (!entered && _pressedTileIndex == index)
        {
            HandleTilePressed(index, false);
        }

        double target = entered && EffectiveMotionLevel == ArcMotionLevel.Full ? LightboxTokens.TileHoverScale : 1.0;
        _tileHoverTarget[index] = target;
        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            EnsureAnimClock();
        }
        else
        {
            _tileHoverScale[index] = 1.0;
            ApplyTileHoverTransformImperative(index);
        }
    }

    private void HandleTilePressed(int index, bool pressed)
    {
        if (index < 0 || index >= _tileFaceRefs.Count)
        {
            return;
        }
        _pressedTileIndex = pressed ? index : (_pressedTileIndex == index ? -1 : _pressedTileIndex);
        ApplyTileFaceOpacityImperative(index);
    }

    private void SetHiddenTile(int index)
    {
        int prev = _hiddenTileIndex;
        if (prev == index)
        {
            return;
        }
        _hiddenTileIndex = index;
        if (prev >= 0 && prev < _tileFaceRefs.Count)
        {
            ApplyTileFaceOpacityImperative(prev);
        }
        if (index >= 0 && index < _tileFaceRefs.Count)
        {
            ApplyTileFaceOpacityImperative(index);
        }
    }

    private void ApplyTileFaceOpacityImperative(int index)
    {
        if (index < 0 || index >= _tileFaceRefs.Count)
        {
            return;
        }
        double op = _hiddenTileIndex == index
            ? 0.0
            : (_pressedTileIndex == index ? LightboxTokens.TilePressedOpacity : 1.0);
        _tileFaceRefs[index].Current?.SetStyleOverride("opacity", op.ToString("0.###", CultureInfo.InvariantCulture));
    }

    private void ApplyTileHoverTransformImperative(int index)
    {
        if (index < 0 || index >= _tileMediaRefs.Count || _tileMediaRefs[index].Current is not { } el)
        {
            return;
        }
        double s = _tileHoverScale[index];
        if (Math.Abs(s - 1.0) < 0.0004)
        {
            el.ClearVisualOverride();
        }
        else
        {
            el.SetVisualOverride(new VisualProps { ScaleX = (float)s, ScaleY = (float)s });
        }
    }

    // 60fps Unified Animation Loop (Zero DOM Rebuilds) ------------------------------------------------------------

    private void StartScrimTween(double target, double durationMs)
    {
        _scrimStart = _scrimProgress;
        _scrimTarget = target;
        _scrimElapsedMs = 0.0;
        _scrimDurationMs = Math.Max(1.0, durationMs);
        _scrimAnimating = Math.Abs(_scrimTarget - _scrimStart) > 1e-4;
    }

    private void StartChromeTween(double target, double durationMs, double delayMs)
    {
        _chromeStart = _chromeProgress;
        _chromeTarget = target;
        _chromeElapsedMs = 0.0;
        _chromeDelayMs = Math.Max(0.0, delayMs);
        _chromeDurationMs = Math.Max(1.0, durationMs);
        _chromeAnimating = Math.Abs(_chromeTarget - _chromeStart) > 1e-4;
    }

    private void StartViewFadeTween(double target, double durationMs)
    {
        _viewFadeStart = _viewFade;
        _viewFadeTarget = target;
        _viewFadeElapsedMs = 0.0;
        _viewFadeDurationMs = Math.Max(1.0, durationMs);
        _viewFadeAnimating = Math.Abs(_viewFadeTarget - _viewFadeStart) > 1e-4;
    }

    private void EnsureAnimClock()
    {
        if (_animTimer is not null || !IsMounted || Root?.Clock is null)
        {
            return;
        }
        _lastTickTime = Root.Clock.Now;
        _hasLastTickTime = true;
        _animTimer = Root.Clock.Schedule(s_frameStep, OnAnimTick);
    }

    private void StopTimer()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastTickTime = false;
    }

    private void OnAnimTick()
    {
        _animTimer = null;
        if (!IsMounted || Root?.Clock is null)
        {
            return;
        }

        TimeSpan now = Root.Clock.Now;
        double dt = _hasLastTickTime ? Math.Clamp((now - _lastTickTime).TotalSeconds, 0.001, 0.05) : 0.016;
        _lastTickTime = now;
        _hasLastTickTime = true;
        double dtMs = dt * 1000.0;

        bool anyActive = false;
        bool needViewportRepaint = false;
        bool needChromeOpacity = false;

        // 1. Tile hover scale smoothing (exponential approach matching ~480ms Considered ease-out).
        for (int i = 0; i < _tileHoverScale.Length; i++)
        {
            double diff = _tileHoverTarget[i] - _tileHoverScale[i];
            if (Math.Abs(diff) > 0.0004)
            {
                double k = 1.0 - Math.Exp(-dt * 14.0);
                _tileHoverScale[i] += diff * k;
                ApplyTileHoverTransformImperative(i);
                anyActive = true;
            }
            else if (Math.Abs(diff) > 0.0)
            {
                _tileHoverScale[i] = _tileHoverTarget[i];
                ApplyTileHoverTransformImperative(i);
            }
        }

        // 2. Shared-element flight spring.
        if (_flightAnimating)
        {
            bool moving = ArcSpecialParts.StepSpring(ref _flightProgress, ref _flightVel, _flightTarget, dt, _flightSpring);
            if (!moving)
            {
                _flightProgress = _flightTarget;
                _flightVel = 0.0;
                _flightAnimating = false;
            }
            else
            {
                anyActive = true;
            }
            needViewportRepaint = true;
        }

        // 3. Scrim opacity tween.
        if (_scrimAnimating)
        {
            _scrimElapsedMs += dtMs;
            double u = Math.Clamp(_scrimElapsedMs / _scrimDurationMs, 0.0, 1.0);
            double eased = _scrimTarget > _scrimStart ? LightboxFlightMath.EaseEnter(u) : LightboxFlightMath.EaseStandard(u);
            _scrimProgress = _scrimStart + (_scrimTarget - _scrimStart) * eased;
            if (u >= 1.0)
            {
                _scrimProgress = _scrimTarget;
                _scrimAnimating = false;
            }
            else
            {
                anyActive = true;
            }
            needViewportRepaint = true;
        }

        // 4. Chrome opacity tween (with 120ms enter delay matching s_chromeIn).
        if (_chromeAnimating)
        {
            _chromeElapsedMs += dtMs;
            if (_chromeElapsedMs >= _chromeDelayMs)
            {
                double u = Math.Clamp((_chromeElapsedMs - _chromeDelayMs) / _chromeDurationMs, 0.0, 1.0);
                double eased = _chromeTarget > _chromeStart ? LightboxFlightMath.EaseEnter(u) : LightboxFlightMath.EaseStandard(u);
                _chromeProgress = _chromeStart + (_chromeTarget - _chromeStart) * eased;
                if (u >= 1.0)
                {
                    _chromeProgress = _chromeTarget;
                    _chromeAnimating = false;
                }
                else
                {
                    anyActive = true;
                }
                needChromeOpacity = true;
            }
            else
            {
                anyActive = true;
            }
        }

        // 5. Reduced-motion view fade tween.
        if (_viewFadeAnimating)
        {
            _viewFadeElapsedMs += dtMs;
            double u = Math.Clamp(_viewFadeElapsedMs / _viewFadeDurationMs, 0.0, 1.0);
            _viewFade = _viewFadeStart + (_viewFadeTarget - _viewFadeStart) * LightboxFlightMath.EaseStandard(u);
            if (u >= 1.0)
            {
                _viewFade = _viewFadeTarget;
                _viewFadeAnimating = false;
            }
            else
            {
                anyActive = true;
            }
            needViewportRepaint = true;
            needChromeOpacity = true;
        }

        // 6. Reduced-motion photo cross-fade tween.
        if (_photoFadeAnimating)
        {
            _photoFadeElapsedMs += dtMs;
            double u = Math.Clamp(_photoFadeElapsedMs / LightboxTokens.FadeMs, 0.0, 1.0);
            _photoFade = LightboxFlightMath.EaseStandard(u);
            if (u >= 1.0)
            {
                _photoFade = 1.0;
                _photoFadeAnimating = false;
                RestoreTrueNeighbors();
            }
            else
            {
                anyActive = true;
            }
            needViewportRepaint = true;
        }

        // 7. Horizontal slide spring.
        if (_slideAnimating)
        {
            bool moving = ArcSpecialParts.StepSpring(ref _slideOffset, ref _slideVel, 0.0, dt, LightboxFlightMath.SlideSpring);
            if (!moving || (Math.Abs(_slideOffset) < 0.25 && Math.Abs(_slideVel) < 1.5))
            {
                _slideOffset = 0.0;
                _slideVel = 0.0;
                _slideAnimating = false;
                RestoreTrueNeighbors();
            }
            else
            {
                anyActive = true;
            }
            needViewportRepaint = true;
        }

        // 8. Cancelled vertical pull snap-back spring.
        if (_dismissAnimating)
        {
            bool moving = ArcSpecialParts.StepSpring(ref _dismissOffset, ref _dismissVel, 0.0, dt, LightboxFlightMath.PullBackSpring);
            if (!moving || (Math.Abs(_dismissOffset) < 0.25 && Math.Abs(_dismissVel) < 1.5))
            {
                _dismissOffset = 0.0;
                _dismissVel = 0.0;
                _dismissAnimating = false;
            }
            else
            {
                anyActive = true;
            }
            needViewportRepaint = true;
            needChromeOpacity = true;
        }

        // 9. Anchored zoom / pan coast spring.
        if (_zoomAnimating)
        {
            bool moving = ArcSpecialParts.StepSpring(ref _zoomProgress, ref _zoomVel, 1.0, dt, LightboxFlightMath.ZoomSpring);
            if (!moving)
            {
                _zoomProgress = 1.0;
                _zoomVel = 0.0;
                _zoomAnimating = false;
                _panZoom = _zoomTo;
            }
            else
            {
                _panZoom = LightboxPanZoom.Interpolate(_zoomFrom, _zoomTo, _zoomProgress);
                anyActive = true;
            }
            needViewportRepaint = true;
        }

        // Phase arrival transitions.
        if (_phase == LightboxPhase.Opening && !_flightAnimating && !_scrimAnimating && !_viewFadeAnimating)
        {
            _phase = LightboxPhase.Open;
            _hasCloseStartRect = false;
            needViewportRepaint = true;
        }
        else if (_phase == LightboxPhase.Closing && !_flightAnimating && !_scrimAnimating && !_viewFadeAnimating)
        {
            CompleteCloseImmediate();
            if (anyActive)
            {
                EnsureAnimClock();
            }
            return;
        }

        if (needChromeOpacity)
        {
            ApplyChromeOpacityImperative();
        }
        if (needViewportRepaint)
        {
            InvalidateViewport();
        }
        if (anyActive)
        {
            _animTimer = Root.Clock.Schedule(s_frameStep, OnAnimTick);
        }
    }

    // Lightbox DrawingSurface Paint (Retina Vector + Bitmap + Backdrop Blur + Shared-Element Flight) --------------

    private void PaintLightboxViewport(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        Rect bounds = ctx.ContentBox;
        if (bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return;
        }
        _viewportSize = bounds.Size;

        double dismissP = LightboxFlightMath.DismissProgress(_dismissOffset, bounds.Height);
        double scrimAlpha = LightboxFlightMath.ScrimAlpha(_scrimProgress, dismissP);

        // 1. Backdrop blur + near-black scrim (always dark, matching LightboxGalleryToken.BackdropColor).
        if (scrimAlpha > 0.002)
        {
            if (!ReduceTransparency)
            {
                var fullRR = new RoundRect(bounds, 0f);
                dc.DrawBackdrop(in fullRR, s_backdropBlurFilter, (float)scrimAlpha);
            }
            Color backdrop = Backdrop ?? LightboxTokens.BackdropColor;
            dc.FillRect(bounds, ArcSpecialParts.WithAlpha(backdrop, backdrop.A * (float)scrimAlpha));
        }

        if (_shownIndex < 0 || _shownIndex >= _renderedImages.Count)
        {
            return;
        }

        float viewOpacity = (float)Math.Clamp(_viewFade, 0.0, 1.0);
        if (viewOpacity <= 0.002f)
        {
            return;
        }

        var currentImg = _renderedImages[_shownIndex];
        bool isFlightRender = _flies && (_phase == LightboxPhase.Opening || _phase == LightboxPhase.Closing) && _flightAnimating;

        if (isFlightRender)
        {
            Rect targetRect = _phase == LightboxPhase.Closing && _hasCloseStartRect
                ? _closeStartRect
                : ComputeFittedRectFor(currentImg);
            Rect flightRect = LightboxFlightMath.InterpolateFlightRect(_flightSourceRect, targetRect, _flightProgress);
            float flightRadius = LightboxFlightMath.FlightCornerRadius(LightboxTokens.TileCornerRadius, _flightProgress);

            PaintPhotoShadow(dc, flightRect, flightRadius, (float)(0.42 * Math.Clamp(_flightProgress, 0.0, 1.0)));
            LightboxGalleryArt.PaintCropped(
                dc,
                flightRect,
                currentImg,
                _shownIndex,
                preferThumbnail: false,
                cornerRadius: flightRadius,
                opacity: viewOpacity);
            return;
        }

        double pitch = Pitch;

        // 2. Pooled neighbour slots while swiping horizontally.
        if (Math.Abs(_slideOffset) > 0.5)
        {
            if (_prevSlotIndex >= 0 && _prevSlotIndex < _renderedImages.Count)
            {
                var prevImg = _renderedImages[_prevSlotIndex];
                Rect prevRect = OffsetRect(ComputeFittedRectFor(prevImg), (float)(-pitch + _slideOffset), 0f);
                if (prevRect.Right > 0f && prevRect.Left < bounds.Width)
                {
                    LightboxGalleryArt.PaintCropped(dc, prevRect, prevImg, _prevSlotIndex, preferThumbnail: false, opacity: viewOpacity);
                    PaintSubtleFrameHairline(dc, prevRect, viewOpacity);
                }
            }
            if (_nextSlotIndex >= 0 && _nextSlotIndex < _renderedImages.Count)
            {
                var nextImg = _renderedImages[_nextSlotIndex];
                Rect nextRect = OffsetRect(ComputeFittedRectFor(nextImg), (float)(pitch + _slideOffset), 0f);
                if (nextRect.Right > 0f && nextRect.Left < bounds.Width)
                {
                    LightboxGalleryArt.PaintCropped(dc, nextRect, nextImg, _nextSlotIndex, preferThumbnail: false, opacity: viewOpacity);
                    PaintSubtleFrameHairline(dc, nextRect, viewOpacity);
                }
            }
        }

        // 3. Current photo with anchored pan/zoom, horizontal swipe offset, and vertical pull-to-dismiss shrink.
        Rect currentRect = ComputeCurrentPhotoVisualRect(currentImg);
        float currentOpacity = viewOpacity * (float)Math.Clamp(_photoFade, 0.0, 1.0);
        if (currentOpacity > 0.002f)
        {
            if (!_panZoom.IsZoomed)
            {
                PaintPhotoShadow(dc, currentRect, 0f, 0.38f * currentOpacity * (float)(1.0 - dismissP * 0.6));
            }
            if (_rotationDegrees != 0)
            {
                bool quarter = _rotationDegrees is 90 or 270;
                float cx = currentRect.X + currentRect.Width * 0.5f;
                float cy = currentRect.Y + currentRect.Height * 0.5f;
                float unrotW = quarter ? currentRect.Height : currentRect.Width;
                float unrotH = quarter ? currentRect.Width : currentRect.Height;
                Rect unrotRect = new(cx - unrotW * 0.5f, cy - unrotH * 0.5f, unrotW, unrotH);
                dc.Save();
                dc.Transform(Matrix3x2.CreateRotation(_rotationDegrees * (MathF.PI / 180f), new Vector2(cx, cy)));
                LightboxGalleryArt.PaintCropped(dc, unrotRect, currentImg, _shownIndex, preferThumbnail: false, opacity: currentOpacity);
                dc.Restore();
            }
            else
            {
                LightboxGalleryArt.PaintCropped(dc, currentRect, currentImg, _shownIndex, preferThumbnail: false, opacity: currentOpacity);
            }
            if (!_panZoom.IsZoomed)
            {
                PaintSubtleFrameHairline(dc, currentRect, currentOpacity);
            }
        }
    }

    private static void PaintPhotoShadow(DrawingContext dc, Rect rect, float radius, float alpha)
    {
        if (alpha <= 0.01f || rect.Width <= 1f || rect.Height <= 1f)
        {
            return;
        }
        var rr = new RoundRect(rect, radius);
        dc.DrawBoxShadow(
            in rr,
            new BoxShadow(
                0f,
                18f,
                42f,
                -8f,
                new Color(0f, 0f, 0f, Math.Clamp(alpha, 0f, 0.7f))));
    }

    private static void PaintSubtleFrameHairline(DrawingContext dc, Rect rect, float opacity)
    {
        if (opacity <= 0.01f)
        {
            return;
        }
        dc.StrokeRect(rect, new Color(1f, 1f, 1f, 0.07f * opacity), new Stroke(1f));
    }

    // Geometry & Helpers ------------------------------------------------------------------------------------------

    private Rect ComputeFittedRectFor(LightboxGalleryImage image)
    {
        var (marginX, marginY) = LightboxFlightMath.PhotoMarginFor(_viewportSize.Width);
        double naturalRatio = LightboxGalleryArt.ResolveNaturalAspectRatio(image);
        if (_rotationDegrees is 90 or 270 && ReferenceEquals(image, _shownIndex >= 0 && _shownIndex < _renderedImages.Count ? _renderedImages[_shownIndex] : null))
        {
            naturalRatio = 1.0 / Math.Max(1e-4, naturalRatio);
        }
        return LightboxFlightMath.ComputeFittedPhotoRect(_viewportSize, marginX, marginY, naturalRatio);
    }

    private Rect ComputeCurrentPhotoVisualRect(LightboxGalleryImage image)
    {
        Rect fitted = ComputeFittedRectFor(image);
        Rect transformed = _panZoom.WorldToScreen(fitted);

        if (Math.Abs(_dismissOffset) > 0.001)
        {
            double dismissP = LightboxFlightMath.DismissProgress(_dismissOffset, _viewportSize.Height);
            float scale = (float)LightboxFlightMath.PullScale(dismissP);
            float cx = transformed.X + transformed.Width * 0.5f;
            float cy = transformed.Y + transformed.Height * 0.5f;
            float w = transformed.Width * scale;
            float h = transformed.Height * scale;
            transformed = new Rect(cx - w * 0.5f, cy - h * 0.5f + (float)_dismissOffset, w, h);
        }

        if (Math.Abs(_slideOffset) > 0.001)
        {
            transformed = OffsetRect(transformed, (float)_slideOffset, 0f);
        }

        return transformed;
    }

    private Rect CaptureTileRect(int index)
    {
        if (index >= 0 && index < _tileFaceRefs.Count && _tileFaceRefs[index].Current is { } el)
        {
            Rect rect = el.GetBoundingClientRect();
            if (rect.Width > 0.5f && rect.Height > 0.5f)
            {
                return rect;
            }
        }
        return Rect.Empty;
    }

    private void HandleGridWidthChanged(float width)
    {
        if (!float.IsFinite(width) || width <= 1f)
        {
            return;
        }
        if (Math.Abs(_gridWidth - width) < 0.75)
        {
            return;
        }
        _gridWidth = width;
        if (IsMounted)
        {
            _layoutRevision.Update(v => v + 1);
        }
    }

    private void HandleViewportResized(Size size)
    {
        if (!float.IsFinite(size.Width) || !float.IsFinite(size.Height) || size.Width <= 1f || size.Height <= 1f)
        {
            return;
        }
        bool wasCompact = _viewportSize.Width < LightboxTokens.CompactBreakpoint;
        bool isCompact = size.Width < LightboxTokens.CompactBreakpoint;
        _viewportSize = size;
        _panZoom = ClampPanZoom(_panZoom);
        InvalidateViewport();
        if (wasCompact != isCompact && IsMounted && IsOpen)
        {
            _chromeRevision.Update(v => v + 1);
        }
    }

    private void EnsureTileArrays(int count)
    {
        while (_tileButtonRefs.Count < count)
        {
            _tileButtonRefs.Add(new Ref<Element>());
            _tileFaceRefs.Add(new Ref<Element>());
            _tileMediaRefs.Add(new Ref<Element>());
        }
        if (_tileHoverScale.Length != count)
        {
            var nextScale = new double[count];
            var nextTarget = new double[count];
            for (int i = 0; i < count; i++)
            {
                nextScale[i] = i < _tileHoverScale.Length ? _tileHoverScale[i] : 1.0;
                nextTarget[i] = i < _tileHoverTarget.Length ? _tileHoverTarget[i] : 1.0;
            }
            _tileHoverScale = nextScale;
            _tileHoverTarget = nextTarget;
        }
    }

    private void InvalidateViewport() => (_lightboxSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void ApplyChromeOpacityImperative()
    {
        if (_chromeRef.Current is { } chrome)
        {
            double dismissP = LightboxFlightMath.DismissProgress(_dismissOffset, _viewportSize.Height);
            double op = LightboxFlightMath.ChromeAlpha(_chromeProgress, dismissP) * Math.Clamp(_viewFade, 0.0, 1.0);
            chrome.SetStyleOverride("opacity", op.ToString("0.####", CultureInfo.InvariantCulture));
        }
    }

    private void ApplyViewportCursorImperative()
    {
        if (_lightboxSurfaceRef.Current is { } vp)
        {
            string cursor = _dragMode == DragMode.Pan
                ? "grabbing"
                : (_isZoomedFlag ? "grab" : "default");
            vp.SetStyleOverride("cursor", cursor);
        }
    }

    private void UpdateRootAttributes()
    {
        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-open", IsOpen ? "true" : "false");
            root.SetAttributeOverride("data-zoomed", _isZoomedFlag ? "true" : "false");
            root.SetAttributeOverride("data-open-index", CurrentOpenIndex.ToString(CultureInfo.InvariantCulture));
            root.SetAttributeOverride("data-rotation", _rotationDegrees.ToString(CultureInfo.InvariantCulture));
        }
        if (_viewerRef.Current is { } viewer)
        {
            viewer.SetAttributeOverride("data-open-index", CurrentOpenIndex.ToString(CultureInfo.InvariantCulture));
            viewer.SetAttributeOverride("data-zoomed", _isZoomedFlag ? "true" : "false");
            viewer.SetAttributeOverride("data-rotation", _rotationDegrees.ToString(CultureInfo.InvariantCulture));
        }
    }

    private Point ToViewportLocal(Point clientPoint)
    {
        if (_lightboxSurfaceRef.Current is { } el)
        {
            Rect r = el.GetBoundingClientRect();
            return new Point(clientPoint.X - r.X, clientPoint.Y - r.Y);
        }
        return clientPoint;
    }

    private double NowMs() => Root?.Clock?.Now.TotalMilliseconds ?? 0.0;

    private void RecordVelocitySample(Point pos)
    {
        _velSamples[_velSampleHead] = (NowMs(), pos.X, pos.Y);
        _velSampleHead = (_velSampleHead + 1) % VelocitySampleCapacity;
        if (_velSampleCount < VelocitySampleCapacity)
        {
            _velSampleCount++;
        }
    }

    private (double Vx, double Vy) ComputeReleaseVelocity()
    {
        if (_velSampleCount < 2)
        {
            return (0.0, 0.0);
        }
        int latestIdx = (_velSampleHead - 1 + VelocitySampleCapacity) % VelocitySampleCapacity;
        var latest = _velSamples[latestIdx];
        var oldest = latest;
        for (int i = 1; i < _velSampleCount; i++)
        {
            int idx = (latestIdx - i + VelocitySampleCapacity) % VelocitySampleCapacity;
            var candidate = _velSamples[idx];
            if (latest.TimeMs - candidate.TimeMs > 120.0)
            {
                break;
            }
            oldest = candidate;
        }
        double dtSec = (latest.TimeMs - oldest.TimeMs) / 1000.0;
        if (dtSec < 0.004)
        {
            return (0.0, 0.0);
        }
        return ((latest.X - oldest.X) / dtSec, (latest.Y - oldest.Y) / dtSec);
    }

    internal string NameOf(int index, LightboxGalleryImage image, int totalCount)
    {
        string prefix;
        try
        {
            prefix = string.Format(CultureInfo.CurrentCulture, ImageNameFormat, index + 1, totalCount);
        }
        catch (FormatException)
        {
            prefix = string.Format(CultureInfo.CurrentCulture, "Photo {0} of {1}", index + 1, totalCount);
        }
        string? detail = !string.IsNullOrEmpty(image.Description)
            ? image.Description
            : (!string.IsNullOrEmpty(image.Caption) ? image.Caption : image.Title);
        return string.IsNullOrEmpty(detail) ? prefix : prefix + ": " + detail;
    }

    private static Rect OffsetRect(Rect r, float dx, float dy) => new(r.X + dx, r.Y + dy, r.Width, r.Height);

    private static Filter CreateBackdropBlurFilter(float blurRadius, float saturate)
    {
        float sigma = blurRadius * 0.57735f + 0.5f;
        return MathF.Abs(saturate - 1f) > 0.01f
            ? new Filter(FilterOperation.Blur(sigma), FilterOperation.Saturate(saturate))
            : new Filter(FilterOperation.Blur(sigma));
    }
}
