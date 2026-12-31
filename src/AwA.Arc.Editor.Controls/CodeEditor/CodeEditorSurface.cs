using System.Buffers;
using System.Globalization;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Commands;
using AwA.Arc.Editor.Config;
using AwA.Arc.Editor.Cursor;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Model.BracketPairs;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.Platform.Markers;
using AwA.Arc.Editor.Standalone;
using AwA.Arc.Editor.Tokens;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using EditorViewModel = AwA.Arc.Editor.ViewModel.ViewModel;
using EditorTextRange = AwA.Arc.Editor.TextRange;

namespace AwA.Arc;

[Flags]
internal enum CodeEditorLayers
{
    None = 0,
    Background = 1 << 0,
    Selection = 1 << 1,
    Text = 1 << 2,
    Decorations = 1 << 3,
    Cursors = 1 << 4,
    Gutter = 1 << 5,
    Minimap = 1 << 6,
    OverviewRuler = 1 << 7,
    ScrollBars = 1 << 8,
    All = Background | Selection | Text | Decorations | Cursors | Gutter | Minimap | OverviewRuler | ScrollBars,
}

internal enum CodeEditorSurfaceCursor
{
    Text,
    Default,
    Pointer,
}

internal enum CodeEditorMouseTargetType
{
    Unknown,
    GutterGlyphMargin,
    GutterLineNumbers,
    GutterLineDecorations,
    GutterViewZone,
    ContentText,
    ContentEmpty,
    ContentViewZone,
    ContentWidget,
    OverlayWidget,
    Scrollbar,
}

internal sealed record CodeEditorMouseTarget(CodeEditorMouseTargetType Type, TextPosition? Position, EditorTextRange? Range)
{
    public string? Detail { get; init; }
    public int MouseColumn { get; init; }
    public Point Point { get; init; }
}

internal sealed class CodeEditorMouseEvent(PointerEvent e, CodeEditorMouseTarget target)
{
    public PointerEvent Event { get; } = e;
    public CodeEditorMouseTarget Target { get; } = target;
    public bool Handled { get; set; }
}

/// <summary>An inline view zone inserted between model lines (e.g., CodeLens, Diff deleted/empty lines, PeekView).</summary>
internal sealed class CodeEditorViewZone
{
    public string Id { get; internal set; } = string.Empty;
    public int AfterLineNumber { get; set; }
    public int AfterColumn { get; set; }
    public double HeightInPx { get; set; }
    public Action<DrawingContext, Rect, CodeEditorPalette>? Draw { get; set; }
    public Func<Rect, Node>? BuildOverlayNode { get; set; }
}

/// <summary>Inline ghost text drawn at a model position (used by InlineCompletions).</summary>
internal sealed record CodeEditorGhostText(TextPosition Position, string Text);

/// <summary>Syntax-colored miniature segment on a single minimap row (0-based visual columns).</summary>
internal readonly record struct MinimapLineSegment(int StartCol, int EndCol, Color Color);

/// <summary>Snapshot of transient render cache and active timer counts for diagnostics and memory tests.</summary>
internal readonly record struct CodeEditorMemoryStats(
    int ShapedLineCacheCount,
    int ViewLineCacheCount,
    int MinimapSegmentCacheCount,
    int LineNumberGlyphCacheCount,
    int ActiveTimerCount);

/// <summary>
/// 5-layer self-drawn Monaco editor viewport built natively on Wave 0 <see cref="DrawingSurface"/> +
/// <see cref="CodeEditorShapedLine"/> + <see cref="CodeEditorTextInputClient"/>.
/// Each layer owns an independent <see cref="DrawingSurfaceElement"/> so cursor blink, selection drag,
/// decorations, gutter hover, minimap drag, and text edits repaint ONLY the affected layer(s).
/// </summary>
internal sealed class CodeEditorSurface : IDisposable
{
    private const double MinimapWidthPx = 84;
    private const double OverviewRulerWidthPx = 12;
    private const double ScrollBarSizePx = 10;
    private const double GutterPaddingRight = 14;
    private const double GutterLeadingPadding = 10;
    internal const int MaxViewLineCacheEntries = 256;
    internal const int MaxLineNumberGlyphCacheEntries = 512;
    internal const int MaxMinimapSegmentCacheEntries = 1024;
    internal const int MaxMinimapTokenizeLinesPerPaint = 200;

    private readonly CodeEditor _editor;
    private readonly CodeEditorTextInputClient _textInputClient;
    private readonly List<ColorOverride> _overrideScratch = [];
    private readonly Dictionary<string, CodeEditorViewZone> _viewZones = new(StringComparer.Ordinal);
    private readonly List<CodeEditorGhostText> _ghostTexts = [];
    private readonly List<string> _currentChords = [];
    private readonly Dictionary<int, CodeEditorShapedLine> _viewLineCache = new(64);
    private readonly Dictionary<int, GlyphRun> _lineNumberGlyphCache = new(128);
    private readonly List<Marker> _cachedMarkers = [];
    private readonly Dictionary<int, MinimapLineSegment[]> _minimapSegmentCache = new(256);
    private readonly List<MinimapLineSegment> _minimapScratchSegments = new(32);
    private readonly List<int> _minimapEvictScratch = new(128);
    private readonly Dictionary<Color, List<Rect>> _minimapColorBatches = new(16);
    private readonly List<List<Rect>> _minimapRectListPool = new(16);
    private static readonly Stroke s_squigglyStroke = new(1.1f, StrokeCap.Round, StrokeJoin.Round);
    private int _minimapCacheVersion = -1;
    private int _minimapCacheLineCount = -1;
    private int _minimapCacheMaxCols = -1;
    private int _minimapCacheThemeRevision = -1;
    private int _minimapThemeRevision;
    private bool _minimapCacheRenderCharacters = true;
    private bool _minimapProjected;
    private DisplayList? _minimapContentDisplayList;
    private int _minimapContentVersion = -1;
    private int _minimapContentLineCount = -1;
    private int _minimapContentStartLine = -1;
    private int _minimapContentEndLine = -1;
    private int _minimapContentMaxCols = -1;
    private int _minimapContentThemeRevision = -1;
    private int _minimapContentMarkersRevision = -1;
    private int _minimapContentScale = -1;
    private bool _minimapContentRenderCharacters;
    private bool _minimapContentProjected;
    private float _minimapContentLeft;
    private float _minimapContentWidth;
    private float _minimapContentHeight;
    private int _markersRevision;
    private bool _hoveringMinimap;
    private bool _markersCacheDirty = true;
    private Point _lastHoverLocal = new(float.NaN, float.NaN);
    private KeyModifiers _lastHoverModifiers;
    private double _maxObservedLineWidth;
    private double _lastAppliedMaxLineWidth = -1;
    private int _lastMaxLineWidthStartLine = -1;
    private int _lastMaxLineWidthEndLine = -1;
    private float _lastPaintScale = 1f;
    private bool _wheelVisualSubpixel;
    private bool _inWheelScroll;
    private IDisposable? _stabilizeTimer;
    private long _capturedPointerId = long.MinValue;

    [ThreadStatic]
    private static ushort[]? t_asciiGlyphBuf;
    [ThreadStatic]
    private static Point[]? t_asciiPosBuf;
    [ThreadStatic]
    private static List<Rect>? t_indentNormalRects;
    [ThreadStatic]
    private static List<Rect>? t_indentActiveRects;
    [ThreadStatic]
    private static List<Rect>? t_selectionRects;
    [ThreadStatic]
    private static List<Rect>? t_overviewErrorRects;
    [ThreadStatic]
    private static List<Rect>? t_overviewWarnRects;
    [ThreadStatic]
    private static List<Rect>? t_overviewInfoRects;
    [ThreadStatic]
    private static List<Point>? t_wsDotPoints;
    [ThreadStatic]
    private static List<Rect>? t_wsTabRects;

    private UIRoot? _root;
    private Element? _viewportEl;
    private DrawingSurfaceElement? _bgEl;
    private DrawingSurfaceElement? _selEl;
    private DrawingSurfaceElement? _textEl;
    private DrawingSurfaceElement? _decoEl;
    private DrawingSurfaceElement? _cursorEl;
    private DrawingSurfaceElement? _gutterEl;
    private DrawingSurfaceElement? _minimapEl;
    private DrawingSurfaceElement? _overviewEl;
    private DrawingSurfaceElement? _scrollEl;

    private CodeEditorTextMetrics _metrics;
    private CodeEditorTextCache _textCache;
    private CodeEditorPalette _palette;
    private Color[] _tokenPalette = [];
    private int _bracketColorBase = -1;
    private int _bracketColorCount;
    private int _inlayHintColorId = -1;
    private readonly Dictionary<Color, int> _extraForegroundColors = [];

    private int _paintDepth;
    private CodeEditorLayers _deferredLayers;
    private IDisposable? _deferredInvalidation;

    private double _viewportWidth = 640;
    private double _viewportHeight = 400;
    private double _gutterWidth = 48;
    private int _lastGutterDigits = 2;
    private double _minimapWidth;
    private double _overviewWidth = OverviewRulerWidthPx;
    private double _contentWidth = 580;

    private const double CaretAnimDurationMs = 90.0;
    private const double BlinkFadePeriodMs = 1000.0;
    private const double BlinkFrameIntervalMs = 33.0;
    private const double CaretFrameIntervalMs = 16.0;

    private bool _focused;
    private bool _blinkPhaseOn = true;
    private float _cursorOpacity = 1f;
    private float _cursorHeightScale = 1f;
    private TimeSpan _blinkStartTime;
    private IDisposable? _blinkTimer;
    private readonly List<Point> _caretRenderedPositions = [];
    private readonly List<Point> _caretFromPositions = [];
    private readonly List<Point> _caretTargetPositions = [];
    private TimeSpan _caretAnimStart;
    private bool _caretAnimating;
    private IDisposable? _caretAnimTimer;
    private bool _draggingSelection;
    private bool _draggingGutter;
    private bool _draggingColumn;
    private bool _draggingMinimap;
    private bool _draggingVScroll;
    private bool _draggingHScroll;
    private TextPosition _dragAnchor = new(1, 1);
    private TextPosition _lastDragPos = new(-1, -1);
    private int _dragAnchorLine = 1;
    private int _lastDragGutterLine = -1;
    private int _dragClickCount = 1;
    private long _lastClickTicks;
    private Point _lastClickPos;
    private double _scrollDragStartOffset;
    private double _scrollDragStartPointer;
    private int _indentGuideCacheVersion = -1;
    private int _indentGuideCacheStart = -1;
    private int _indentGuideCacheEnd = -1;
    private IReadOnlyList<int>? _indentGuidesCache;
    private int _activeGuideCacheVersion = -1;
    private int _activeGuideCacheStart = -1;
    private int _activeGuideCacheEnd = -1;
    private int _activeGuideCacheLine = -1;
    private ActiveIndentGuideInfo _activeGuideCache;
    private KeybindingResolver? _keybindingResolver;
    private bool _disposed;

    internal bool IsPointerDragging => _draggingSelection || _draggingGutter || _draggingColumn;
    internal float CursorOpacity => _cursorOpacity;
    internal float CursorHeightScale => _cursorHeightScale;
    internal bool IsCaretAnimating => _caretAnimating;
    internal Point? PrimaryCaretContentPosition => _caretRenderedPositions.Count > 0 ? _caretRenderedPositions[0] : null;

    public CodeEditorSurface(CodeEditor editor)
    {
        _editor = editor;
        _palette = CodeEditorPalette.FromTokens(ArcThemeManager.PeekTokens());
        _metrics = CodeEditorTextMetrics.CreatePlaceholder(editor.EffectiveFontFamilies, editor.FontSize, 1.35, editor.LineHeightPx);
        _textCache = new CodeEditorTextCache(_metrics);
        _textInputClient = new CodeEditorTextInputClient(this);
        if (editor.Document is null) editor.MarkerService.MarkerChanged += OnMarkersChanged;
        RebuildTokenPalette();
    }

    private void OnMarkersChanged(IReadOnlyList<Uri> resources)
    {
        if (_editor.Model.IsDisposed()) return;
        var myUri = _editor.Model.Uri;
        for (var i = 0; i < resources.Count; i++)
        {
            if (resources[i] == myUri)
            {
                _markersCacheDirty = true;
                _markersRevision++;
                InvalidateLayers(CodeEditorLayers.OverviewRuler | CodeEditorLayers.Minimap);
                return;
            }
        }
    }

    private void ClearIndentGuidesCache()
    {
        _indentGuidesCache = null;
        _indentGuideCacheVersion = -1;
        _indentGuideCacheStart = -1;
        _indentGuideCacheEnd = -1;
        _activeGuideCacheVersion = -1;
        _activeGuideCacheStart = -1;
        _activeGuideCacheEnd = -1;
        _activeGuideCacheLine = -1;
    }

    private void ClearViewLineCache()
    {
        foreach (var line in _viewLineCache.Values)
        {
            if (!line.IsOwnedByCache) line.Dispose();
        }
        _viewLineCache.Clear();
        ClearIndentGuidesCache();
        _lastMaxLineWidthStartLine = -1;
        _lastMaxLineWidthEndLine = -1;
    }

    internal void InvalidateLineCache()
    {
        ClearViewLineCache();
    }

    internal void InvalidateLineCacheForContentChange(ModelContentChangedEvent e)
    {
        if (_viewLineCache.Count == 0) return;
        if (!e.IsFlush && !_editor.WordWrap && e.Changes.Count == 1)
        {
            var c = e.Changes[0];
            if (c.Range.StartLineNumber == c.Range.EndLineNumber
                && !c.Text.Contains('\n')
                && !c.Text.Contains('\r')
                && _editor.ViewModel is { } vm
                && vm.GetLineCount() == _editor.Model.GetLineCount())
            {
                if (_viewLineCache.Remove(c.Range.StartLineNumber, out var removed) && !removed.IsOwnedByCache)
                {
                    removed.Dispose();
                }
                return;
            }
        }
        ClearViewLineCache();
    }

    internal void InvalidateLineCacheForTokenRanges(IReadOnlyList<ModelTokensChangedRange> ranges)
    {
        if (_viewLineCache.Count == 0 || ranges.Count == 0) return;
        if (!_editor.WordWrap && _editor.ViewModel is { } vm && vm.GetLineCount() == _editor.Model.GetLineCount())
        {
            for (var i = 0; i < ranges.Count; i++)
            {
                var r = ranges[i];
                for (var ln = r.FromLineNumber; ln <= r.ToLineNumber; ln++)
                {
                    if (_viewLineCache.Remove(ln, out var removed) && !removed.IsOwnedByCache)
                    {
                        removed.Dispose();
                    }
                }
            }
            return;
        }
        ClearViewLineCache();
    }

    internal void ScheduleVisibleLinesStabilized()
    {
        _stabilizeTimer?.Dispose();
        _stabilizeTimer = null;
        if (_disposed || _editor.ViewModel is null) return;
        if (_root?.Clock is { } clock)
        {
            _stabilizeTimer = clock.Schedule(TimeSpan.FromMilliseconds(32), () =>
            {
                _stabilizeTimer = null;
                if (!_disposed && !_editor.Model.IsDisposed())
                {
                    _editor.ViewModel?.VisibleLinesStabilized();
                }
            });
        }
        else
        {
            _editor.ViewModel.VisibleLinesStabilized();
        }
    }

    public CodeEditor Editor => _editor;
    public CodeEditorPalette Palette => _palette;
    public CodeEditorTextMetrics Metrics => _metrics;
    public CodeEditorTextInputClient TextInputClient => _textInputClient;
    public double GutterWidth => _gutterWidth;
    public double ContentLeft => _gutterWidth;
    public double ContentWidth => _contentWidth;
    public double ViewportWidth => _viewportWidth;
    public double ViewportHeight => _viewportHeight;
    public double LineHeight => _metrics.LineHeight;
    public double CharWidth => _metrics.CharWidth;
    internal double MinimapWidth => _minimapWidth;
    internal double OverviewWidth => _overviewWidth;
    internal double GutterLineNumberRightPadding
    {
        get
        {
            double afterWidth = 0;
            foreach (var col in _editor.Gutter.Columns)
            {
                if (!col.IsBeforeLineNumbers) afterWidth += col.EffectiveWidth;
            }
            return GutterPaddingRight + afterWidth;
        }
    }
    internal int BracketColorCount => _bracketColorCount;
    public IReadOnlyList<CodeEditorGhostText> GhostTexts => _ghostTexts;
    public IReadOnlyDictionary<string, CodeEditorViewZone> ViewZones => _viewZones;

    public event Action? ViewZonesVisualChanged;

    public void SetGhostTexts(IReadOnlyList<CodeEditorGhostText> items)
    {
        _ghostTexts.Clear();
        _ghostTexts.AddRange(items);
        InvalidateLayers(CodeEditorLayers.Text);
    }

    public string AddViewZone(CodeEditorViewZone zone)
    {
        if (_editor.ViewModel is not { } vm) return string.Empty;
        string id = string.Empty;
        vm.ChangeWhitespace(accessor =>
        {
            id = accessor.InsertWhitespace(zone.AfterLineNumber, zone.AfterColumn, zone.HeightInPx, 0);
            zone.Id = id;
            _viewZones[id] = zone;
        });
        InvalidateLayers(CodeEditorLayers.All);
        ViewZonesVisualChanged?.Invoke();
        return id;
    }

    public void RemoveViewZone(string id)
    {
        if (string.IsNullOrEmpty(id) || !_viewZones.Remove(id)) return;
        _editor.ViewModel?.ChangeWhitespace(accessor => accessor.RemoveWhitespace(id));
        InvalidateLayers(CodeEditorLayers.All);
        ViewZonesVisualChanged?.Invoke();
    }

    public void ClearViewZones()
    {
        if (_viewZones.Count == 0) return;
        var ids = _viewZones.Keys.ToArray();
        _viewZones.Clear();
        _editor.ViewModel?.ChangeWhitespace(accessor =>
        {
            foreach (var id in ids) accessor.RemoveWhitespace(id);
        });
        InvalidateLayers(CodeEditorLayers.All);
        ViewZonesVisualChanged?.Invoke();
    }

    /// <summary>
    /// Atomically removes <paramref name="removeIds"/> and inserts <paramref name="addZones"/> in a single
    /// <c>ViewModel.ChangeWhitespace</c> transaction and single repaint invalidation.
    /// </summary>
    public List<string> ReplaceViewZones(IReadOnlyList<string> removeIds, IReadOnlyList<CodeEditorViewZone> addZones)
    {
        var added = new List<string>(addZones.Count);
        if (_editor.ViewModel is not { } vm) return added;
        if (removeIds.Count == 0 && addZones.Count == 0) return added;

        vm.ChangeWhitespace(accessor =>
        {
            for (var i = 0; i < removeIds.Count; i++)
            {
                var id = removeIds[i];
                if (!string.IsNullOrEmpty(id) && _viewZones.Remove(id))
                {
                    accessor.RemoveWhitespace(id);
                }
            }
            for (var i = 0; i < addZones.Count; i++)
            {
                var zone = addZones[i];
                var id = accessor.InsertWhitespace(zone.AfterLineNumber, zone.AfterColumn, zone.HeightInPx, 0);
                zone.Id = id;
                _viewZones[id] = zone;
                added.Add(id);
            }
        });
        InvalidateLayers(CodeEditorLayers.All);
        ViewZonesVisualChanged?.Invoke();
        return added;
    }

    public void Attach(UIRoot? root, Element? viewportEl)
    {
        if (_root is not null) _root.LayoutCompleted -= OnLayoutCompleted;
        if (_editor.Document is not null)
        {
            _editor.MarkerService.MarkerChanged -= OnMarkersChanged;
            _editor.MarkerService.MarkerChanged += OnMarkersChanged;
        }
        _root = root;
        _viewportEl = viewportEl;
        if (_viewportEl is not null)
        {
            _viewportEl.CustomTextInputClient = _textInputClient;
        }
        if (_root is not null) _root.LayoutCompleted += OnLayoutCompleted;
        UpdateFont();
        SyncViewportSize();
        SnapCaretsToCurrentSelections();
        ResetBlinkTimer();
    }

    public void Detach()
    {
        if (_root is not null) _root.LayoutCompleted -= OnLayoutCompleted;
        if (_editor.Document is not null) _editor.MarkerService.MarkerChanged -= OnMarkersChanged;
        ClearGutterColumnHover();
        _editor.SetSurfaceHoverCursor(CodeEditorSurfaceCursor.Text);
        _hoveringMinimap = false;
        ReleasePointerCapture();
        if (_viewportEl is not null) _viewportEl.CustomTextInputClient = null;
        _blinkTimer?.Dispose();
        _blinkTimer = null;
        _caretAnimTimer?.Dispose();
        _caretAnimTimer = null;
        _caretAnimating = false;
        _stabilizeTimer?.Dispose();
        _stabilizeTimer = null;
        _deferredInvalidation?.Dispose();
        _deferredInvalidation = null;
        _deferredLayers = CodeEditorLayers.None;
        ClearViewLineCache();
        _textCache.Clear();
        _lineNumberGlyphCache.Clear();
        ResetMinimap();
        _minimapScratchSegments.Clear();
        _minimapEvictScratch.Clear();
        _indentGuidesCache = null;
        _indentGuideCacheVersion = -1;
        _activeGuideCacheVersion = -1;
        _root = null;
        _viewportEl = null;
        _bgEl = _selEl = _textEl = _decoEl = _cursorEl = _gutterEl = _minimapEl = _overviewEl = _scrollEl = null;
    }

    internal CodeEditorMemoryStats GetMemoryStatsForTesting() => new(
        ShapedLineCacheCount: _textCache.Count,
        ViewLineCacheCount: _viewLineCache.Count,
        MinimapSegmentCacheCount: _minimapSegmentCache.Count,
        LineNumberGlyphCacheCount: _lineNumberGlyphCache.Count,
        ActiveTimerCount: (_blinkTimer is not null ? 1 : 0)
            + (_caretAnimTimer is not null ? 1 : 0)
            + (_stabilizeTimer is not null ? 1 : 0));

    internal void TrimMemoryCaches()
    {
        ClearViewLineCache();
        _textCache.Clear();
        _lineNumberGlyphCache.Clear();
        ResetMinimap();
        _minimapScratchSegments.Clear();
        _minimapEvictScratch.Clear();
        _indentGuidesCache = null;
        _indentGuideCacheVersion = -1;
        _activeGuideCacheVersion = -1;
        _blinkTimer?.Dispose();
        _blinkTimer = null;
        _blinkPhaseOn = true;
        _cursorOpacity = 1f;
        _cursorHeightScale = 1f;
        StopCaretAnimation();
        _caretFromPositions.Clear();
        _caretTargetPositions.Clear();
        _stabilizeTimer?.Dispose();
        _stabilizeTimer = null;
        _hoveringMinimap = false;
        _wheelRemainderX = 0;
        _wheelRemainderY = 0;
        _wheelVisualSubpixel = false;
        ResetHoverTracking();
        if (!_disposed && _root is not null)
        {
            InvalidateLayers(CodeEditorLayers.All);
        }
    }

    public void BindLayerRefs(
        DrawingSurfaceElement? bg,
        DrawingSurfaceElement? sel,
        DrawingSurfaceElement? text,
        DrawingSurfaceElement? deco,
        DrawingSurfaceElement? cursor,
        DrawingSurfaceElement? gutter,
        DrawingSurfaceElement? minimap,
        DrawingSurfaceElement? overview,
        DrawingSurfaceElement? scroll)
    {
        _bgEl = bg;
        _selEl = sel;
        _textEl = text;
        _decoEl = deco;
        _cursorEl = cursor;
        _gutterEl = gutter;
        _minimapEl = minimap;
        _overviewEl = overview;
        _scrollEl = scroll;
    }

    public void UpdateTheme(ArcDesignTokens tokens, bool useVsCodeDarkModernPalette = false)
    {
        _palette = CodeEditorPalette.FromTokens(tokens, useVsCodeDarkModernPalette);
        RebuildTokenPalette();
        InvalidateLayers(CodeEditorLayers.All);
    }

    public void UpdateFont(TextEngine? explicitEngine = null)
    {
        var families = _editor.EffectiveFontFamilies;
        var size = _editor.FontSize;
        var explicitLineHeight = _editor.LineHeightPx;
        var targetEngine = explicitEngine ?? _root?.TextEngine;
        if (!_metrics.IsPlaceholder
            && Math.Abs(_metrics.FontSize - size) < 0.01
            && Math.Abs(_metrics.ExplicitLineHeight - explicitLineHeight) < 0.01
            && _metrics.FontFamilies.SequenceEqual(families)
            && (targetEngine is null || ReferenceEquals(_metrics.Engine, targetEngine)))
        {
            return;
        }
        if (targetEngine is null && _metrics.IsPlaceholder && _root is null)
        {
            // Defer font resolution until Attach() provides UIRoot.TextEngine (avoids duplicate SystemFonts scan)
            if (Math.Abs(_metrics.FontSize - size) >= 0.01
                || Math.Abs(_metrics.ExplicitLineHeight - explicitLineHeight) >= 0.01
                || !_metrics.FontFamilies.SequenceEqual(families))
            {
                _metrics = CodeEditorTextMetrics.CreatePlaceholder(families, size, 1.35, explicitLineHeight);
                _textCache.Dispose();
                _textCache = new CodeEditorTextCache(_metrics);
                _textCache.SetPalette(_tokenPalette);
                ClearViewLineCache();
                _lineNumberGlyphCache.Clear();
            }
            return;
        }
        _metrics = CodeEditorTextMetrics.GetOrCreate(families, size, 1.35, targetEngine, explicitLineHeight);
        _textCache.Dispose();
        _textCache = new CodeEditorTextCache(_metrics);
        ClearViewLineCache();
        _lineNumberGlyphCache.Clear();
        RebuildTokenPalette();
        UpdateConfiguration();
        InvalidateLayers(CodeEditorLayers.All);
    }

    public void RebuildTokenPalette()
    {
        var themeService = _editor.LanguageServices.ThemeService;
        var colorMap = themeService.GetColorMap();
        var list = new List<Color>(colorMap.Length + 10);
        for (var i = 0; i < colorMap.Length; i++)
        {
            list.Add(i <= 1 ? _palette.Foreground : CodeEditorPalette.FromRgba(colorMap[i]));
        }

        _bracketColorBase = list.Count;
        _bracketColorCount = 0;
        if (themeService.GetColorTheme() is StandaloneTheme theme)
        {
            foreach (var id in EditorColorRegistry.BracketHighlightingForegrounds)
            {
                if (theme.GetColorOrDefault(id) is { A: > 0 } c)
                {
                    list.Add(CodeEditorPalette.FromRgba(c));
                    _bracketColorCount++;
                }
            }
            var unexpected = theme.GetColorOrDefault(EditorColorRegistry.EditorBracketHighlightingUnexpectedBracketForeground);
            list.Add(unexpected is { } u ? CodeEditorPalette.FromRgba(u) : _palette.Error);
        }
        else
        {
            _bracketColorBase = -1;
        }

        _extraForegroundColors.Clear();
        _inlayHintColorId = list.Count;
        list.Add(_palette.InlayHintForeground);
        _extraForegroundColors[_palette.InlayHintForeground] = _inlayHintColorId;

        _tokenPalette = [.. list];
        _textCache.SetPalette(_tokenPalette, _palette.Foreground);
        ClearViewLineCache();
        _minimapThemeRevision++;
        ResetMinimap();
    }

    private int GetOrRegisterForegroundColorId(Color color)
    {
        if (_extraForegroundColors.TryGetValue(color, out var existing))
        {
            return existing;
        }

        var nextId = _tokenPalette.Length;
        var expanded = new Color[nextId + 1];
        Array.Copy(_tokenPalette, expanded, nextId);
        expanded[nextId] = color;
        _tokenPalette = expanded;
        _extraForegroundColors[color] = nextId;
        _textCache.AppendPaletteEntries(_tokenPalette);
        return nextId;
    }

    internal Color ResolveTokenColor(int colorId) => _textCache.ResolveColor(colorId, _palette.Foreground);

    private PaintScope EnterPaint()
    {
        _paintDepth++;
        return new PaintScope(this);
    }

    private readonly ref struct PaintScope(CodeEditorSurface surface)
    {
        public void Dispose() => surface._paintDepth--;
    }

    private void DeferInvalidation(CodeEditorLayers layers)
    {
        if (_disposed) return;
        if (_deferredInvalidation is not null)
        {
            _deferredLayers |= layers;
            return;
        }
        if (_root?.Clock is { } clock)
        {
            _deferredLayers |= layers;
            _deferredInvalidation = clock.Schedule(TimeSpan.Zero, FlushDeferredInvalidation);
        }
        else if (Reactive.CurrentThreadDispatcher is { } dispatcher)
        {
            _deferredLayers |= layers;
            var pending = new DeferredInvalidationToken();
            _deferredInvalidation = pending;
            dispatcher.Post(() =>
            {
                if (!pending.Cancelled) FlushDeferredInvalidation();
            });
        }
        else
        {
            // Nothing can run after this frame: keep the previous immediate behavior.
            InvalidateLayersNow(layers);
        }
    }

    private void FlushDeferredInvalidation()
    {
        _deferredInvalidation = null;
        var layers = _deferredLayers;
        _deferredLayers = CodeEditorLayers.None;
        if (_disposed || layers == CodeEditorLayers.None) return;
        InvalidateLayers(layers);
    }

    private sealed class DeferredInvalidationToken : IDisposable
    {
        public bool Cancelled { get; private set; }
        public void Dispose() => Cancelled = true;
    }

    public void InvalidateKeybindings() => _keybindingResolver = null;

    public void InvalidateLayers(CodeEditorLayers layers)
    {
        if (_paintDepth > 0)
        {
            // A layer's Draw callback can change editor state (minimap paint forces tokenization, which raises a
            // tokens-changed event; text paint can resolve real font metrics). AwAUI clears every dirty flag at the
            // end of the frame, so an InvalidatePaint issued while a layer is painting is dropped and layers that
            // already painted keep a stale display list until something else repaints them (AwA.Code#14: lines
            // below the pre-layout viewport stayed uncolored until scrolled). Replay it after the frame instead.
            DeferInvalidation(layers);
            return;
        }
        InvalidateLayersNow(layers);
    }

    private void InvalidateLayersNow(CodeEditorLayers layers)
    {
        if ((layers & CodeEditorLayers.Background) != 0) _bgEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Selection) != 0) _selEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Text) != 0) _textEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Decorations) != 0) _decoEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Cursors) != 0) _cursorEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Gutter) != 0) _gutterEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Minimap) != 0) _minimapEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.OverviewRuler) != 0) _overviewEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.ScrollBars) != 0) _scrollEl?.InvalidatePaint();
    }

    public void UpdateConfiguration()
    {
        if (_editor.Model.IsDisposed()) return;
        ComputeLayoutMetrics();
        var fontInfo = new FontInfo(
            pixelRatio: 1,
            fontFamily: string.Join(", ", _metrics.FontFamilies),
            fontWeight: "normal",
            fontSize: _metrics.FontSize,
            fontFeatureSettings: "",
            fontVariationSettings: BareFontInfo.FontVariationOff,
            lineHeight: _metrics.LineHeight,
            letterSpacing: 0,
            isMonospace: _metrics.IsMonospace,
            typicalHalfwidthCharacterWidth: _metrics.CharWidth,
            typicalFullwidthCharacterWidth: _metrics.FullwidthCharWidth,
            canUseHalfwidthRightwardsArrow: true,
            spaceWidth: _metrics.CharWidth,
            middotWidth: _metrics.CharWidth,
            wsmiddotWidth: _metrics.CharWidth,
            maxDigitWidth: _metrics.CharWidth,
            isTrusted: true);

        var wrapCols = _editor.WordWrap
            ? Math.Max(10, (int)Math.Floor(_contentWidth / Math.Max(4, _metrics.CharWidth)))
            : -1;

        var layoutOpts = new ViewLayoutOptions
        {
            LayoutInfo = new ViewLayoutOptions.LayoutInfoOptions(_contentWidth, _viewportHeight, ScrollBarSizePx),
            LineHeight = _metrics.LineHeight,
            Padding = new ViewLayoutOptions.PaddingOptions(4, 12),
            ScrollBeyondLastLine = true,
            ScrollBeyondLastColumn = 4,
            SmoothScrolling = _editor.SmoothScrolling,
            Scrollbar = new ViewLayoutOptions.ScrollbarOptions(AwA.Arc.Editor.ScrollbarVisibility.Auto, ScrollBarSizePx, false),
            WrappingInfo = new ViewLayoutOptions.WrappingInfoOptions(_editor.WordWrap),
            FontInfo = new ViewLayoutOptions.FontInfoOptions(_metrics.CharWidth),
            Minimap = new ViewLayoutOptions.MinimapOptions(_editor.ShowMinimap, "right"),
        };

        var cursorOpts = EditorOptions.Default with
        {
            ReadOnly = _editor.IsEffectiveReadOnly,
            LineHeight = _metrics.LineHeight,
            TypicalHalfwidthCharacterWidth = _metrics.CharWidth,
            LayoutHeight = _viewportHeight,
            AutoClosingBrackets = EditorAutoClosingStrategy.LanguageDefined,
            AutoClosingQuotes = EditorAutoClosingStrategy.LanguageDefined,
            AutoSurround = EditorAutoSurroundStrategy.LanguageDefined,
            AutoIndent = EditorAutoIndentStrategy.Full,
        };

        var vmOpts = new ViewModelOptions
        {
            FontInfo = fontInfo,
            Cursor = cursorOpts,
            Layout = layoutOpts,
            WrappingColumn = wrapCols,
            StickyScroll = new StickyScrollOptions(_editor.StickyScroll, _editor.StickyScrollMaxLineCount),
        };

        _editor.ApplyViewModelOptions(vmOpts);
        if (_editor.WordWrap) ClearViewLineCache();
        else ClearIndentGuidesCache();
        UpdateMaxLineWidth(reset: true);
        InvalidateLayers(CodeEditorLayers.All);
    }

    internal bool SyncGutterWidthIfNeeded()
    {
        if (_editor.Model.IsDisposed() || !_editor.ShowLineNumbers) return false;
        var digits = Math.Max(2, CountDigits(Math.Max(1, _editor.Model.GetLineCount())));
        if (digits == _lastGutterDigits) return false;
        UpdateConfiguration();
        return true;
    }

    private static int CountDigits(int value) =>
        value < 10 ? 1 :
        value < 100 ? 2 :
        value < 1_000 ? 3 :
        value < 10_000 ? 4 :
        value < 100_000 ? 5 :
        value < 1_000_000 ? 6 :
        value < 10_000_000 ? 7 :
        value < 100_000_000 ? 8 :
        value < 1_000_000_000 ? 9 : 10;

    private void ComputeLayoutMetrics()
    {
        if (_editor.Model.IsDisposed()) return;
        var lineCount = Math.Max(1, _editor.Model.GetLineCount());
        var digits = Math.Max(2, CountDigits(lineCount));
        _lastGutterDigits = digits;
        double beforeCols = 0, afterCols = 0;
        foreach (var col in _editor.Gutter.Columns)
        {
            if (col.IsBeforeLineNumbers) beforeCols += col.EffectiveWidth;
            else afterCols += col.EffectiveWidth;
        }

        _gutterWidth = _editor.ShowLineNumbers
            ? Math.Ceiling(GutterLeadingPadding + beforeCols + digits * _metrics.CharWidth + afterCols + GutterPaddingRight)
            : Math.Ceiling(GutterLeadingPadding + beforeCols + afterCols);

        _overviewWidth = OverviewRulerWidthPx;
        var minimapScale = Math.Clamp(_editor.MinimapScale, 1, 3);
        var desiredMinimapWidth = Math.Min(160, MinimapWidthPx + (minimapScale - 1) * 24);
        _minimapWidth = _editor.ShowMinimap && _viewportWidth > 320 ? desiredMinimapWidth : 0;
        _contentWidth = Math.Max(80, _viewportWidth - _gutterWidth - _minimapWidth - _overviewWidth);
    }

    private void OnLayoutCompleted(UIRoot _) => SyncViewportSize();

    public void SyncViewportSize()
    {
        if (_viewportEl is not { BoundingRect: { Width: > 0, Height: > 0 } rect }) return;
        if (Math.Abs(rect.Width - _viewportWidth) < 0.5 && Math.Abs(rect.Height - _viewportHeight) < 0.5) return;
        _viewportWidth = rect.Width;
        _viewportHeight = rect.Height;
        UpdateConfiguration();
        _editor.RaiseLayoutChange(new Size((float)_viewportWidth, (float)_viewportHeight));
    }

    private static EditorTextRange VisibleRangeOf(EditorViewModel vm, IPartialViewLinesViewportData vp)
    {
        var start = Math.Max(1, vp.StartLineNumber);
        var end = Math.Clamp(vp.EndLineNumber, start, Math.Max(1, vm.GetLineCount()));
        return new EditorTextRange(start, 1, end, vm.GetLineMaxColumn(end));
    }

    internal void UpdateMaxLineWidth(bool reset = false)
    {
        if (_editor.ViewModel is not { } vm) return;
        var vp = vm.ViewLayout.GetLinesViewportData();
        if (!reset
            && vp.StartLineNumber == _lastMaxLineWidthStartLine
            && vp.EndLineNumber == _lastMaxLineWidthEndLine)
        {
            return;
        }
        _lastMaxLineWidthStartLine = vp.StartLineNumber;
        _lastMaxLineWidthEndLine = vp.EndLineNumber;
        var visibleRange = VisibleRangeOf(vm, vp);
        double maxW = reset ? 0 : _maxObservedLineWidth;
        for (var line = vp.StartLineNumber; line <= vp.EndLineNumber; line++)
        {
            var w = GetShapedLine(line, visibleRange).Width;
            if (w > maxW) maxW = w;
        }
        _maxObservedLineWidth = maxW;
        if (reset || Math.Abs(maxW - _lastAppliedMaxLineWidth) > 0.5)
        {
            _lastAppliedMaxLineWidth = maxW;
            vm.ViewLayout.SetMaxLineWidth(maxW);
        }
    }

    // ---- Coordinate Helpers ----

    private double SnapSubpixelToDevicePixel(double rem)
    {
        if (!_wheelVisualSubpixel || rem == 0) return 0;
        var scale = _lastPaintScale > 0f ? (double)_lastPaintScale : 1.0;
        if (scale <= 1.01) return 0;
        return Math.Truncate(rem * scale) / scale;
    }

    private double GetVisualScrollTop(EditorViewModel vm)
    {
        var top = vm.ViewLayout.GetCurrentScrollTop();
        var sub = SnapSubpixelToDevicePixel(_wheelRemainderY);
        if (sub == 0) return top;
        var maxScroll = Math.Max(0, vm.ViewLayout.GetScrollHeight() - _viewportHeight);
        return Math.Clamp(top + sub, 0, maxScroll);
    }

    private double GetVisualScrollLeft(EditorViewModel vm)
    {
        var left = vm.ViewLayout.GetCurrentScrollLeft();
        var sub = SnapSubpixelToDevicePixel(_wheelRemainderX);
        if (sub == 0) return left;
        var maxScroll = Math.Max(0, vm.ViewLayout.GetScrollWidth() - _contentWidth);
        return Math.Clamp(left + sub, 0, maxScroll);
    }

    public double GetY(int viewLineNumber)
    {
        if (_editor.ViewModel is not { } vm) return 0;
        return vm.ViewLayout.GetVerticalOffsetForLineNumber(viewLineNumber) - GetVisualScrollTop(vm);
    }

    public double GetX(int viewLineNumber, int viewColumn)
    {
        if (_editor.ViewModel is not { } vm) return _gutterWidth;
        var vp = vm.ViewLayout.GetLinesViewportData();
        var shaped = GetShapedLine(viewLineNumber, VisibleRangeOf(vm, vp));
        return _gutterWidth + shaped.GetX(viewColumn) - GetVisualScrollLeft(vm);
    }

    internal double MeasurePreeditAdvance(string text, int charCount)
    {
        if (string.IsNullOrEmpty(text) || charCount <= 0) return 0;
        var count = Math.Clamp(charCount, 0, text.Length);
        if (_metrics.SupportsFastPath)
        {
            var allAscii = true;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c < ' ' || c > '~') { allAscii = false; break; }
            }
            if (allAscii) return count * _metrics.CharWidth;
        }

        var lineHeight = AwAUI.Text.LineHeight.Pixels((float)_metrics.LineHeight);
        var style = new TextStyle
        {
            FontFamilies = _metrics.FontFamilies,
            FontSize = (float)_metrics.FontSize,
            LineHeight = lineHeight,
            Color = _palette.Foreground,
        };
        var pb = new ParagraphBuilder(new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            LineHeight = lineHeight,
            WhiteSpace = WhiteSpace.Pre,
        }, _metrics.Engine);
        pb.PushStyle(style);
        pb.AddText(text);
        pb.Pop();
        var layout = pb.Build();
        layout.Layout(float.PositiveInfinity);
        return count >= text.Length
            ? layout.MaxIntrinsicWidth
            : layout.GetCaretRect(new AwAUI.Text.TextPosition(count)).X;
    }

    internal double GetPrimaryCaretViewportX()
    {
        if (_editor.ViewModel is not { } vm) return _gutterWidth;
        var pos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(vm.GetPosition());
        var x = GetX(pos.LineNumber, pos.Column);
        if (_textInputClient.IsComposing)
        {
            x += MeasurePreeditAdvance(_textInputClient.PreeditText, _textInputClient.PreeditSelection.End);
        }
        return x;
    }

    public Rect GetImeCaretRect(string preedit, int preeditCaret)
    {
        if (_editor.ViewModel is not { } vm) return default;
        var pos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(vm.GetPosition());
        var x = GetX(pos.LineNumber, pos.Column) + MeasurePreeditAdvance(preedit, preeditCaret);
        var y = GetY(pos.LineNumber);
        var hostRect = _viewportEl?.GetBoundingClientRect() ?? default;
        return new Rect((float)(hostRect.X + x), (float)(hostRect.Y + y), 2f, (float)_metrics.LineHeight);
    }

    public void NotifyImeStateChanged()
    {
        _viewportEl?.NotifyTextInputStateChanged();
    }

    internal CodeEditorShapedLine GetShapedLine(int viewLineNumber, EditorTextRange visibleRange)
    {
        if (_viewLineCache.TryGetValue(viewLineNumber, out var cached))
        {
            return cached;
        }
        var vm = _editor.ViewModel!;
        // Reveal and IME can query a line before the viewport has scrolled to it.
        var data = viewLineNumber >= visibleRange.StartLineNumber && viewLineNumber <= visibleRange.EndLineNumber
            ? vm.GetViewportViewLineRenderingData(visibleRange, viewLineNumber)
            : vm.GetViewLineRenderingData(viewLineNumber);
        var colors = ComputeLineColors(viewLineNumber, data);
        var shaped = data.Source.IsSegmented
            ? new CodeEditorShapedLine(_textCache, data.Source, data.TabSize, colors)
            : _textCache.GetLine(data.Content, data.TabSize, colors);
        if (_viewLineCache.Count >= MaxViewLineCacheEntries) ClearViewLineCache();
        _viewLineCache[viewLineNumber] = shaped;
        return shaped;
    }

    private CodeEditorLineColors? ComputeLineColors(int viewLineNumber, ViewLineRenderingData data)
    {
        _overrideScratch.Clear();
        var maxCol = data.MaxColumn;

        // Colorized brackets + inline decoration foreground/style/opacity overrides
        for (var i = 0; i < data.InlineDecorations.Count; i++)
        {
            var dec = data.InlineDecorations[i];
            var cls = dec.InlineClassName;
            if (string.IsNullOrEmpty(cls)) continue;

            var range = dec.Range;
            var startCol = range.StartLineNumber < viewLineNumber ? 1 : range.StartColumn;
            var endCol = range.EndLineNumber > viewLineNumber ? maxCol : range.EndColumn;
            if (endCol <= startCol) continue;

            if (_editor.BracketPairColorizationEnabled && _bracketColorBase >= 0 && cls == ColorProvider.UnexpectedClosingBracketClassName)
            {
                _overrideScratch.Add(new ColorOverride(startCol - 1, endCol - 1, _bracketColorBase + _bracketColorCount));
                continue;
            }
            if (_editor.BracketPairColorizationEnabled && _bracketColorBase >= 0 && _bracketColorCount > 0
                && cls.StartsWith(ColorProvider.LevelClassNamePrefix, StringComparison.Ordinal)
                && int.TryParse(cls.AsSpan(ColorProvider.LevelClassNamePrefix.Length), out var lvl))
            {
                _overrideScratch.Add(new ColorOverride(startCol - 1, endCol - 1, _bracketColorBase + (lvl % _bracketColorCount)));
                continue;
            }

            foreach (var style in _editor.DecorationStyles.GetAll(cls))
            {
                var fg = style.Foreground.Resolve(_palette);
                var colorId = fg is { } resolvedFg ? GetOrRegisterForegroundColorId(resolvedFg) : -1;
                if (colorId >= 0 || style.FontStyle != AwA.Arc.Editor.Tokens.FontStyle.None)
                {
                    _overrideScratch.Add(new ColorOverride(startCol - 1, endCol - 1, colorId, style.FontStyle));
                }
            }
        }

        if (_overrideScratch.Count > 1)
        {
            _overrideScratch.Sort(static (a, b) => a.Start.CompareTo(b.Start));
        }

        return CodeEditorLineColors.From(data.Tokens, _overrideScratch.Count > 0 ? _overrideScratch : null);
    }

    internal bool HasBracketColorOverrideForTesting(int viewLineNumber)
    {
        if (_editor.ViewModel is not { } vm || _bracketColorBase < 0 || !_editor.BracketPairColorizationEnabled) return false;
        var line = Math.Clamp(viewLineNumber, 1, Math.Max(1, vm.GetLineCount()));
        var data = vm.GetViewLineRenderingData(line);
        for (var i = 0; i < data.InlineDecorations.Count; i++)
        {
            var cls = data.InlineDecorations[i].InlineClassName;
            if (string.IsNullOrEmpty(cls)) continue;
            if (cls == ColorProvider.UnexpectedClosingBracketClassName
                || cls.StartsWith(ColorProvider.LevelClassNamePrefix, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private void DrawUnicodeWarnings(DrawingContext dc, EditorViewModel vm, CodeEditorShapedLine shaped,
        int line, double scrollLeft, double y, double height, CodeEditorDecorationStyle style, Color warning)
    {
        var (start, end) = shaped.VisibleOffsets(scrollLeft, scrollLeft + _contentWidth);
        if (start >= end) return;

        // Scan model text, not injected hints or the indentation of a wrapped view line.
        var converter = vm.CoordinatesConverter;
        var from = converter.ConvertViewPositionToModelPosition(new TextPosition(line, start + 1));
        var to = converter.ConvertViewPositionToModelPosition(new TextPosition(line, end + 1));
        var source = _editor.Model.GetLineSource(from.LineNumber);
        int limit = Math.Min(source.Length, to.Column - 1);
        var stroke = new Stroke((float)Math.Max(1, style.BorderThickness));
        for (int offset = from.Column - 1; offset < limit;)
        {
            int index = UnicodeHighlighterController.NextWarning(source, offset, limit);
            if (index < 0) break;
            offset = index + 1;
            var range = converter.ConvertModelRangeToViewRange(
                new EditorTextRange(from.LineNumber, index + 1, from.LineNumber, index + 2));
            if (range.StartLineNumber != line) continue;
            double x = shaped.GetX(range.StartColumn);
            double width = shaped.GetX(range.EndLineNumber == line ? range.EndColumn : vm.GetLineMaxColumn(line)) - x;
            if (width <= 0) width = style.CollapsedWidth;
            if (x + width < scrollLeft || x > scrollLeft + _contentWidth) continue;
            dc.StrokeRect(new Rect((float)(_gutterWidth + x - scrollLeft), (float)y, (float)width, (float)height), warning, stroke);
        }
    }

    // ---- 5 Independent Layer Render Callbacks ----

    public void RenderBackground(DrawingSurfacePaintContext paint)
    {
        using var paintScope = EnterPaint();
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;
        dc.FillRect(new Rect(0, 0, size.Width, size.Height), _palette.Background);
        if (_editor.ViewModel is not { } vm) return;

        if (paint.Scale > 0f) _lastPaintScale = paint.Scale;
        var vp = vm.ViewLayout.GetLinesViewportData();
        var visibleRange = VisibleRangeOf(vm, vp);
        var scrollTop = GetVisualScrollTop(vm);
        var scrollLeft = GetVisualScrollLeft(vm);
        var primaryViewLine = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(vm.GetPosition()).LineNumber;

        dc.Save();
        dc.ClipRect(new Rect((float)_gutterWidth, 0, (float)_contentWidth, size.Height));
        try
        {
            // 1. Current line highlight
            if (primaryViewLine >= vp.StartLineNumber && primaryViewLine <= vp.EndLineNumber)
            {
                var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(primaryViewLine) - scrollTop;
                var h = vm.ViewLayout.GetLineHeightForLineNumber(primaryViewLine);
                dc.FillRect(new Rect((float)_gutterWidth, (float)y, (float)_contentWidth, (float)h), _palette.CurrentLineBackground);
                if (_palette.CurrentLineBorder.A > 0)
                {
                    dc.FillRect(new Rect((float)_gutterWidth, (float)y, (float)_contentWidth, 1f), _palette.CurrentLineBorder);
                    dc.FillRect(new Rect((float)_gutterWidth, (float)(y + Math.Max(0, h - 1)), (float)_contentWidth, 1f), _palette.CurrentLineBorder);
                }
            }

            // 1b. Per-view debug execution frame highlight (top & secondary stack frames)
            _editor.RenderDebugFrameHighlight(dc, vm, vp, scrollTop, _gutterWidth, _contentWidth);

            // 2. Whole-line & range background decorations (find, word highlight, bracket match, diff lines, fold bg)
            var decorations = vm.GetDecorationsInViewport(visibleRange);
            for (var i = 0; i < decorations.Count; i++)
            {
                var d = decorations[i];
                var opts = d.Options;
                var styles = _editor.DecorationStyles.GetAll(opts.ClassName);
                if (styles.Count == 0 && !string.IsNullOrEmpty(opts.InlineClassName))
                {
                    styles = _editor.DecorationStyles.GetAll(opts.InlineClassName);
                }
                if (styles.Count == 0) continue;

                var r = d.Range;
                var firstLine = Math.Max(vp.StartLineNumber, r.StartLineNumber);
                var lastLine = Math.Min(vp.EndLineNumber, r.EndLineNumber);

                for (var sIdx = 0; sIdx < styles.Count; sIdx++)
                {
                    var st = styles[sIdx];
                    var bg = st.Background.Resolve(_palette) ?? st.InlineBackground.Resolve(_palette);
                    var border = st.Border.Resolve(_palette);
                    if (bg is null && border is null) continue;

                    for (var line = firstLine; line <= lastLine; line++)
                    {
                        var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop;
                        var h = vm.ViewLayout.GetLineHeightForLineNumber(line);
                        if (opts.ClassName == UnicodeHighlighterController.SegmentedClass && border is { } warning)
                        {
                            DrawUnicodeWarnings(dc, vm, GetShapedLine(line, visibleRange), line, scrollLeft, y, h, st, warning);
                            continue;
                        }
                        Rect rect;
                        if (opts.IsWholeLine)
                        {
                            rect = new Rect((float)_gutterWidth, (float)y, (float)_contentWidth, (float)h);
                        }
                        else
                        {
                            var shaped = GetShapedLine(line, visibleRange);
                            var sCol = line == r.StartLineNumber ? r.StartColumn : 1;
                            var eCol = line == r.EndLineNumber ? r.EndColumn : vm.GetLineMaxColumn(line);
                            var x1 = _gutterWidth + shaped.GetX(sCol) - scrollLeft;
                            var x2 = _gutterWidth + shaped.GetX(eCol) - scrollLeft;
                            if (x2 <= x1 && st.CollapsedWidth > 0) x2 = x1 + st.CollapsedWidth;
                            if (x2 <= x1) continue;
                            rect = new Rect((float)x1, (float)y, (float)(x2 - x1), (float)h);
                        }

                        if (bg is { } fill)
                        {
                            if (st.InlineCornerRadius > 0)
                                dc.FillRoundRect(new RoundRect(rect, (float)st.InlineCornerRadius), fill);
                            else
                                dc.FillRect(rect, fill);
                        }
                        if (border is { } stroke)
                        {
                            dc.StrokeRect(rect, stroke, new Stroke((float)Math.Max(1, st.BorderThickness)));
                        }
                    }
                }
            }

            // 2b. Injected-text background pills (inlay hints, etc.) with exact shaped widths
            if (_editor.Model.HasInjectedText)
            {
                for (var line = vp.StartLineNumber; line <= vp.EndLineNumber; line++)
                {
                    var lineData = vm.GetViewportViewLineRenderingData(visibleRange, line);
                    var inlineDecs = lineData.InlineDecorations;
                    if (inlineDecs.Count == 0) continue;

                    CodeEditorShapedLine? shaped = null;
                    double? lineY = null;
                    double lineH = 0;

                    for (var i = 0; i < inlineDecs.Count; i++)
                    {
                        var dec = inlineDecs[i];
                        var cls = dec.InlineClassName;
                        if (string.IsNullOrEmpty(cls)) continue;

                        var r = dec.Range;
                        var sCol = r.StartLineNumber < line ? 1 : r.StartColumn;
                        var eCol = r.EndLineNumber > line ? lineData.MaxColumn : r.EndColumn;
                        if (eCol <= sCol) continue;

                        if (vm.GetInjectedTextAt(new TextPosition(line, sCol)) is null)
                            continue;

                        var styles = _editor.DecorationStyles.GetAll(cls);
                        if (styles.Count == 0) continue;

                        for (var sIdx = 0; sIdx < styles.Count; sIdx++)
                        {
                            var st = styles[sIdx];
                            var bg = st.Background.Resolve(_palette) ?? st.InlineBackground.Resolve(_palette);
                            var border = st.Border.Resolve(_palette);
                            if (bg is null && border is null) continue;

                            shaped ??= GetShapedLine(line, visibleRange);
                            if (lineY is null)
                            {
                                lineY = vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop;
                                lineH = vm.ViewLayout.GetLineHeightForLineNumber(line);
                            }

                            var x1 = _gutterWidth + shaped.GetX(sCol) - scrollLeft;
                            var x2 = _gutterWidth + shaped.GetX(eCol) - scrollLeft;
                            if (x2 <= x1 && st.CollapsedWidth > 0) x2 = x1 + st.CollapsedWidth;
                            if (x2 <= x1) continue;

                            var hPad = Math.Max(0, st.InlineHorizontalPadding);
                            var vInset = Math.Clamp(st.InlineVerticalInset, 0, Math.Max(0, lineH * 0.4));
                            var rect = new Rect(
                                (float)(x1 - hPad),
                                (float)(lineY.Value + vInset),
                                (float)(x2 - x1 + hPad * 2),
                                (float)Math.Max(2, lineH - vInset * 2));

                            if (bg is { } fill)
                            {
                                if (st.InlineCornerRadius > 0)
                                    dc.FillRoundRect(new RoundRect(rect, (float)st.InlineCornerRadius), fill);
                                else
                                    dc.FillRect(rect, fill);
                            }
                            if (border is { } stroke)
                            {
                                dc.StrokeRect(rect, stroke, new Stroke((float)Math.Max(1, st.BorderThickness)));
                            }
                        }
                    }
                }
            }

            // 3. Indent guides (cached per modelVersion + viewport range so selection/cursor movement never rescans the model)
            if (_editor.ShowIndentGuides)
            {
                var modelVersion = _editor.Model.GetVersionId();
                var tabSize = _editor.Model.GetOptions().TabSize;
                var indentStep = tabSize * _metrics.CharWidth;
                if (_indentGuidesCache is null || _indentGuideCacheVersion != modelVersion
                    || _indentGuideCacheStart != vp.StartLineNumber || _indentGuideCacheEnd != vp.EndLineNumber)
                {
                    _indentGuidesCache = vm.GetLinesIndentGuides(vp.StartLineNumber, vp.EndLineNumber);
                    _indentGuideCacheVersion = modelVersion;
                    _indentGuideCacheStart = vp.StartLineNumber;
                    _indentGuideCacheEnd = vp.EndLineNumber;
                }
                if (_activeGuideCacheVersion != modelVersion || _activeGuideCacheStart != vp.StartLineNumber
                    || _activeGuideCacheEnd != vp.EndLineNumber || _activeGuideCacheLine != primaryViewLine)
                {
                    _activeGuideCache = vm.GetActiveIndentGuide(primaryViewLine, vp.StartLineNumber, vp.EndLineNumber);
                    _activeGuideCacheVersion = modelVersion;
                    _activeGuideCacheStart = vp.StartLineNumber;
                    _activeGuideCacheEnd = vp.EndLineNumber;
                    _activeGuideCacheLine = primaryViewLine;
                }
                var guides = _indentGuidesCache;
                var active = _activeGuideCache;
                var normalRects = t_indentNormalRects ??= new List<Rect>(64);
                var activeRects = t_indentActiveRects ??= new List<Rect>(16);
                normalRects.Clear();
                activeRects.Clear();
                for (var line = vp.StartLineNumber; line <= vp.EndLineNumber; line++)
                {
                    var idx = line - vp.StartLineNumber;
                    if (idx < 0 || idx >= guides.Count) continue;
                    var level = guides[idx];
                    if (level <= 0) continue;
                    var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop;
                    var h = vm.ViewLayout.GetLineHeightForLineNumber(line);
                    var fh = (float)h;
                    if (!(fh > 0f) || !float.IsFinite(fh)) continue;
                    var fy = (float)y;
                    if (!float.IsFinite(fy)) continue;
                    for (var g = 1; g <= level; g++)
                    {
                        var x = _gutterWidth + (g - 1) * indentStep - scrollLeft + 0.5;
                        if (x < _gutterWidth || x > _gutterWidth + _contentWidth) continue;
                        var fx = (float)x;
                        if (!float.IsFinite(fx)) continue;
                        var isActive = active.Indent == g && line >= active.StartLineNumber && line <= active.EndLineNumber;
                        var rect = new Rect(fx, fy, 1f, fh);
                        if (isActive) activeRects.Add(rect);
                        else normalRects.Add(rect);
                    }
                }
                if (normalRects.Count > 0) dc.FillRects(CollectionsMarshal.AsSpan(normalRects), _palette.IndentGuide);
                if (activeRects.Count > 0) dc.FillRects(CollectionsMarshal.AsSpan(activeRects), _palette.ActiveIndentGuide);
            }

            // 4. Custom ViewZone backgrounds/draw callbacks
            if (_viewZones.Count > 0)
            {
                foreach (var ws in vm.ViewLayout.GetWhitespaceViewportData())
                {
                    if (_viewZones.TryGetValue(ws.Id, out var zone) && zone.Draw is not null)
                    {
                        var y = ws.VerticalOffset - scrollTop;
                        var rect = new Rect((float)_gutterWidth, (float)y, (float)_contentWidth, (float)ws.Height);
                        zone.Draw(dc, rect, _palette);
                    }
                }
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderSelection(DrawingSurfacePaintContext paint)
    {
        using var paintScope = EnterPaint();
        if (_editor.ViewModel is not { } vm) return;
        var selections = vm.GetSelections();
        var hasSelection = false;
        for (var i = 0; i < selections.Count; i++)
        {
            if (!selections[i].IsEmpty) { hasSelection = true; break; }
        }
        if (!hasSelection) return;

        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;
        var vp = vm.ViewLayout.GetLinesViewportData();
        var visibleRange = VisibleRangeOf(vm, vp);
        var scrollTop = GetVisualScrollTop(vm);
        var scrollLeft = GetVisualScrollLeft(vm);
        var selColor = _focused ? _palette.SelectionBackground : _palette.InactiveSelectionBackground;
        var activeFindMatch = !_focused ? _editor.GetActiveFindMatchRange() : null;

        dc.Save();
        dc.ClipRect(new Rect((float)_gutterWidth, 0, (float)_contentWidth, size.Height));
        try
        {
            var selRects = t_selectionRects ??= new List<Rect>(32);
            selRects.Clear();
            for (var s = 0; s < selections.Count; s++)
            {
                var sel = selections[s];
                if (sel.IsEmpty) continue;
                if (activeFindMatch is { } findRange && sel.Range == findRange) continue;
                var viewRange = vm.CoordinatesConverter.ConvertModelRangeToViewRange(sel.Range);
                var firstLine = Math.Max(vp.StartLineNumber, viewRange.StartLineNumber);
                var lastLine = Math.Min(vp.EndLineNumber, viewRange.EndLineNumber);
                for (var line = firstLine; line <= lastLine; line++)
                {
                    var shaped = GetShapedLine(line, visibleRange);
                    var sCol = line == viewRange.StartLineNumber ? viewRange.StartColumn : 1;
                    var eCol = line == viewRange.EndLineNumber ? viewRange.EndColumn : vm.GetLineMaxColumn(line);
                    var x1 = _gutterWidth + shaped.GetX(sCol) - scrollLeft;
                    var x2 = _gutterWidth + shaped.GetX(eCol) - scrollLeft;
                    if (line < viewRange.EndLineNumber) x2 += _metrics.CharWidth * 0.7;
                    if (x2 <= x1) continue;
                    var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop;
                    var h = vm.ViewLayout.GetLineHeightForLineNumber(line);
                    var rect = new Rect((float)x1, (float)y, (float)(x2 - x1), (float)h);
                    if (!rect.IsEmpty && rect.IsFinite) selRects.Add(rect);
                }
            }
            if (selRects.Count > 0) dc.FillRoundRects(CollectionsMarshal.AsSpan(selRects), 2f, selColor);
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderText(DrawingSurfacePaintContext paint)
    {
        using var paintScope = EnterPaint();
        if (_metrics.IsPlaceholder)
        {
            UpdateFont(paint.TextEngine);
        }
        if (_editor.ViewModel is not { } vm) return;
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;

        if (paint.Scale > 0f) _lastPaintScale = paint.Scale;
        var vp = vm.ViewLayout.GetLinesViewportData();
        var rawScrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var scrollTop = GetVisualScrollTop(vm);
        var scrollLeft = GetVisualScrollLeft(vm);
        var startLine = scrollTop < rawScrollTop ? Math.Max(1, vp.StartLineNumber - 1) : vp.StartLineNumber;
        var endLine = scrollTop > rawScrollTop ? Math.Min(vm.GetLineCount(), vp.EndLineNumber + 1) : vp.EndLineNumber;
        var visibleRange = startLine == vp.StartLineNumber && endLine == vp.EndLineNumber
            ? VisibleRangeOf(vm, vp)
            : new EditorTextRange(startLine, 1, endLine, vm.GetLineMaxColumn(endLine));
        var visibleRight = scrollLeft + _contentWidth;

        // Tell model which lines are visible so background tokenization prioritizes them
        vm.SetViewport(vp.StartLineNumber, vp.EndLineNumber, (vp.StartLineNumber + vp.EndLineNumber) / 2);

        dc.Save();
        dc.ClipRect(new Rect((float)_gutterWidth, 0, (float)_contentWidth, size.Height));
        try
        {
            for (var line = startLine; line <= endLine; line++)
            {
                var shaped = GetShapedLine(line, visibleRange);
                var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop;
                shaped.Draw(dc, _palette.Foreground, _gutterWidth - scrollLeft, y, scrollLeft, visibleRight);
            }

            // Inline ghost text (for InlineCompletions)
            if (_ghostTexts.Count > 0)
            {
                for (var i = 0; i < _ghostTexts.Count; i++)
                {
                    var gt = _ghostTexts[i];
                    var vPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(gt.Position);
                    if (vPos.LineNumber < vp.StartLineNumber || vPos.LineNumber > vp.EndLineNumber) continue;
                    var x = GetX(vPos.LineNumber, vPos.Column);
                    var y = GetY(vPos.LineNumber);
                    var firstLine = gt.Text.Split('\n')[0];
                    DrawSimpleMonoText(dc, firstLine, x, y, _palette.Muted, italic: true);
                }
            }

            // After-content decoration pills (e.g., folding "..." placeholder & inlay hints)
            var decorations = vm.GetDecorationsInViewport(visibleRange);
            for (var i = 0; i < decorations.Count; i++)
            {
                var d = decorations[i];
                if (string.IsNullOrEmpty(d.Options.AfterContentClassName)) continue;
                var afterStyles = _editor.DecorationStyles.GetAll(d.Options.AfterContentClassName);
                for (var s = 0; s < afterStyles.Count; s++)
                {
                    var st = afterStyles[s];
                    if (string.IsNullOrEmpty(st.ContentText)) continue;
                    var line = d.Range.EndLineNumber;
                    if (line < vp.StartLineNumber || line > vp.EndLineNumber) continue;
                    var x = GetX(line, d.Range.EndColumn) + st.ContentMarginEm * _metrics.FontSize;
                    var y = GetY(line);
                    var textW = MeasureSimpleMonoTextWidth(st.ContentText) + 6;
                    if (st.Background.Resolve(_palette) is { } pillBg)
                    {
                        dc.FillRoundRect(new RoundRect(new Rect((float)x - 3, (float)y + 2, (float)textW, (float)_metrics.LineHeight - 4), 3f), pillBg);
                    }
                    DrawSimpleMonoText(dc, st.ContentText, x, y, st.Foreground.Resolve(_palette) ?? _palette.InlayHintForeground);
                }
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderDecorations(DrawingSurfacePaintContext paint)
    {
        using var paintScope = EnterPaint();
        if (_editor.ViewModel is not { } vm) return;
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;

        var vp = vm.ViewLayout.GetLinesViewportData();
        var visibleRange = VisibleRangeOf(vm, vp);
        var scrollTop = GetVisualScrollTop(vm);
        var scrollLeft = GetVisualScrollLeft(vm);
        var decorations = vm.GetDecorationsInViewport(visibleRange);
        var whitespaceMode = _editor.RenderWhitespace;
        var drawWhitespace = !string.Equals(whitespaceMode, "none", StringComparison.Ordinal)
            && (!string.Equals(whitespaceMode, "selection", StringComparison.Ordinal) || HasNonEmptySelection(vm));
        if (decorations.Count == 0 && !drawWhitespace) return;

        dc.Save();
        dc.ClipRect(new Rect((float)_gutterWidth, 0, (float)_contentWidth, size.Height));
        try
        {
            if (drawWhitespace)
            {
                DrawWhitespaceIndicators(dc, vm, vp, visibleRange, scrollTop, scrollLeft, whitespaceMode);
            }

            for (var i = 0; i < decorations.Count; i++)
            {
                var d = decorations[i];
                var styles = _editor.DecorationStyles.GetAll(d.Options.ClassName);
                if (styles.Count == 0) styles = _editor.DecorationStyles.GetAll(d.Options.InlineClassName);
                if (styles.Count == 0) continue;

                var r = d.Range;
                var firstLine = Math.Max(vp.StartLineNumber, r.StartLineNumber);
                var lastLine = Math.Min(vp.EndLineNumber, r.EndLineNumber);

                for (var sIdx = 0; sIdx < styles.Count; sIdx++)
                {
                    var st = styles[sIdx];

                    // Color decorator swatch square
                    if (st.InlineBoxSize > 0 && st.Background.Resolve(_palette) is { } swatchColor)
                    {
                        var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(firstLine) - scrollTop;
                        var h = vm.ViewLayout.GetLineHeightForLineNumber(firstLine);
                        var box = (float)(h * st.InlineBoxSize);
                        var x = (float)GetX(firstLine, r.StartColumn) - box - 3f;
                        var rect = new Rect(MathF.Max((float)_gutterWidth, x), (float)(y + (h - box) * 0.5), box, box);
                        dc.FillRect(rect, swatchColor);
                        dc.StrokeRect(rect, st.Border.Resolve(_palette) ?? _palette.ColorDecoratorBorder, new Stroke(1f));
                    }

                    // Highlight border above selection/text for active find match so selection never hides it.
                    if (string.Equals(d.Options.ClassName, "arc-find-match-current", StringComparison.Ordinal)
                        && !d.Options.IsWholeLine
                        && st.Border.Resolve(_palette) is { } matchBorder)
                    {
                        var borderStroke = new Stroke((float)Math.Max(1, st.BorderThickness));
                        for (var line = firstLine; line <= lastLine; line++)
                        {
                            var shaped = GetShapedLine(line, visibleRange);
                            var sCol = line == r.StartLineNumber ? r.StartColumn : 1;
                            var eCol = line == r.EndLineNumber ? r.EndColumn : vm.GetLineMaxColumn(line);
                            var x1 = (float)(_gutterWidth + shaped.GetX(sCol) - scrollLeft);
                            var x2 = (float)(_gutterWidth + shaped.GetX(eCol) - scrollLeft);
                            if (x2 <= x1) continue;
                            var y = (float)(vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop);
                            var h = (float)vm.ViewLayout.GetLineHeightForLineNumber(line);
                            dc.StrokeRect(new Rect(x1, y, x2 - x1, h), matchBorder, borderStroke);
                        }
                    }

                    if (st.Underline == DecorationUnderlineKind.None) continue;
                    var color = st.UnderlineBrush.Resolve(_palette) ?? _palette.Error;

                    for (var line = firstLine; line <= lastLine; line++)
                    {
                        var shaped = GetShapedLine(line, visibleRange);
                        var sCol = line == r.StartLineNumber ? r.StartColumn : 1;
                        var eCol = line == r.EndLineNumber ? r.EndColumn : vm.GetLineMaxColumn(line);
                        var x1 = (float)(_gutterWidth + shaped.GetX(sCol) - scrollLeft);
                        var x2 = (float)(_gutterWidth + shaped.GetX(eCol) - scrollLeft);
                        if (x2 <= x1 + 2) x2 = x1 + (float)_metrics.CharWidth;
                        var y = (float)(vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop + _metrics.LineHeight - 2.5);

                        switch (st.Underline)
                        {
                            case DecorationUnderlineKind.Squiggly:
                                DrawSquiggly(dc, x1, x2, y, color);
                                break;
                            case DecorationUnderlineKind.Dotted:
                            {
                                Span<Rect> dots = stackalloc Rect[4];
                                int count = 0;
                                float limit = MathF.Min(x2, x1 + 14f);
                                for (var dx = x1; dx < limit && count < dots.Length; dx += 4f)
                                {
                                    dots[count++] = new Rect(dx, y - 1f, 2f, 2f);
                                }
                                if (count > 0) dc.FillRects(dots[..count], color);
                                break;
                            }
                            case DecorationUnderlineKind.Dashed:
                            {
                                DrawDashedUnderline(dc, x1, x2, y, color);
                                break;
                            }
                            default:
                                dc.FillRect(new Rect(x1, y, x2 - x1, 1f), color);
                                break;
                        }
                    }
                }
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderCursors(DrawingSurfacePaintContext paint)
    {
        using var paintScope = EnterPaint();
        if (_editor.ViewModel is not { } vm) return;
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;

        var vp = vm.ViewLayout.GetLinesViewportData();
        var selections = vm.GetSelections();

        dc.Save();
        dc.ClipRect(new Rect((float)_gutterWidth, 0, (float)_contentWidth, size.Height));
        try
        {
            double preeditCaretOffset = 0;
            // Active IME Preedit box at primary cursor
            if (_textInputClient.IsComposing && selections.Count > 0)
            {
                var pre = _textInputClient.PreeditText;
                preeditCaretOffset = MeasurePreeditAdvance(pre, _textInputClient.PreeditSelection.End);
                var pPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(selections[0].Position);
                if (pPos.LineNumber >= vp.StartLineNumber && pPos.LineNumber <= vp.EndLineNumber)
                {
                    var px = GetX(pPos.LineNumber, pPos.Column);
                    var py = GetY(pPos.LineNumber);
                    var preW = Math.Max(MeasurePreeditAdvance(pre, pre.Length), _metrics.CharWidth);
                    var bgRect = new Rect((float)px, (float)py, (float)preW, (float)_metrics.LineHeight);
                    dc.FillRect(bgRect, _palette.Background);
                    if (_textInputClient.PreeditSelection.Start != _textInputClient.PreeditSelection.End)
                    {
                        var selStart = Math.Min(_textInputClient.PreeditSelection.Start, _textInputClient.PreeditSelection.End);
                        var selEnd = Math.Max(_textInputClient.PreeditSelection.Start, _textInputClient.PreeditSelection.End);
                        var sx = px + MeasurePreeditAdvance(pre, selStart);
                        var ex = px + MeasurePreeditAdvance(pre, selEnd);
                        if (ex > sx)
                        {
                            dc.FillRect(new Rect((float)sx, (float)py, (float)(ex - sx), (float)_metrics.LineHeight), _palette.SelectionBackground);
                        }
                    }
                    DrawSimpleMonoText(dc, pre, px, py, _palette.Foreground);
                    dc.FillRect(new Rect((float)px, (float)(py + _metrics.LineHeight - 2), (float)preW, 1.5f), _palette.CursorColor);
                }
            }

            if (!_focused || _cursorOpacity <= 0.005f || _cursorHeightScale <= 0.005f) return;

            var cursorStyle = _editor.CursorStyle;
            var charW = (float)Math.Max(4, _metrics.CharWidth);
            var scrollLeft = GetVisualScrollLeft(vm);
            var scrollTop = GetVisualScrollTop(vm);
            var cursorColor = _cursorOpacity < 0.999f
                ? CodeEditorPalette.WithAlpha(_palette.CursorColor, _palette.CursorColor.A * _cursorOpacity)
                : _palette.CursorColor;
            var blockColor = CodeEditorPalette.WithAlpha(_palette.CursorColor, 0.72f * _cursorOpacity);
            for (var i = 0; i < selections.Count; i++)
            {
                var viewPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(selections[i].Position);
                float x;
                float y;
                var h = (float)vm.ViewLayout.GetLineHeightForLineNumber(viewPos.LineNumber);
                if (_caretAnimating && i < _caretRenderedPositions.Count)
                {
                    x = (float)(_gutterWidth + _caretRenderedPositions[i].X - scrollLeft);
                    y = (float)(_caretRenderedPositions[i].Y - scrollTop);
                    if (y + h < 0 || y > size.Height) continue;
                }
                else
                {
                    if (viewPos.LineNumber < vp.StartLineNumber || viewPos.LineNumber > vp.EndLineNumber) continue;
                    x = (float)GetX(viewPos.LineNumber, viewPos.Column);
                    y = (float)GetY(viewPos.LineNumber);
                }

                if (i == 0 && preeditCaretOffset > 0)
                {
                    x += (float)preeditCaretOffset;
                }

                var scaledH = MathF.Max(1f, h * _cursorHeightScale);
                var cy = y + (h - scaledH) * 0.5f;
                switch (cursorStyle)
                {
                    case "line-thin":
                        dc.FillRect(new Rect(x, cy + MathF.Min(1f, scaledH * 0.1f), 1f, MathF.Max(1f, scaledH - 2f * _cursorHeightScale)), cursorColor);
                        break;
                    case "block":
                        dc.FillRect(new Rect(x, cy, charW, scaledH), blockColor);
                        break;
                    case "block-outline":
                        dc.StrokeRect(new Rect(x + 0.5f, cy + 0.5f, MathF.Max(2f, charW - 1f), MathF.Max(1f, scaledH - 1f)), cursorColor, new Stroke(1f));
                        break;
                    case "underline":
                        var uThick = MathF.Max(1f, 2.5f * _cursorHeightScale);
                        dc.FillRect(new Rect(x, y + MathF.Max(0f, h - uThick), charW, uThick), cursorColor);
                        break;
                    case "underline-thin":
                        var utThick = MathF.Max(1f, 1.5f * _cursorHeightScale);
                        dc.FillRect(new Rect(x, y + MathF.Max(0f, h - utThick), charW, utThick), cursorColor);
                        break;
                    default:
                        dc.FillRect(new Rect(x, cy + MathF.Min(1f, scaledH * 0.1f), 2f, MathF.Max(1f, scaledH - 2f * _cursorHeightScale)), cursorColor);
                        break;
                }
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderGutter(DrawingSurfacePaintContext paint)
    {
        using var paintScope = EnterPaint();
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;
        dc.FillRect(new Rect(0, 0, (float)_gutterWidth, size.Height), _palette.GutterBackground);
        if (_palette.GutterBorder.A > 0)
        {
            dc.FillRect(new Rect((float)_gutterWidth - 1f, 0, 1f, size.Height), _palette.GutterBorder);
        }

        if (_editor.ViewModel is not { } vm) return;

        if (paint.Scale > 0f) _lastPaintScale = paint.Scale;
        var vp = vm.ViewLayout.GetLinesViewportData();
        var rawScrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var scrollTop = GetVisualScrollTop(vm);
        var startLine = scrollTop < rawScrollTop ? Math.Max(1, vp.StartLineNumber - 1) : vp.StartLineNumber;
        var endLine = scrollTop > rawScrollTop ? Math.Min(vm.GetLineCount(), vp.EndLineNumber + 1) : vp.EndLineNumber;
        var primaryModelLine = vm.GetPosition().LineNumber;

        double beforeWidth = 0;
        double afterWidth = 0;
        foreach (var col in _editor.Gutter.Columns)
        {
            if (col.IsBeforeLineNumbers) beforeWidth += col.EffectiveWidth;
            else afterWidth += col.EffectiveWidth;
        }
        var lineNumRight = _gutterWidth - GutterPaddingRight - afterWidth;
        var lastModelLine = startLine > 1
            ? vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(startLine - 1, 1)).LineNumber
            : -1;

        for (var line = startLine; line <= endLine; line++)
        {
            var modelPos = vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(line, 1));
            var isFirst = modelPos.LineNumber != lastModelLine;
            lastModelLine = modelPos.LineNumber;

            var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop;
            var h = vm.ViewLayout.GetLineHeightForLineNumber(line);
            var hasCursor = modelPos.LineNumber == primaryModelLine;

            // Line number (cached GlyphRun fast path — zero allocations per frame)
            if (_editor.ShowLineNumbers && isFirst)
            {
                var displayNum = ComputeDisplayedLineNumber(modelPos.LineNumber, primaryModelLine);
                var digits = CountDigits(displayNum);
                var numW = digits * _metrics.CharWidth;
                var numColor = hasCursor ? _palette.ActiveLineNumber : _palette.LineNumber;
                DrawLineNumber(dc, displayNum, lineNumRight - numW, y, numColor);
            }

            // Custom gutter columns (glyph margin, lines decorations, folding chevrons, diff bars)
            var beforeX = GutterLeadingPadding;
            var afterX = lineNumRight + 4;
            foreach (var col in _editor.Gutter.Columns)
            {
                var w = col.EffectiveWidth;
                if (w <= 0) continue;
                var x = col.IsBeforeLineNumbers ? beforeX : afterX;
                if (col.IsBeforeLineNumbers) beforeX += w;
                else afterX += w;
                var bounds = new Rect((float)x, (float)y, (float)w, (float)h);
                col.Draw?.Invoke(dc, new CodeEditorGutterLine(line, modelPos.LineNumber, isFirst, bounds, hasCursor));
            }
        }
    }

    internal void ResetMinimap()
    {
        _minimapCacheVersion = -1;
        _minimapSegmentCache.Clear();
        _minimapContentDisplayList = null;
    }

    internal void InvalidateMinimapForTokenRanges(IReadOnlyList<ModelTokensChangedRange> ranges)
    {
        _minimapContentDisplayList = null;
        if (_minimapSegmentCache.Count == 0 || ranges.Count == 0) return;
        if (!MinimapUsesProjection && _editor.ViewModel is { } vm && vm.GetLineCount() == _editor.Model.GetLineCount())
        {
            for (var i = 0; i < ranges.Count; i++)
            {
                var r = ranges[i];
                if (r.ToLineNumber - r.FromLineNumber >= _minimapSegmentCache.Count)
                {
                    _minimapSegmentCache.Clear();
                    return;
                }
                for (var ln = r.FromLineNumber; ln <= r.ToLineNumber; ln++)
                {
                    _minimapSegmentCache.Remove(ln);
                }
            }
            return;
        }
        ResetMinimap();
    }

    internal bool MinimapUsesProjection => _minimapProjected || _editor.WordWrap || _editor.Model.HasInjectedText;

    internal IReadOnlyList<MinimapLineSegment> GetMinimapLineSegmentsForTesting(int viewLine)
    {
        if (_editor.ViewModel is not { } vm || _editor.Model.IsDisposed()) return [];
        var lineCount = vm.GetLineCount();
        if (viewLine < 1 || viewLine > lineCount) return [];

        var scale = Math.Clamp(_editor.MinimapScale, 1, 3);
        var maxColumnCap = Math.Clamp(_editor.MinimapMaxColumn, 40, 240);
        var charW = 0.9 * scale;
        var effectiveMinimapWidth = _minimapWidth > 0 ? _minimapWidth : Math.Min(160, MinimapWidthPx + (scale - 1) * 24);
        var maxCols = Math.Min(maxColumnCap, Math.Max(10, (int)((effectiveMinimapWidth - 8) / charW)));
        var projected = _editor.WordWrap || _editor.Model.HasInjectedText || lineCount != _editor.Model.GetLineCount();
        var modelLine = projected
            ? vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine, 1)).LineNumber
            : Math.Clamp(viewLine, 1, _editor.Model.GetLineCount());
        if (!_editor.Model.IsTooLargeForTokenization()
            && !_editor.Model.Tokenization.HasAccurateTokensForLine(modelLine)
            && modelLine <= MaxMinimapTokenizeLinesPerPaint)
        {
            _editor.Model.Tokenization.ForceTokenization(modelLine);
        }

        return projected
            ? MeasureProjectedMinimapSegments(vm, viewLine, maxCols)
            : MeasureModelMinimapSegments(viewLine, maxCols);
    }

    private static bool AreMinimapSegmentsEqual(MinimapLineSegment[] a, MinimapLineSegment[] b)
    {
        if (a.Length != b.Length) return false;
        for (var i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i]) return false;
        }
        return true;
    }

    private MinimapLineSegment[] BuildMinimapSegments(ReadOnlySpan<char> text, IViewLineTokens? tokens, int tabSize, int maxCols, bool renderCharacters)
    {
        if (text.IsEmpty || maxCols <= 0) return [];
        var tokenCount = tokens?.GetCount() ?? 0;
        var tokenIdx = 0;
        var tokenEnd = tokenCount > 0 ? tokens!.GetEndOffset(0) : int.MaxValue;
        var tokenColor = tokenCount > 0 ? ResolveTokenColor((int)tokens!.GetForeground(0)) : _palette.Foreground;

        var segments = _minimapScratchSegments;
        segments.Clear();
        var hasOpen = false;
        var segStart = 0;
        var segEnd = 0;
        var segColor = default(Color);
        var visualCol = 0;
        var pendingSingleSpace = false;

        for (var i = 0; i < text.Length && visualCol < maxCols; i++)
        {
            while (tokenIdx < tokenCount && i >= tokenEnd)
            {
                tokenIdx++;
                if (tokenIdx < tokenCount)
                {
                    tokenEnd = tokens!.GetEndOffset(tokenIdx);
                    tokenColor = ResolveTokenColor((int)tokens.GetForeground(tokenIdx));
                }
                else
                {
                    tokenEnd = int.MaxValue;
                    tokenColor = _palette.Foreground;
                }
            }

            var ch = text[i];
            if (ch == ' ')
            {
                if (!renderCharacters && hasOpen && !pendingSingleSpace)
                {
                    pendingSingleSpace = true;
                }
                else if (hasOpen)
                {
                    segments.Add(new MinimapLineSegment(segStart, segEnd, segColor));
                    hasOpen = false;
                    pendingSingleSpace = false;
                }
                visualCol++;
                continue;
            }
            if (ch == '\t')
            {
                if (hasOpen)
                {
                    segments.Add(new MinimapLineSegment(segStart, segEnd, segColor));
                    hasOpen = false;
                    pendingSingleSpace = false;
                }
                visualCol += tabSize - (visualCol % tabSize);
                continue;
            }

            if (hasOpen && segColor == tokenColor && (segEnd == visualCol || (!renderCharacters && pendingSingleSpace && segEnd + 1 == visualCol)))
            {
                segEnd = visualCol + 1;
                pendingSingleSpace = false;
            }
            else
            {
                if (hasOpen)
                {
                    segments.Add(new MinimapLineSegment(segStart, segEnd, segColor));
                }
                hasOpen = true;
                segStart = visualCol;
                segEnd = visualCol + 1;
                segColor = tokenColor;
                pendingSingleSpace = false;
            }
            visualCol++;
        }

        if (hasOpen)
        {
            segments.Add(new MinimapLineSegment(segStart, segEnd, segColor));
        }

        if (segments.Count == 0) return [];
        var result = segments.ToArray();
        segments.Clear();
        return result;
    }

    private void EvictDistantMinimapSegments(int keepStartLine, int keepEndLine)
    {
        if (_minimapSegmentCache.Count < MaxMinimapSegmentCacheEntries) return;
        var minKeep = keepStartLine - 128;
        var maxKeep = keepEndLine + 128;
        _minimapEvictScratch.Clear();
        foreach (var key in _minimapSegmentCache.Keys)
        {
            if (key < minKeep || key > maxKeep)
            {
                _minimapEvictScratch.Add(key);
            }
        }
        if (_minimapEvictScratch.Count > 0)
        {
            for (var i = 0; i < _minimapEvictScratch.Count; i++)
            {
                _minimapSegmentCache.Remove(_minimapEvictScratch[i]);
            }
            _minimapEvictScratch.Clear();
        }
        if (_minimapSegmentCache.Count >= MaxMinimapSegmentCacheEntries)
        {
            _minimapSegmentCache.Clear();
        }
    }

    private MinimapLineSegment[] MeasureModelMinimapSegments(int line, int maxCols)
    {
        var model = _editor.Model;
        var tabSize = Math.Max(1, model.GetOptions().TabSize);
        var renderCharacters = _editor.MinimapRenderCharacters;
        IViewLineTokens? tokens = !model.IsTooLargeForTokenization()
            && (model.Tokenization.HasTokens || model.Tokenization.HasSomeSemanticTokens())
            ? model.Tokenization.GetLineTokens(line)
            : null;
        if (model.GetLineLength(line) < TextModel.SegmentedLineThreshold)
        {
            return BuildMinimapSegments(model.GetLineContentSpan(line), tokens, tabSize, maxCols, renderCharacters);
        }

        var source = model.GetLineSource(line);
        var cap = Math.Min(source.Length, maxCols);
        if (cap <= 0) return [];
        Span<char> prefix = cap <= 256 ? stackalloc char[cap] : new char[cap];
        for (var i = 0; i < cap; i++) prefix[i] = source[i];
        return BuildMinimapSegments(prefix, tokens, tabSize, maxCols, renderCharacters);
    }

    private MinimapLineSegment[] MeasureProjectedMinimapSegments(EditorViewModel vm, int viewLine, int maxCols)
    {
        var data = vm.GetViewLineRenderingData(viewLine);
        return BuildMinimapSegments(data.Content.AsSpan(), data.Tokens, Math.Max(1, data.TabSize), maxCols, _editor.MinimapRenderCharacters);
    }

    // Only advance the cache when the old and new line numbers correspond
    // exactly. A missed version, folding or wrapping requires a fresh window.
    internal bool UpdateMinimapForEdit(ModelContentChangedEvent change)
    {
        if (_minimapWidth <= 0 || change.IsFlush || MinimapUsesProjection ||
            _minimapCacheVersion != change.VersionId - 1 || change.VersionId != _editor.Model.GetVersionId() ||
            _editor.ViewModel is not { } vm || vm.GetLineCount() != _minimapCacheLineCount ||
            _editor.Model.GetLineCount() != _minimapCacheLineCount)
        {
            ResetMinimap();
            return true;
        }

        bool repaint = false;
        foreach (var edit in change.Changes)
        {
            int line = edit.Range.StartLineNumber;
            if (edit.Range.EndLineNumber != line || edit.Text.AsSpan().IndexOfAny('\r', '\n') >= 0)
            {
                ResetMinimap();
                return true;
            }
            if (!_minimapSegmentCache.TryGetValue(line, out var oldSegments))
            {
                repaint = true;
                continue;
            }
            var segments = MeasureModelMinimapSegments(line, _minimapCacheMaxCols);
            if (AreMinimapSegmentsEqual(oldSegments, segments)) continue;
            _minimapSegmentCache[line] = segments;
            repaint = true;
        }
        _minimapCacheVersion = change.VersionId;
        if (repaint)
        {
            _minimapContentDisplayList = null;
        }
        else if (_minimapContentDisplayList is not null && _minimapContentVersion == change.VersionId - 1)
        {
            _minimapContentVersion = change.VersionId;
        }
        return repaint;
    }

    public void RenderMinimap(DrawingSurfacePaintContext paint)
    {
        using var paintScope = EnterPaint();
        if (_minimapWidth <= 0 || _editor.ViewModel is not { } vm) return;
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;

        var left = (float)(_viewportWidth - _overviewWidth - _minimapWidth);
        dc.FillRect(new Rect(left, 0, (float)_minimapWidth, size.Height), _palette.Background);
        if (_palette.ChromeDivider.A > 0)
        {
            dc.FillRect(new Rect(left, 0, 1f, size.Height), _palette.ChromeDivider);
        }

        var lineCount = Math.Max(1, vm.GetLineCount());
        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var scrollHeight = Math.Max(_viewportHeight, vm.ViewLayout.GetScrollHeight());

        var scale = Math.Clamp(_editor.MinimapScale, 1, 3);
        var maxColumnCap = Math.Clamp(_editor.MinimapMaxColumn, 40, 240);
        var basePxPerLine = 2.4 * scale;
        var pxPerLine = Math.Min(basePxPerLine, Math.Max(1.0, size.Height / lineCount));
        var startLine = 1;
        var maxLines = (int)Math.Ceiling(size.Height / pxPerLine);
        if (lineCount > maxLines)
        {
            var ratio = scrollTop / Math.Max(1, scrollHeight - _viewportHeight);
            startLine = Math.Clamp((int)(ratio * (lineCount - maxLines)) + 1, 1, Math.Max(1, lineCount - maxLines + 1));
        }
        var endLine = Math.Min(lineCount, startLine + maxLines);

        // Active line & selection subtle bands behind miniature syntax tokens
        var selections = vm.GetSelections();
        var primaryViewLine = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(vm.GetPosition()).LineNumber;
        if (primaryViewLine >= startLine && primaryViewLine <= endLine)
        {
            var curY = (float)((primaryViewLine - startLine) * pxPerLine);
            dc.FillRect(new Rect(left + 1f, curY, (float)_minimapWidth - 1f, MathF.Max(2f, (float)pxPerLine)),
                CodeEditorPalette.WithAlpha(_palette.Foreground, 0.08f));
        }
        var selBandColor = CodeEditorPalette.WithAlpha(_palette.SelectionBackground, 0.55f);
        for (var s = 0; s < selections.Count; s++)
        {
            var sel = selections[s];
            if (sel.IsEmpty) continue;
            var vr = vm.CoordinatesConverter.ConvertModelRangeToViewRange(sel.Range);
            var sFirst = Math.Max(startLine, vr.StartLineNumber);
            var sLast = Math.Min(endLine, vr.EndLineNumber);
            if (sFirst > sLast) continue;
            var sy = (float)((sFirst - startLine) * pxPerLine);
            var sh = MathF.Max(2f, (float)((sLast - sFirst + 1) * pxPerLine));
            dc.FillRect(new Rect(left + 1f, sy, (float)_minimapWidth - 1f, sh), selBandColor);
        }

        // Bounded lazy tokenization for visible minimap lines so syntax colors appear immediately on open
        // without blocking frame time on huge files.
        var model = _editor.Model;
        var modelLineCount = model.GetLineCount();
        bool projected = _editor.WordWrap || model.HasInjectedText || lineCount != modelLineCount;
        if (modelLineCount > 0 && !model.IsTooLargeForTokenization())
        {
            var startModelLine = projected
                ? vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(startLine, 1)).LineNumber
                : Math.Clamp(startLine, 1, modelLineCount);
            var endModelLine = projected
                ? vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(endLine, 1)).LineNumber
                : Math.Clamp(endLine, 1, modelLineCount);
            var targetTokenLine = Math.Min(endModelLine, startModelLine + MaxMinimapTokenizeLinesPerPaint - 1);
            if (!model.Tokenization.HasAccurateTokensForLine(targetTokenLine)
                && (targetTokenLine <= MaxMinimapTokenizeLinesPerPaint
                    || model.Tokenization.HasAccurateTokensForLine(Math.Max(1, targetTokenLine - MaxMinimapTokenizeLinesPerPaint))))
            {
                model.Tokenization.ForceTokenization(targetTokenLine);
                _minimapContentDisplayList = null;
            }
        }

        // Sampled per-token syntax-highlighted miniature segments (sparse per-version cache — O(visible lines))
        var charW = 0.9f * scale;
        var maxCols = Math.Min(maxColumnCap, Math.Max(10, (int)((_minimapWidth - 8) / charW)));
        var ver = model.GetVersionId();
        var renderCharacters = _editor.MinimapRenderCharacters;
        if (_minimapCacheVersion != ver
            || _minimapCacheLineCount != lineCount
            || _minimapCacheMaxCols != maxCols
            || _minimapCacheThemeRevision != _minimapThemeRevision
            || _minimapCacheRenderCharacters != renderCharacters
            || _minimapProjected != projected)
        {
            _minimapSegmentCache.Clear();
            _minimapContentDisplayList = null;
            _minimapProjected = projected;
            _minimapCacheVersion = ver;
            _minimapCacheLineCount = lineCount;
            _minimapCacheMaxCols = maxCols;
            _minimapCacheThemeRevision = _minimapThemeRevision;
            _minimapCacheRenderCharacters = renderCharacters;
        }

        EnsureMarkersCached();
        var minimapWidthF = (float)_minimapWidth;
        var cachedContent = _minimapContentDisplayList;
        if (cachedContent is null
            || _minimapContentVersion != ver
            || _minimapContentLineCount != lineCount
            || _minimapContentStartLine != startLine
            || _minimapContentEndLine != endLine
            || _minimapContentMaxCols != maxCols
            || _minimapContentThemeRevision != _minimapThemeRevision
            || _minimapContentMarkersRevision != _markersRevision
            || _minimapContentScale != scale
            || _minimapContentRenderCharacters != renderCharacters
            || _minimapContentProjected != projected
            || _minimapContentLeft != left
            || _minimapContentWidth != minimapWidthF
            || _minimapContentHeight != size.Height)
        {
            using var mmDc = new DrawingContext();
            var tokenAlpha = renderCharacters ? 0.80f : 0.64f;
            var barH = MathF.Max(1f, (float)(pxPerLine * (renderCharacters ? 0.68 : 0.78)));
            var maxRight = left + minimapWidthF - 2f;
            bool nonOverlappingRows = barH <= pxPerLine + 0.001;
            if (nonOverlappingRows)
            {
                foreach (var list in _minimapColorBatches.Values)
                {
                    list.Clear();
                    _minimapRectListPool.Add(list);
                }
                _minimapColorBatches.Clear();
            }

            for (var line = startLine; line <= endLine; line++)
            {
                if (!_minimapSegmentCache.TryGetValue(line, out var segments))
                {
                    segments = projected
                        ? MeasureProjectedMinimapSegments(vm, line, maxCols)
                        : MeasureModelMinimapSegments(line, maxCols);
                    if (_minimapSegmentCache.Count >= MaxMinimapSegmentCacheEntries)
                    {
                        EvictDistantMinimapSegments(startLine, endLine);
                    }
                    _minimapSegmentCache[line] = segments;
                }
                if (segments.Length == 0) continue;

                var y = (float)((line - startLine) * pxPerLine);
                for (var segIdx = 0; segIdx < segments.Length; segIdx++)
                {
                    var seg = segments[segIdx];
                    var bx = left + 4f + seg.StartCol * charW;
                    if (bx >= maxRight) break;
                    var bw = MathF.Max(1.4f, (seg.EndCol - seg.StartCol) * charW);
                    if (bx + bw > maxRight) bw = MathF.Max(1f, maxRight - bx);
                    var rect = new Rect(bx, y, bw, barH);
                    var color = CodeEditorPalette.WithAlpha(seg.Color, tokenAlpha);
                    if (nonOverlappingRows)
                    {
                        if (!_minimapColorBatches.TryGetValue(color, out var list))
                        {
                            if (_minimapRectListPool.Count > 0)
                            {
                                int last = _minimapRectListPool.Count - 1;
                                list = _minimapRectListPool[last];
                                _minimapRectListPool.RemoveAt(last);
                            }
                            else
                            {
                                list = new List<Rect>(64);
                            }
                            _minimapColorBatches[color] = list;
                        }
                        list.Add(rect);
                    }
                    else
                    {
                        mmDc.FillRect(rect, color);
                    }
                }
            }

            if (nonOverlappingRows)
            {
                foreach (var (color, list) in _minimapColorBatches)
                {
                    if (list.Count > 0)
                    {
                        mmDc.FillRects(CollectionsMarshal.AsSpan(list), color);
                    }
                }
            }

            // Diagnostic marker indicator bands on the minimap
            for (var i = 0; i < _cachedMarkers.Count; i++)
            {
                var marker = _cachedMarkers[i];
                if (marker.Severity is not (MarkerSeverity.Error or MarkerSeverity.Warning)) continue;
                var mLine = Math.Clamp(marker.StartLineNumber, 1, Math.Max(1, modelLineCount));
                var viewLine = projected
                    ? vm.CoordinatesConverter.ConvertModelPositionToViewPosition(new TextPosition(mLine, 1)).LineNumber
                    : mLine;
                if (viewLine < startLine || viewLine > endLine) continue;
                var my = (float)((viewLine - startLine) * pxPerLine);
                var bandColor = marker.Severity == MarkerSeverity.Error
                    ? CodeEditorPalette.WithAlpha(_palette.Error, 0.72f)
                    : CodeEditorPalette.WithAlpha(_palette.Warning, 0.68f);
                mmDc.FillRect(new Rect(left + 1f, my, minimapWidthF - 1f, MathF.Max(2f, (float)pxPerLine)), bandColor);
            }

            cachedContent = mmDc.Finish();
            _minimapContentDisplayList = cachedContent;
            _minimapContentVersion = ver;
            _minimapContentLineCount = lineCount;
            _minimapContentStartLine = startLine;
            _minimapContentEndLine = endLine;
            _minimapContentMaxCols = maxCols;
            _minimapContentThemeRevision = _minimapThemeRevision;
            _minimapContentMarkersRevision = _markersRevision;
            _minimapContentScale = scale;
            _minimapContentRenderCharacters = renderCharacters;
            _minimapContentProjected = projected;
            _minimapContentLeft = left;
            _minimapContentWidth = minimapWidthF;
            _minimapContentHeight = size.Height;
        }

        dc.DrawDisplayList(cachedContent);

        // Translucent viewport slider overlay honoring MinimapShowSlider ("always" | "mouseover")
        var showAlways = !string.Equals(_editor.MinimapShowSlider, "mouseover", StringComparison.OrdinalIgnoreCase);
        if (showAlways || _hoveringMinimap || _draggingMinimap)
        {
            var vp = vm.ViewLayout.GetLinesViewportData();
            var sliderTop = (float)((vp.StartLineNumber - startLine) * pxPerLine);
            var sliderH = MathF.Max(18f, (float)((vp.EndLineNumber - vp.StartLineNumber + 1) * pxPerLine));
            var sliderColor = (_hoveringMinimap || _draggingMinimap) ? _palette.MinimapSliderHover : _palette.MinimapSlider;
            dc.FillRect(new Rect(left + 1f, sliderTop, (float)_minimapWidth - 1f, sliderH), sliderColor);
        }

        // Compact Git diff markers along the left edge of the minimap (rendered crisp above the viewport slider, O(hunks), zero allocations)
        _editor.RenderMinimapGitChanges(dc, vm, left, startLine, endLine, pxPerLine, projected, modelLineCount);
    }

    private void EnsureMarkersCached()
    {
        if (!_markersCacheDirty) return;
        _markersCacheDirty = false;
        _cachedMarkers.Clear();
        _cachedMarkers.AddRange(_editor.MarkerService.Read(new MarkerReadOptions { Resource = _editor.Model.Uri }));
    }

    public void RenderOverviewRuler(DrawingSurfacePaintContext paint)
    {
        using var paintScope = EnterPaint();
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;
        var left = (float)(_viewportWidth - _overviewWidth);
        dc.FillRect(new Rect(left, 0, (float)_overviewWidth, size.Height), _palette.Background);
        if (_palette.ChromeDivider.A > 0)
        {
            dc.FillRect(new Rect(left, 0, 1f, size.Height), _palette.ChromeDivider);
        }

        if (_editor.ViewModel is not { } vm) return;
        var lineCount = Math.Max(1, vm.GetLineCount());

        // Cached markers for current model (refreshed only on MarkerService.MarkerChanged)
        EnsureMarkersCached();
        float markerWidth = (float)_overviewWidth - 4f;
        if (markerWidth > 0f)
        {
            var errRects = t_overviewErrorRects ??= new List<Rect>(16);
            var warnRects = t_overviewWarnRects ??= new List<Rect>(16);
            var infoRects = t_overviewInfoRects ??= new List<Rect>(16);
            errRects.Clear();
            warnRects.Clear();
            infoRects.Clear();
            for (var i = 0; i < _cachedMarkers.Count; i++)
            {
                var marker = _cachedMarkers[i];
                var y = (float)((marker.StartLineNumber - 1) / (double)lineCount * size.Height);
                if (!float.IsFinite(y)) continue;
                var rect = new Rect(left + 2f, y, markerWidth, 3f);
                switch (marker.Severity)
                {
                    case MarkerSeverity.Error: errRects.Add(rect); break;
                    case MarkerSeverity.Warning: warnRects.Add(rect); break;
                    default: infoRects.Add(rect); break;
                }
            }
            if (infoRects.Count > 0) dc.FillRects(CollectionsMarshal.AsSpan(infoRects), _palette.Info);
            if (warnRects.Count > 0) dc.FillRects(CollectionsMarshal.AsSpan(warnRects), _palette.Warning);
            if (errRects.Count > 0) dc.FillRects(CollectionsMarshal.AsSpan(errRects), _palette.Error);
        }

        // Active cursor tick
        var curLine = vm.GetPosition().LineNumber;
        var cy = (float)((curLine - 1) / (double)lineCount * size.Height);
        dc.FillRect(new Rect(left + 1f, cy, (float)_overviewWidth - 2f, 2f), _palette.CursorColor);
    }

    public void RenderScrollBars(DrawingSurfacePaintContext paint)
    {
        using var paintScope = EnterPaint();
        if (_editor.ViewModel is not { } vm) return;
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;

        // Vertical scrollbar thumb (over overview ruler edge)
        var scrollH = vm.ViewLayout.GetScrollHeight();
        var scrollTop = GetVisualScrollTop(vm);
        if (scrollH > _viewportHeight + 1)
        {
            var thumbH = Math.Max(24, _viewportHeight * (_viewportHeight / scrollH));
            var maxScroll = scrollH - _viewportHeight;
            var thumbY = (scrollTop / maxScroll) * (_viewportHeight - thumbH);
            var x = (float)(_viewportWidth - ScrollBarSizePx + 1);
            dc.FillRoundRect(new RoundRect(new Rect(x, (float)thumbY, (float)(ScrollBarSizePx - 2), (float)thumbH), 3f),
                _draggingVScroll ? _palette.ScrollbarThumbHover : _palette.ScrollbarThumb);
        }

        // Horizontal scrollbar thumb
        var scrollW = vm.ViewLayout.GetScrollWidth();
        var scrollLeft = GetVisualScrollLeft(vm);
        if (scrollW > _contentWidth + 1)
        {
            var thumbW = Math.Max(24, _contentWidth * (_contentWidth / scrollW));
            var maxScroll = scrollW - _contentWidth;
            var thumbX = _gutterWidth + (scrollLeft / maxScroll) * (_contentWidth - thumbW);
            var y = (float)(size.Height - ScrollBarSizePx + 1);
            dc.FillRoundRect(new RoundRect(new Rect((float)thumbX, y, (float)thumbW, (float)(ScrollBarSizePx - 2)), 3f),
                _draggingHScroll ? _palette.ScrollbarThumbHover : _palette.ScrollbarThumb);
        }
    }

    private void DrawLineNumber(DrawingContext dc, int lineNumber, double x, double y, Color color)
    {
        if (_metrics.SupportsFastPath)
        {
            if (!_lineNumberGlyphCache.TryGetValue(lineNumber, out var run))
            {
                var face = _metrics.Face!;
                var table = _metrics.AsciiGlyphs!;
                var charW = (float)_metrics.CharWidth;
                Span<char> chars = stackalloc char[12];
                lineNumber.TryFormat(chars, out var len, provider: CultureInfo.InvariantCulture);
                var glyphs = new ushort[len];
                var positions = new Point[len];
                for (var i = 0; i < len; i++)
                {
                    glyphs[i] = table[chars[i]];
                    positions[i] = new Point(i * charW, 0);
                }
                run = new GlyphRun(face, (float)_metrics.FontSize, glyphs, positions);
                if (_lineNumberGlyphCache.Count >= MaxLineNumberGlyphCacheEntries)
                {
                    _lineNumberGlyphCache.Clear();
                }
                _lineNumberGlyphCache[lineNumber] = run;
            }
            dc.DrawGlyphRun(run, new Point((float)x, (float)(y + _metrics.Baseline)), color);
            return;
        }
        DrawSimpleMonoText(dc, lineNumber.ToString(CultureInfo.InvariantCulture), x, y, color);
    }

    internal void DrawMonoLabel(DrawingContext dc, string text, double x, double y, Color color, bool italic = false) =>
        DrawSimpleMonoText(dc, text, x, y, color, italic);

    internal void DrawCodeLensLabel(DrawingContext dc, string text, double x, double y, double height, Color color)
    {
        if (string.IsNullOrEmpty(text)) return;
        var fontSize = (float)Math.Clamp(_metrics.FontSize - 1.5, 10.5, 13.0);
        var lineHeight = AwAUI.Text.LineHeight.Pixels((float)Math.Max(14, height));
        var style = new TextStyle
        {
            FontFamilies = _metrics.FontFamilies,
            FontSize = fontSize,
            LineHeight = lineHeight,
            Color = color,
        };
        var pb = new ParagraphBuilder(new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            LineHeight = lineHeight,
            WhiteSpace = WhiteSpace.Pre,
        }, _metrics.Engine);
        pb.PushStyle(style);
        pb.AddText(text);
        pb.Pop();
        var layout = pb.Build();
        layout.Layout(float.PositiveInfinity);
        layout.Paint(dc, new Point((float)x, (float)(y + Math.Max(0, (height - layout.Height) * 0.5))));
    }

    private static bool HasNonEmptySelection(EditorViewModel vm)
    {
        var sels = vm.GetSelections();
        for (var i = 0; i < sels.Count; i++)
        {
            if (!sels[i].IsEmpty) return true;
        }
        return false;
    }

    private void DrawWhitespaceIndicators(
        DrawingContext dc,
        EditorViewModel vm,
        IPartialViewLinesViewportData vp,
        EditorTextRange visibleRange,
        double scrollTop,
        double scrollLeft,
        string mode)
    {
        var dotColor = CodeEditorPalette.WithAlpha(_palette.Foreground, 0.24f);
        var isSelectionMode = string.Equals(mode, "selection", StringComparison.Ordinal);
        var isTrailingMode = string.Equals(mode, "trailing", StringComparison.Ordinal);
        var isBoundaryMode = string.Equals(mode, "boundary", StringComparison.Ordinal);
        var selections = isSelectionMode ? vm.GetSelections() : null;
        var wsDots = t_wsDotPoints ??= new List<Point>(128);
        var wsTabs = t_wsTabRects ??= new List<Rect>(32);
        wsDots.Clear();
        wsTabs.Clear();

        for (var line = vp.StartLineNumber; line <= vp.EndLineNumber; line++)
        {
            var content = vm.GetLineContent(line);
            if (string.IsNullOrEmpty(content)) continue;

            var shaped = GetShapedLine(line, visibleRange);
            var y = (float)(vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop);
            var h = (float)vm.ViewLayout.GetLineHeightForLineNumber(line);
            var cy = y + h * 0.5f;
            if (!float.IsFinite(cy)) continue;

            var lastNonWs = content.Length - 1;
            while (lastNonWs >= 0 && content[lastNonWs] is ' ' or '\t') lastNonWs--;

            for (var i = 0; i < content.Length; i++)
            {
                var ch = content[i];
                if (ch is not (' ' or '\t')) continue;

                if (isTrailingMode && i <= lastNonWs) continue;
                if (isBoundaryMode && ch == ' ')
                {
                    var prevIsNonWs = i > 0 && content[i - 1] is not (' ' or '\t');
                    var nextIsNonWs = i + 1 < content.Length && content[i + 1] is not (' ' or '\t');
                    if (prevIsNonWs && nextIsNonWs) continue;
                }
                if (isSelectionMode && selections is not null)
                {
                    var col = i + 1;
                    var inSel = false;
                    for (var s = 0; s < selections.Count; s++)
                    {
                        var sel = selections[s];
                        if (sel.IsEmpty) continue;
                        var vr = vm.CoordinatesConverter.ConvertModelRangeToViewRange(sel.Range);
                        if (line < vr.StartLineNumber || line > vr.EndLineNumber) continue;
                        var sCol = line == vr.StartLineNumber ? vr.StartColumn : 1;
                        var eCol = line == vr.EndLineNumber ? vr.EndColumn : content.Length + 1;
                        if (col >= sCol && col < eCol) { inSel = true; break; }
                    }
                    if (!inSel) continue;
                }

                var x1 = (float)(_gutterWidth + shaped.GetX(i + 1) - scrollLeft);
                var x2 = (float)(_gutterWidth + shaped.GetX(i + 2) - scrollLeft);
                if (x2 < _gutterWidth || x1 > _gutterWidth + _contentWidth) continue;

                if (ch == ' ')
                {
                    var pt = new Point((x1 + x2) * 0.5f, cy);
                    if (float.IsFinite(pt.X)) wsDots.Add(pt);
                }
                else
                {
                    var arrowRight = MathF.Max(x1 + 3f, x2 - 2f);
                    var tabRect = new Rect(x1 + 2f, cy - 0.5f, MathF.Max(2f, arrowRight - x1 - 2f), 1f);
                    if (!tabRect.IsEmpty && tabRect.IsFinite) wsTabs.Add(tabRect);
                }
            }
        }
        if (wsDots.Count > 0) dc.FillCircles(CollectionsMarshal.AsSpan(wsDots), 1.1f, dotColor);
        if (wsTabs.Count > 0) dc.FillRects(CollectionsMarshal.AsSpan(wsTabs), dotColor);
    }

    private void DrawSimpleMonoText(DrawingContext dc, string text, double x, double y, Color color, bool italic = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (!italic && _metrics.SupportsFastPath)
        {
            var allAscii = true;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c < ' ' || c > '~') { allAscii = false; break; }
            }
            if (allAscii)
            {
                var face = _metrics.Face!;
                var table = _metrics.AsciiGlyphs!;
                var charW = (float)_metrics.CharWidth;
                var glyphs = t_asciiGlyphBuf;
                var positions = t_asciiPosBuf;
                if (glyphs is null || glyphs.Length < text.Length)
                {
                    var cap = Math.Max(64, text.Length);
                    glyphs = t_asciiGlyphBuf = new ushort[cap];
                    positions = t_asciiPosBuf = new Point[cap];
                }
                var count = 0;
                for (var i = 0; i < text.Length; i++)
                {
                    var ch = text[i];
                    if (ch == ' ') continue;
                    var g = table[ch];
                    if (g == 0) continue;
                    glyphs[count] = g;
                    positions![count] = new Point(i * charW, 0);
                    count++;
                }
                if (count > 0)
                {
                    dc.DrawGlyphRun(new GlyphRun(face, (float)_metrics.FontSize, glyphs.AsSpan(0, count), positions!.AsSpan(0, count)),
                        new Point((float)x, (float)(y + _metrics.Baseline)), color);
                }
                return;
            }
        }

        var lineHeight = AwAUI.Text.LineHeight.Pixels((float)_metrics.LineHeight);
        var style = new TextStyle
        {
            FontFamilies = _metrics.FontFamilies,
            FontSize = (float)_metrics.FontSize,
            LineHeight = lineHeight,
            FontStyle = italic ? AwAUI.Graphics.Text.FontStyle.Italic : AwAUI.Graphics.Text.FontStyle.Normal,
            Color = color,
        };
        var pb = new ParagraphBuilder(new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            LineHeight = lineHeight,
            WhiteSpace = WhiteSpace.Pre,
        }, _metrics.Engine);
        pb.PushStyle(style);
        pb.AddText(text);
        pb.Pop();
        var layout = pb.Build();
        layout.Layout(float.PositiveInfinity);
        layout.Paint(dc, new Point((float)x, (float)(y + Math.Max(0, (_metrics.LineHeight - layout.Height) * 0.5))));
    }

    internal double MeasureSimpleMonoTextWidth(string text, bool italic = false)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        if (!italic && _metrics.SupportsFastPath)
        {
            var allAscii = true;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c < ' ' || c > '~') { allAscii = false; break; }
            }
            if (allAscii)
            {
                return text.Length * _metrics.CharWidth;
            }
        }

        var lineHeight = AwAUI.Text.LineHeight.Pixels((float)_metrics.LineHeight);
        var style = new TextStyle
        {
            FontFamilies = _metrics.FontFamilies,
            FontSize = (float)_metrics.FontSize,
            LineHeight = lineHeight,
            FontStyle = italic ? AwAUI.Graphics.Text.FontStyle.Italic : AwAUI.Graphics.Text.FontStyle.Normal,
            Color = _palette.Foreground,
        };
        var pb = new ParagraphBuilder(new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            LineHeight = lineHeight,
            WhiteSpace = WhiteSpace.Pre,
        }, _metrics.Engine);
        pb.PushStyle(style);
        pb.AddText(text);
        pb.Pop();
        var layout = pb.Build();
        layout.Layout(float.PositiveInfinity);
        return layout.MaxIntrinsicWidth;
    }

    private static void DrawDashedUnderline(DrawingContext dc, float x1, float x2, float y, Color color)
    {
        if (!(x2 > x1) || !float.IsFinite(x1) || !float.IsFinite(x2) || !float.IsFinite(y)) return;
        int maxCount = (int)MathF.Ceiling((x2 - x1) / 6f) + 1;
        Rect[]? rented = maxCount > 64 ? ArrayPool<Rect>.Shared.Rent(maxCount) : null;
        Span<Rect> dashes = rented is not null ? rented.AsSpan(0, maxCount) : stackalloc Rect[64];
        try
        {
            int count = 0;
            for (var dx = x1; dx < x2 && count < dashes.Length; dx += 6f)
            {
                float w = MathF.Min(3.5f, x2 - dx);
                if (w > 0f) dashes[count++] = new Rect(dx, y, w, 1f);
            }
            if (count > 0) dc.FillRects(dashes[..count], color);
        }
        finally
        {
            if (rented is not null) ArrayPool<Rect>.Shared.Return(rented);
        }
    }

    private static void DrawSquiggly(DrawingContext dc, float x1, float x2, float y, Color color)
    {
        const float step = 3f;
        const float amp = 1.6f;
        if (!(x2 > x1) || !float.IsFinite(x1) || !float.IsFinite(x2) || !float.IsFinite(y)) return;
        int maxPoints = (int)MathF.Ceiling((x2 - x1) / step) + 3;
        Point[]? rented = maxPoints > 128 ? ArrayPool<Point>.Shared.Rent(maxPoints) : null;
        Span<Point> points = rented is not null ? rented.AsSpan(0, maxPoints) : stackalloc Point[128];
        try
        {
            points[0] = new Point(x1, y);
            int count = 1;
            var up = true;
            for (var x = x1 + step; x <= x2 + step && count < points.Length; x += step)
            {
                points[count++] = new Point(MathF.Min(x, x2), y + (up ? -amp : amp));
                up = !up;
            }
            if (count >= 2) dc.DrawPolyline(points[..count], color, s_squigglyStroke);
        }
        finally
        {
            if (rented is not null) ArrayPool<Point>.Shared.Return(rented);
        }
    }

    // ---- Hit Testing & Pointer / Wheel / Keyboard Input ----

    public CodeEditorMouseTarget HitTest(Point local)
    {
        if (_editor.ViewModel is not { } vm)
        {
            return new CodeEditorMouseTarget(CodeEditorMouseTargetType.Unknown, null, null) { Point = local };
        }

        var scrollTop = GetVisualScrollTop(vm);
        var scrollLeft = GetVisualScrollLeft(vm);
        var absY = Math.Max(0, local.Y + scrollTop);
        var viewLine = Math.Clamp(vm.ViewLayout.GetLineNumberAtVerticalOffset(absY), 1, vm.GetLineCount());
        var modelLine = vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine, 1)).LineNumber;

        if (local.X >= _viewportWidth - _overviewWidth - _minimapWidth)
        {
            return new CodeEditorMouseTarget(CodeEditorMouseTargetType.Scrollbar, null, null) { Point = local };
        }

        if (local.X < _gutterWidth)
        {
            var glyphW = _editor.Gutter.GlyphMargin.EffectiveWidth;
            var type = glyphW > 0 && local.X < GutterLeadingPadding + glyphW
                ? CodeEditorMouseTargetType.GutterGlyphMargin
                : CodeEditorMouseTargetType.GutterLineNumbers;
            var pos = new TextPosition(modelLine, 1);
            return new CodeEditorMouseTarget(type, pos, new EditorTextRange(modelLine, 1, modelLine, 1)) { Point = local };
        }

        var vp = vm.ViewLayout.GetLinesViewportData();
        var shaped = GetShapedLine(viewLine, VisibleRangeOf(vm, vp));
        var relX = Math.Max(0, local.X - _gutterWidth + scrollLeft);
        var viewCol = Math.Clamp(shaped.GetColumn(relX), 1, vm.GetLineMaxColumn(viewLine));
        var modelPos = vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine, viewCol));
        var isPastEnd = relX > shaped.Width + 4;
        var mouseCol = (int)Math.Floor(relX / Math.Max(4, _metrics.CharWidth)) + 1;

        var ws = vm.ViewLayout.GetWhitespaceAtVerticalOffset(absY);
        if (ws is not null && absY >= ws.VerticalOffset && absY < ws.VerticalOffset + ws.Height)
        {
            return new CodeEditorMouseTarget(
                CodeEditorMouseTargetType.ContentViewZone,
                modelPos,
                new EditorTextRange(modelPos.LineNumber, modelPos.Column, modelPos.LineNumber, modelPos.Column))
            {
                Detail = ws.Id,
                MouseColumn = mouseCol,
                Point = local,
            };
        }

        var lineTop = vm.ViewLayout.GetVerticalOffsetForLineNumber(viewLine);
        var lineHeight = vm.ViewLayout.GetLineHeightForLineNumber(viewLine);
        var isOutsideLineY = absY < lineTop || absY >= lineTop + lineHeight;

        return new CodeEditorMouseTarget(
            (isPastEnd || isOutsideLineY) ? CodeEditorMouseTargetType.ContentEmpty : CodeEditorMouseTargetType.ContentText,
            modelPos,
            new EditorTextRange(modelPos.LineNumber, modelPos.Column, modelPos.LineNumber, modelPos.Column))
        {
            MouseColumn = mouseCol,
            Point = local,
        };
    }

    /// <summary>
    /// Allocation-free coordinate hit test for mouse-drag selection: clamps across gutter/minimap/scrollbar edges
    /// so dragging past the left or right edge cleanly extends to column 1 or end-of-line.
    /// </summary>
    private TextPosition HitTestDragPosition(EditorViewModel vm, Point local)
    {
        var scrollTop = GetVisualScrollTop(vm);
        var scrollLeft = GetVisualScrollLeft(vm);
        var absY = Math.Max(0, local.Y + scrollTop);
        var viewLine = Math.Clamp(vm.ViewLayout.GetLineNumberAtVerticalOffset(absY), 1, vm.GetLineCount());
        if (local.X < _gutterWidth)
        {
            return vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine, 1));
        }
        var vp = vm.ViewLayout.GetLinesViewportData();
        var shaped = GetShapedLine(viewLine, VisibleRangeOf(vm, vp));
        var relX = Math.Max(0, local.X - _gutterWidth + scrollLeft);
        var viewCol = Math.Clamp(shaped.GetColumn(relX), 1, vm.GetLineMaxColumn(viewLine));
        return vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine, viewCol));
    }

    private Point ToLocal(Point client)
    {
        if (_viewportEl is null) return client;
        var r = _viewportEl.GetBoundingClientRect();
        return new Point(client.X - r.X, client.Y - r.Y);
    }

    private void CapturePointer(long pointerId)
    {
        if (_viewportEl is null) return;
        _capturedPointerId = pointerId;
        _viewportEl.SetPointerCapture(pointerId);
    }

    private void ReleasePointerCapture()
    {
        if (_capturedPointerId == long.MinValue) return;
        var id = _capturedPointerId;
        _capturedPointerId = long.MinValue;
        _viewportEl?.ReleasePointerCapture(id);
    }

    public void HandlePointerDown(PointerEvent e)
    {
        _editor.OnBeforeInteractionEvent();
        _viewportEl?.Focus();
        _textInputClient.ClearPreedit();
        _viewportEl?.ResetTextInputComposition();

        var isNonLeftMouse = e.PointerType == PointerType.Mouse && e.Button != PointerButtons.None && e.Button != PointerButtons.Left;
        if (_editor.ViewModel is not { } vm) return;
        var local = ToLocal(e.Position);

        if (isNonLeftMouse)
        {
            if (local.X < _gutterWidth && TryDispatchGutterColumnPointerPressed(vm, e, local, glyphMarginOnly: true))
            {
                e.StopPropagation();
            }
            return;
        }

        // Vertical scrollbar / overview ruler click / drag
        var scrollH = vm.ViewLayout.GetScrollHeight();
        var rightRulerWidth = Math.Max(ScrollBarSizePx, _overviewWidth);
        if (local.X >= _viewportWidth - rightRulerWidth && scrollH > _viewportHeight + 1)
        {
            _draggingVScroll = true;
            CapturePointer(e.PointerId);
            var thumbH = Math.Max(24, _viewportHeight * (_viewportHeight / scrollH));
            var maxScroll = scrollH - _viewportHeight;
            var currentTop = vm.ViewLayout.GetCurrentScrollTop();
            var thumbY = (currentTop / maxScroll) * (_viewportHeight - thumbH);
            if (local.Y < thumbY || local.Y > thumbY + thumbH)
            {
                var ratio = Math.Clamp((local.Y - thumbH * 0.5) / Math.Max(1, _viewportHeight - thumbH), 0, 1);
                currentTop = ratio * maxScroll;
                vm.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollTop = currentTop }, ScrollType.Immediate);
            }
            _scrollDragStartPointer = local.Y;
            _scrollDragStartOffset = currentTop;
            e.StopPropagation();
            return;
        }

        // Horizontal scrollbar click / drag
        var scrollW = vm.ViewLayout.GetScrollWidth();
        if (local.Y >= _viewportHeight - ScrollBarSizePx && local.X >= _gutterWidth && scrollW > _contentWidth + 1)
        {
            _draggingHScroll = true;
            CapturePointer(e.PointerId);
            var thumbW = Math.Max(24, _contentWidth * (_contentWidth / scrollW));
            var maxScroll = scrollW - _contentWidth;
            var currentLeft = vm.ViewLayout.GetCurrentScrollLeft();
            var thumbX = _gutterWidth + (currentLeft / maxScroll) * (_contentWidth - thumbW);
            if (local.X < thumbX || local.X > thumbX + thumbW)
            {
                var ratio = Math.Clamp((local.X - _gutterWidth - thumbW * 0.5) / Math.Max(1, _contentWidth - thumbW), 0, 1);
                currentLeft = ratio * maxScroll;
                vm.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollLeft = currentLeft }, ScrollType.Immediate);
            }
            _scrollDragStartPointer = local.X;
            _scrollDragStartOffset = currentLeft;
            e.StopPropagation();
            return;
        }

        // Minimap click / drag
        if (_minimapWidth > 0 && local.X >= _viewportWidth - _overviewWidth - _minimapWidth && local.X < _viewportWidth - _overviewWidth)
        {
            _draggingMinimap = true;
            CapturePointer(e.PointerId);
            ScrollFromMinimapY(local.Y);
            e.StopPropagation();
            return;
        }

        var target = HitTest(local);
        var mouseEvt = new CodeEditorMouseEvent(e, target);
        _editor.RaiseMouseDown(mouseEvt);
        if (mouseEvt.Handled) return;

        // Gutter custom columns (glyph margin breakpoints, folding chevrons, diff revert arrows)
        if (local.X < _gutterWidth && target.Position is { } gPos)
        {
            if (TryDispatchGutterColumnPointerPressed(vm, e, local, glyphMarginOnly: false))
            {
                e.StopPropagation();
                return;
            }

            // Line number click selects whole line
            _dragAnchorLine = gPos.LineNumber;
            var maxCol = _editor.Model.GetLineMaxColumn(gPos.LineNumber);
            vm.SetSelections("mouse", [new TextSelection(gPos.LineNumber, 1, gPos.LineNumber, maxCol)], CursorChangeReason.Explicit);
            _draggingGutter = true;
            _lastDragGutterLine = gPos.LineNumber;
            CapturePointer(e.PointerId);
            ResetBlinkTimer();
            e.StopPropagation();
            return;
        }

        if (target.Position is not { } pos) return;

        // Multi-click detection (double = word, triple = line)
        var nowTicks = Environment.TickCount64;
        if (nowTicks - _lastClickTicks <= 420 && MathF.Abs(local.X - _lastClickPos.X) < 6 && MathF.Abs(local.Y - _lastClickPos.Y) < 6)
        {
            _dragClickCount = (_dragClickCount % 3) + 1;
        }
        else
        {
            _dragClickCount = 1;
        }
        _lastClickTicks = nowTicks;
        _lastClickPos = local;

        var shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        var alt = (e.Modifiers & KeyModifiers.Alt) != 0;

        if (shift && alt)
        {
            // Column / box selection
            _draggingColumn = true;
            _lastDragPos = pos;
            CapturePointer(e.PointerId);
            _dragAnchor = vm.GetSelection().SelectionStart;
            ApplyColumnSelection(_dragAnchor, pos);
        }
        else if (alt)
        {
            // Add secondary cursor (Alt+Click)
            var current = vm.GetSelections().ToList();
            current.Add(new TextSelection(pos.LineNumber, pos.Column, pos.LineNumber, pos.Column));
            vm.SetSelections("mouse", current, CursorChangeReason.Explicit);
            _draggingSelection = false;
        }
        else if (shift)
        {
            var anchor = vm.GetSelection().SelectionStart;
            _dragAnchor = anchor;
            _lastDragPos = pos;
            vm.SetSelections("mouse", [new TextSelection(anchor.LineNumber, anchor.Column, pos.LineNumber, pos.Column)], CursorChangeReason.Explicit);
            _draggingSelection = true;
            CapturePointer(e.PointerId);
        }
        else if (_dragClickCount == 2)
        {
            var word = SelectWordAt(pos);
            _dragAnchor = word.SelectionStart;
            _lastDragPos = word.Position;
            vm.SetSelections("mouse", [word], CursorChangeReason.Explicit);
            _draggingSelection = true;
            CapturePointer(e.PointerId);
        }
        else if (_dragClickCount == 3)
        {
            var maxCol = _editor.Model.GetLineMaxColumn(pos.LineNumber);
            _dragAnchor = new TextPosition(pos.LineNumber, 1);
            _lastDragPos = new TextPosition(pos.LineNumber, maxCol);
            vm.SetSelections("mouse", [new TextSelection(pos.LineNumber, 1, pos.LineNumber, maxCol)], CursorChangeReason.Explicit);
            _draggingSelection = true;
            CapturePointer(e.PointerId);
        }
        else
        {
            _dragAnchor = pos;
            _lastDragPos = pos;
            vm.SetSelections("mouse", [new TextSelection(pos.LineNumber, pos.Column, pos.LineNumber, pos.Column)], CursorChangeReason.Explicit);
            _draggingSelection = true;
            CapturePointer(e.PointerId);
        }

        ResetBlinkTimer();
        e.StopPropagation();
    }

    private void FinishPointerDrag()
    {
        var wasSelecting = _draggingSelection || _draggingGutter || _draggingColumn;
        var wasMinimap = _draggingMinimap;
        _draggingSelection = _draggingGutter = _draggingColumn = _draggingMinimap = _draggingVScroll = _draggingHScroll = false;
        _lastDragPos = new TextPosition(-1, -1);
        _lastDragGutterLine = -1;
        ReleasePointerCapture();
        if (wasMinimap) InvalidateLayers(CodeEditorLayers.Minimap);
        if (wasSelecting)
        {
            NotifyImeStateChanged();
            _editor.RaisePointerDragEnded();
        }
    }

    public void HandlePointerMove(PointerEvent e)
    {
        if (_editor.ViewModel is not { } vm) return;
        if (e.PointerType == PointerType.Mouse && e.Buttons == PointerButtons.None
            && (_draggingSelection || _draggingGutter || _draggingColumn || _draggingMinimap || _draggingVScroll || _draggingHScroll))
        {
            FinishPointerDrag();
        }
        var local = ToLocal(e.Position);

        if (_draggingVScroll)
        {
            var scrollH = vm.ViewLayout.GetScrollHeight();
            var thumbH = Math.Max(24, _viewportHeight * (_viewportHeight / Math.Max(1, scrollH)));
            var track = Math.Max(1, _viewportHeight - thumbH);
            var maxScroll = Math.Max(1, scrollH - _viewportHeight);
            var delta = (local.Y - _scrollDragStartPointer) / track * maxScroll;
            vm.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollTop = Math.Clamp(_scrollDragStartOffset + delta, 0, maxScroll) }, ScrollType.Immediate);
            return;
        }
        if (_draggingHScroll)
        {
            var scrollW = vm.ViewLayout.GetScrollWidth();
            var thumbW = Math.Max(24, _contentWidth * (_contentWidth / Math.Max(1, scrollW)));
            var track = Math.Max(1, _contentWidth - thumbW);
            var maxScroll = Math.Max(1, scrollW - _contentWidth);
            var delta = (local.X - _scrollDragStartPointer) / track * maxScroll;
            vm.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollLeft = Math.Clamp(_scrollDragStartOffset + delta, 0, maxScroll) }, ScrollType.Immediate);
            return;
        }
        if (_draggingMinimap)
        {
            ScrollFromMinimapY(local.Y);
            return;
        }

        // Fast allocation-free selection drag path: deduplicate identical character cells and suppress hover churn
        if (_draggingSelection)
        {
            var pos = HitTestDragPosition(vm, local);
            if (pos != _lastDragPos)
            {
                _lastDragPos = pos;
                vm.SetSelections("mouse", [new TextSelection(_dragAnchor.LineNumber, _dragAnchor.Column, pos.LineNumber, pos.Column)]);
            }
            return;
        }
        if (_draggingGutter)
        {
            var gp = HitTestDragPosition(vm, local);
            if (gp.LineNumber != _lastDragGutterLine)
            {
                _lastDragGutterLine = gp.LineNumber;
                var startLine = Math.Min(_dragAnchorLine, gp.LineNumber);
                var endLine = Math.Max(_dragAnchorLine, gp.LineNumber);
                var maxCol = _editor.Model.GetLineMaxColumn(endLine);
                vm.SetSelections("mouse", [new TextSelection(startLine, 1, endLine, maxCol)]);
            }
            return;
        }
        if (_draggingColumn)
        {
            var cp = HitTestDragPosition(vm, local);
            if (cp != _lastDragPos)
            {
                _lastDragPos = cp;
                ApplyColumnSelection(_dragAnchor, cp);
            }
            return;
        }

        if (MathF.Abs(local.X - _lastHoverLocal.X) < 1.5f
            && MathF.Abs(local.Y - _lastHoverLocal.Y) < 1.5f
            && e.Modifiers == _lastHoverModifiers)
        {
            return;
        }
        _lastHoverLocal = local;
        _lastHoverModifiers = e.Modifiers;

        var target = HitTest(local);
        _editor.RaiseMouseMove(new CodeEditorMouseEvent(e, target));
        UpdateGutterColumnHover(vm, e, local);
        UpdateSurfaceHoverCursor(vm, local);
        UpdateMinimapHover(local);
    }

    private void UpdateSurfaceHoverCursor(EditorViewModel vm, Point local)
    {
        if (local.X < 0 || local.Y < 0 || local.X > _viewportWidth || local.Y > _viewportHeight)
        {
            _editor.SetSurfaceHoverCursor(CodeEditorSurfaceCursor.Text);
            return;
        }

        if (local.X < _gutterWidth)
        {
            var isInteractive = IsHoveringInteractiveGutterColumn(vm, local);
            _editor.SetSurfaceHoverCursor(isInteractive ? CodeEditorSurfaceCursor.Pointer : CodeEditorSurfaceCursor.Default);
            return;
        }

        var overRightChrome = local.X >= _viewportWidth - _overviewWidth - _minimapWidth;
        var overHScroll = local.Y >= _viewportHeight - ScrollBarSizePx && vm.ViewLayout.GetScrollWidth() > _contentWidth + 1;
        if (overRightChrome || overHScroll)
        {
            _editor.SetSurfaceHoverCursor(CodeEditorSurfaceCursor.Default);
            return;
        }

        _editor.SetSurfaceHoverCursor(CodeEditorSurfaceCursor.Text);
    }

    private bool IsHoveringInteractiveGutterColumn(EditorViewModel vm, Point local)
    {
        if (!TryResolveGutterLine(vm, local.Y, out _, out var modelLine, out _, out _, out var isFirst))
        {
            return false;
        }

        var cols = _editor.Gutter.Columns;
        double afterWidth = 0;
        for (var i = 0; i < cols.Count; i++)
        {
            if (!cols[i].IsBeforeLineNumbers) afterWidth += cols[i].EffectiveWidth;
        }

        var lineNumRight = _gutterWidth - GutterPaddingRight - afterWidth;
        double beforeX = GutterLeadingPadding, afterX = lineNumRight + 4;
        var glyphMargin = _editor.Gutter.GlyphMargin;
        for (var i = 0; i < cols.Count; i++)
        {
            var col = cols[i];
            var w = col.EffectiveWidth;
            if (w <= 0) continue;

            var x = col.IsBeforeLineNumbers ? beforeX : afterX;
            if (col.IsBeforeLineNumbers) beforeX += w;
            else afterX += w;

            var hitLeft = ReferenceEquals(col, glyphMargin) ? 0 : x;
            var hitRight = x + w;
            if (local.X >= hitLeft && local.X < hitRight)
            {
                if (col.IsInteractive is { } predicate)
                {
                    return predicate(modelLine, isFirst);
                }
                return col.PointerPressed is not null;
            }
        }

        return false;
    }

    private void UpdateMinimapHover(Point local)
    {
        var hovering = _minimapWidth > 0
            && local.X >= _viewportWidth - _overviewWidth - _minimapWidth
            && local.X < _viewportWidth - _overviewWidth
            && local.Y >= 0 && local.Y <= _viewportHeight;
        if (hovering == _hoveringMinimap) return;
        _hoveringMinimap = hovering;
        InvalidateLayers(CodeEditorLayers.Minimap);
    }

    private bool TryResolveGutterLine(
        EditorViewModel vm,
        double localY,
        out int viewLine,
        out int modelLine,
        out double y,
        out double height,
        out bool isFirstOfModelLine)
    {
        var lineCount = vm.GetLineCount();
        if (lineCount <= 0)
        {
            viewLine = 0;
            modelLine = 0;
            y = 0;
            height = 0;
            isFirstOfModelLine = false;
            return false;
        }

        var absY = localY + GetVisualScrollTop(vm);
        if (absY < 0)
        {
            viewLine = 0;
            modelLine = 0;
            y = 0;
            height = 0;
            isFirstOfModelLine = false;
            return false;
        }

        viewLine = Math.Clamp(vm.ViewLayout.GetLineNumberAtVerticalOffset(absY), 1, lineCount);
        y = GetY(viewLine);
        height = vm.ViewLayout.GetLineHeightForLineNumber(viewLine);

        if (localY < y && viewLine > 1)
        {
            var prevLine = viewLine - 1;
            var prevY = GetY(prevLine);
            var prevH = vm.ViewLayout.GetLineHeightForLineNumber(prevLine);
            if (localY >= prevY && localY < prevY + prevH)
            {
                viewLine = prevLine;
                y = prevY;
                height = prevH;
            }
        }
        else if (localY >= y + height && viewLine < lineCount)
        {
            var nextLine = viewLine + 1;
            var nextY = GetY(nextLine);
            var nextH = vm.ViewLayout.GetLineHeightForLineNumber(nextLine);
            if (localY >= nextY && localY < nextY + nextH)
            {
                viewLine = nextLine;
                y = nextY;
                height = nextH;
            }
        }

        if (localY < y || localY >= y + height)
        {
            modelLine = 0;
            isFirstOfModelLine = false;
            return false;
        }

        modelLine = vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine, 1)).LineNumber;
        isFirstOfModelLine = viewLine == 1
            || vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine - 1, 1)).LineNumber != modelLine;
        return true;
    }

    private bool TryDispatchGutterColumnPointerPressed(EditorViewModel vm, PointerEvent e, Point local, bool glyphMarginOnly)
    {
        if (!TryResolveGutterLine(vm, local.Y, out var viewLine, out var modelLine, out var y, out var h, out var isFirst))
        {
            return false;
        }

        var cols = _editor.Gutter.Columns;
        double afterWidth = 0;
        for (var i = 0; i < cols.Count; i++)
        {
            if (!cols[i].IsBeforeLineNumbers) afterWidth += cols[i].EffectiveWidth;
        }

        var lineNumRight = _gutterWidth - GutterPaddingRight - afterWidth;
        double beforeX = GutterLeadingPadding, afterX = lineNumRight + 4;
        var glyphMargin = _editor.Gutter.GlyphMargin;
        for (var i = 0; i < cols.Count; i++)
        {
            var col = cols[i];
            var w = col.EffectiveWidth;
            if (w <= 0) continue;
            var x = col.IsBeforeLineNumbers ? beforeX : afterX;
            if (col.IsBeforeLineNumbers) beforeX += w;
            else afterX += w;

            var isGlyphMargin = ReferenceEquals(col, glyphMargin);
            if (glyphMarginOnly && !isGlyphMargin) continue;

            var hitLeft = isGlyphMargin ? 0 : x;
            var hitRight = x + w;
            if (local.X >= hitLeft && local.X < hitRight && col.PointerPressed is { } handler)
            {
                if (handler(new CodeEditorGutterPointerEvent(e, viewLine, modelLine, new Rect((float)x, (float)y, (float)w, (float)h), isFirst)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void UpdateGutterColumnHover(EditorViewModel vm, PointerEvent e, Point local)
    {
        var cols = _editor.Gutter.Columns;
        var hasHoverConsumer = false;
        for (var i = 0; i < cols.Count; i++)
        {
            if (cols[i].PointerMoved is not null)
            {
                hasHoverConsumer = true;
                break;
            }
        }
        if (!hasHoverConsumer) return;

        if (local.X < 0 || local.X >= _gutterWidth
            || !TryResolveGutterLine(vm, local.Y, out var viewLine, out var modelLine, out var y, out var h, out var isFirst))
        {
            ClearGutterColumnHover();
            return;
        }

        double afterWidth = 0;
        for (var i = 0; i < cols.Count; i++)
        {
            if (!cols[i].IsBeforeLineNumbers) afterWidth += cols[i].EffectiveWidth;
        }

        var lineNumRight = _gutterWidth - GutterPaddingRight - afterWidth;
        double beforeX = GutterLeadingPadding, afterX = lineNumRight + 4;
        var glyphMargin = _editor.Gutter.GlyphMargin;
        for (var i = 0; i < cols.Count; i++)
        {
            var col = cols[i];
            var w = col.EffectiveWidth;
            if (w <= 0)
            {
                col.PointerMoved?.Invoke(null);
                continue;
            }

            var x = col.IsBeforeLineNumbers ? beforeX : afterX;
            if (col.IsBeforeLineNumbers) beforeX += w;
            else afterX += w;

            if (col.PointerMoved is not { } handler) continue;

            var hitLeft = ReferenceEquals(col, glyphMargin) ? 0 : x;
            var hitRight = x + w;
            if (local.X >= hitLeft && local.X < hitRight)
            {
                handler(new CodeEditorGutterPointerEvent(e, viewLine, modelLine, new Rect((float)x, (float)y, (float)w, (float)h), isFirst));
            }
            else
            {
                handler(null);
            }
        }
    }

    private void ClearGutterColumnHover()
    {
        var cols = _editor.Gutter.Columns;
        for (var i = 0; i < cols.Count; i++)
        {
            cols[i].PointerMoved?.Invoke(null);
        }
    }

    public void HandlePointerUp(PointerEvent e)
    {
        FinishPointerDrag();
        var target = HitTest(ToLocal(e.Position));
        _editor.RaiseMouseUp(new CodeEditorMouseEvent(e, target));
    }

    public void HandlePointerLeave(PointerEvent e)
    {
        _lastHoverLocal = new Point(float.NaN, float.NaN);
        _lastHoverModifiers = KeyModifiers.None;
        ClearGutterColumnHover();
        _editor.SetSurfaceHoverCursor(CodeEditorSurfaceCursor.Text);
        if (_hoveringMinimap)
        {
            _hoveringMinimap = false;
            InvalidateLayers(CodeEditorLayers.Minimap);
        }
        _editor.RaiseMouseLeave(e);
    }

    private double _wheelRemainderX;
    private double _wheelRemainderY;

    public void HandleWheel(WheelEvent e)
    {
        if (_editor.ViewModel is not { } vm) return;
        e.PreventDefault();
        e.StopPropagation();

        // 手指刚轻触触控板（MayBegin）：立即停止在途平滑滚动动画并清空小数残余，对齐 macOS / VS Code 原生手感。
        if (e.ScrollPhase == ScrollPhase.MayBegin)
        {
            var prevTop = GetVisualScrollTop(vm);
            var prevLeft = GetVisualScrollLeft(vm);
            _wheelRemainderX = 0;
            _wheelRemainderY = 0;
            _wheelVisualSubpixel = false;
            vm.ViewLayout.SetScrollPosition(
                new NewScrollPosition
                {
                    ScrollTop = vm.ViewLayout.GetCurrentScrollTop(),
                    ScrollLeft = vm.ViewLayout.GetCurrentScrollLeft(),
                },
                ScrollType.Immediate);
            InvalidateIfVisualScrollChanged(vm, prevTop, prevLeft);
            return;
        }

        var prevVisualTop = GetVisualScrollTop(vm);
        var prevVisualLeft = GetVisualScrollLeft(vm);

        if (e.ScrollPhase == ScrollPhase.Began)
        {
            _wheelRemainderX = 0;
            _wheelRemainderY = 0;
        }

        var dx = (double)e.DeltaX;
        var dy = (double)e.DeltaY;
        if ((e.Modifiers & KeyModifiers.Shift) != 0 && !e.IsPrecise && dx == 0 && dy != 0)
        {
            dx = dy;
            dy = 0;
        }

        // 触控板 / 带手势相位的精确输入自带系统原生逐帧增量与惯性，必须 Immediate 1:1 跟随；
        // 只有离散鼠标滚轮在 SmoothScrolling 开启时才走 Smooth 缓动。
        var hasPhase = e.ScrollPhase != ScrollPhase.None || e.MomentumPhase != ScrollPhase.None;
        var isPreciseInput = e.IsPrecise || hasPhase;
        var scrollType = !isPreciseInput && _editor.SmoothScrolling ? ScrollType.Smooth : ScrollType.Immediate;
        _wheelVisualSubpixel = isPreciseInput && scrollType == ScrollType.Immediate;

        // 反向滚动时清空反向残余，并累加亚像素小数避免 Scrollable(forceIntegerValues: true) 截断吞掉轻滑与惯性尾段。
        if (dx != 0 && _wheelRemainderX != 0 && Math.Sign(dx) != Math.Sign(_wheelRemainderX)) _wheelRemainderX = 0;
        if (dy != 0 && _wheelRemainderY != 0 && Math.Sign(dy) != Math.Sign(_wheelRemainderY)) _wheelRemainderY = 0;

        var totalX = dx + _wheelRemainderX;
        var totalY = dy + _wheelRemainderY;
        var stepX = Math.Truncate(totalX);
        var stepY = Math.Truncate(totalY);
        _wheelRemainderX = totalX - stepX;
        _wheelRemainderY = totalY - stepY;

        if (stepX == 0 && stepY == 0)
        {
            InvalidateIfVisualScrollChanged(vm, prevVisualTop, prevVisualLeft);
            return;
        }

        // Smooth 模式下基于 GetFutureViewport() 累加，避免连续滚轮扔掉尚未走完的动画目标位移。
        double baseTop, baseLeft;
        if (scrollType == ScrollType.Smooth)
        {
            var future = vm.ViewLayout.GetFutureViewport();
            baseTop = future.Top;
            baseLeft = future.Left;
        }
        else
        {
            baseTop = vm.ViewLayout.GetCurrentScrollTop();
            baseLeft = vm.ViewLayout.GetCurrentScrollLeft();
        }

        _inWheelScroll = true;
        try
        {
            vm.ViewLayout.SetScrollPosition(
                new NewScrollPosition
                {
                    ScrollTop = stepY != 0 ? baseTop + stepY : null,
                    ScrollLeft = stepX != 0 ? baseLeft + stepX : null,
                },
                scrollType);
        }
        finally
        {
            _inWheelScroll = false;
        }

        if (scrollType == ScrollType.Immediate)
        {
            if (stepY != 0 && vm.ViewLayout.GetCurrentScrollTop() == baseTop) _wheelRemainderY = 0;
            if (stepX != 0 && vm.ViewLayout.GetCurrentScrollLeft() == baseLeft) _wheelRemainderX = 0;
            if (vm.ViewLayout.GetCurrentScrollTop() == baseTop && vm.ViewLayout.GetCurrentScrollLeft() == baseLeft)
            {
                InvalidateIfVisualScrollChanged(vm, prevVisualTop, prevVisualLeft);
            }
        }
    }

    private void InvalidateIfVisualScrollChanged(EditorViewModel vm, double prevVisualTop, double prevVisualLeft)
    {
        var topChanged = GetVisualScrollTop(vm) != prevVisualTop;
        var leftChanged = GetVisualScrollLeft(vm) != prevVisualLeft;
        if (!topChanged && !leftChanged) return;
        var layers = CodeEditorLayers.Background | CodeEditorLayers.Selection | CodeEditorLayers.Text
            | CodeEditorLayers.Decorations | CodeEditorLayers.Cursors | CodeEditorLayers.ScrollBars;
        if (topChanged) layers |= CodeEditorLayers.Gutter;
        InvalidateLayers(layers);
    }

    public void HandleFocus()
    {
        _focused = true;
        _editor.SetTextFocused(true);
        ResetBlinkTimer();
        InvalidateLayers(CodeEditorLayers.Selection | CodeEditorLayers.Cursors);
    }

    public void HandleBlur()
    {
        _focused = false;
        _editor.SetTextFocused(false);
        _blinkTimer?.Dispose();
        _blinkTimer = null;
        if (_caretAnimating)
        {
            SnapCaretsToCurrentSelections();
        }
        InvalidateLayers(CodeEditorLayers.Selection | CodeEditorLayers.Cursors);
    }

    private KeybindingResolver CreateKeybindingResolver()
    {
        var items = new List<ResolvedKeybindingItem>();
        foreach (var item in _editor.KeybindingsRegistry.GetDefaultKeybindings())
        {
            ResolvedKeybinding? resolved = null;
            if (item.Keybinding is { } kb)
            {
                var resolvedList = USLayoutResolvedKeybinding.ResolveKeybinding(kb, OperatingSystemKinds.OS);
                resolved = resolvedList.Count > 0 ? resolvedList[0] : null;
            }
            items.Add(new ResolvedKeybindingItem(resolved, item.Command, item.CommandArgs, item.When, true, item.ExtensionId, item.IsBuiltinExtension));
        }
        return new KeybindingResolver(items, [], static _ => { });
    }

    public void HandleKeyDown(KeyEvent e)
    {
        if (e.Target is not null && _viewportEl is not null && !ReferenceEquals(e.Target, _viewportEl)) return;
        _editor.OnBeforeInteractionEvent();
        _editor.RaiseKeyDown(e);
        if (e.DefaultPrevented) return;
        if (CodeEditorKeys.IsModifier(e)) return;
        if (_textInputClient.IsComposing) return;

        var chord = CodeEditorKeys.ToChord(e);
        var dispatch = USLayoutResolvedKeybinding.GetDispatchStr(chord);
        if (dispatch is not null)
        {
            _keybindingResolver ??= CreateKeybindingResolver();
            var resolution = _keybindingResolver.Resolve(_editor.ContextKeyService.GetContext(), _currentChords, dispatch);
            switch (resolution.Kind)
            {
                case ResultKind.MoreChordsNeeded:
                    _currentChords.Add(dispatch);
                    e.PreventDefault();
                    e.StopPropagation();
                    return;
                case ResultKind.KbFound when !string.IsNullOrEmpty(resolution.CommandId):
                    _currentChords.Clear();
                    _ = _editor.ExecuteCommand(resolution.CommandId, resolution.CommandArgs);
                    ResetBlinkTimer();
                    e.PreventDefault();
                    e.StopPropagation();
                    return;
                default:
                    _currentChords.Clear();
                    break;
            }
        }

        if (_editor.IsEffectiveReadOnly ||
            (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Alt)) != 0) return;

        // Unbound Enter inserts a newline (like upstream TextAreaInput)
        if (chord.KeyCode == AwA.Arc.Editor.KeyCode.Enter)
        {
            _editor.TypeText("keyboard", "\n");
            ResetBlinkTimer();
            e.PreventDefault();
            e.StopPropagation();
            return;
        }

        // Direct typing fallback for printable keys when not dispatched via IME Commit
        if (!string.IsNullOrEmpty(e.Text) && !char.IsControl(e.Text[0]))
        {
            _editor.TypeText("keyboard", e.Text);
            ResetBlinkTimer();
            e.PreventDefault();
            e.StopPropagation();
        }
        else if (chord.KeyCode == AwA.Arc.Editor.KeyCode.Space)
        {
            // The text input client will commit the space. Don't let the parent
            // scroll by a page on the separate Space / Shift+Space keydown.
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    public void HandleKeyUp(KeyEvent e)
    {
        if (e.Target is not null && _viewportEl is not null && !ReferenceEquals(e.Target, _viewportEl)) return;
        _editor.RaiseKeyUp(e);
    }

    private void ScrollFromMinimapY(double localY)
    {
        if (_editor.ViewModel is not { } vm) return;
        var ratio = Math.Clamp(localY / Math.Max(1, _viewportHeight), 0, 1);
        var maxScroll = Math.Max(0, vm.ViewLayout.GetScrollHeight() - _viewportHeight);
        vm.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollTop = ratio * maxScroll }, ScrollType.Immediate);
    }

    private void ApplyColumnSelection(TextPosition anchor, TextPosition active)
    {
        if (_editor.ViewModel is not { } vm) return;
        var startLine = Math.Min(anchor.LineNumber, active.LineNumber);
        var endLine = Math.Max(anchor.LineNumber, active.LineNumber);
        var sels = new List<TextSelection>(endLine - startLine + 1);
        for (var line = startLine; line <= endLine; line++)
        {
            var maxCol = _editor.Model.GetLineMaxColumn(line);
            var c1 = Math.Clamp(anchor.Column, 1, maxCol);
            var c2 = Math.Clamp(active.Column, 1, maxCol);
            sels.Add(new TextSelection(line, c1, line, c2));
        }
        vm.SetSelections("mouse", sels);
    }

    private TextSelection SelectWordAt(TextPosition pos)
    {
        var line = _editor.Model.GetLineContent(pos.LineNumber);
        if (line.Length == 0) return new TextSelection(pos.LineNumber, 1, pos.LineNumber, 1);
        var idx = Math.Clamp(pos.Column - 1, 0, line.Length - 1);
        bool IsWord(char c) => char.IsLetterOrDigit(c) || c == '_';
        var targetIsWord = IsWord(line[idx]);
        var start = idx;
        var end = idx + 1;
        while (start > 0 && IsWord(line[start - 1]) == targetIsWord) start--;
        while (end < line.Length && IsWord(line[end]) == targetIsWord) end++;
        return new TextSelection(pos.LineNumber, start + 1, pos.LineNumber, end + 1);
    }

    internal int ComputeDisplayedLineNumber(int modelLine, int primaryModelLine) =>
        string.Equals(_editor.LineNumbersMode, "relative", StringComparison.Ordinal) && modelLine != primaryModelLine
            ? Math.Abs(modelLine - primaryModelLine)
            : modelLine;

    internal void ResetHoverTracking()
    {
        _lastHoverLocal = new Point(float.NaN, float.NaN);
        _lastHoverModifiers = KeyModifiers.None;
    }

    internal void OnSmoothCaretOptionChanged()
    {
        if (string.Equals(_editor.CursorSmoothCaretAnimation, "off", StringComparison.Ordinal))
        {
            SnapCaretsToCurrentSelections();
        }
    }

    internal void OnScrollChanged()
    {
        if (!_inWheelScroll)
        {
            _wheelRemainderX = 0;
            _wheelRemainderY = 0;
            _wheelVisualSubpixel = false;
        }
        if (_caretAnimating)
        {
            SnapCaretsToCurrentSelections();
        }
    }

    internal void OnCursorStateChanged(CursorStateChangedEvent e)
    {
        if (_focused)
        {
            ResetBlinkTimer();
        }

        if (_editor.ViewModel is not { } vm || _editor.Model.IsDisposed())
        {
            StopCaretAnimation();
            return;
        }

        var selections = e.Selections;
        if (selections.Count == 0)
        {
            StopCaretAnimation();
            _caretRenderedPositions.Clear();
            return;
        }

        var vp = vm.ViewLayout.GetLinesViewportData();
        var visibleRange = VisibleRangeOf(vm, vp);
        var targets = new List<Point>(selections.Count);
        var primaryInViewport = true;
        for (var i = 0; i < selections.Count; i++)
        {
            var viewPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(selections[i].Position);
            if (i == 0 && (viewPos.LineNumber < vp.StartLineNumber || viewPos.LineNumber > vp.EndLineNumber))
            {
                primaryInViewport = false;
            }
            var shaped = GetShapedLine(viewPos.LineNumber, visibleRange);
            var contentX = (float)shaped.GetX(viewPos.Column);
            var contentY = (float)vm.ViewLayout.GetVerticalOffsetForLineNumber(viewPos.LineNumber);
            targets.Add(new Point(contentX, contentY));
        }

        var mode = _editor.CursorSmoothCaretAnimation;
        var isExplicitMove = e.Reason == CursorChangeReason.Explicit
            || string.Equals(e.Source, "mouse", StringComparison.Ordinal)
            || string.Equals(e.Source, "goto", StringComparison.Ordinal)
            || string.Equals(e.Source, "stickyScroll", StringComparison.Ordinal)
            || string.Equals(e.Source, "bracketMatching", StringComparison.Ordinal);

        var modeAllows = string.Equals(mode, "on", StringComparison.Ordinal)
            || (string.Equals(mode, "explicit", StringComparison.Ordinal) && isExplicitMove);

        var canAnimate = modeAllows
            && _root?.Clock is not null
            && !IsPointerDragging
            && primaryInViewport
            && e.Reason is not (CursorChangeReason.ContentFlush or CursorChangeReason.RecoverFromMarkers)
            && _caretRenderedPositions.Count == targets.Count
            && targets.Count > 0;

        if (canAnimate)
        {
            var from0 = _caretRenderedPositions[0];
            var to0 = targets[0];
            var dy = MathF.Abs(to0.Y - from0.Y);
            var dx = MathF.Abs(to0.X - from0.X);
            if ((dx < 0.5f && dy < 0.5f) || dy > (float)(_metrics.LineHeight * 8.0))
            {
                canAnimate = false;
            }
        }

        if (!canAnimate)
        {
            StopCaretAnimation();
            _caretRenderedPositions.Clear();
            _caretRenderedPositions.AddRange(targets);
            return;
        }

        _caretFromPositions.Clear();
        _caretFromPositions.AddRange(_caretRenderedPositions);
        _caretTargetPositions.Clear();
        _caretTargetPositions.AddRange(targets);
        _caretAnimStart = _root!.Clock!.Now;
        _caretAnimating = true;
        ScheduleNextCaretFrame();
    }

    private void SnapCaretsToCurrentSelections()
    {
        StopCaretAnimation();
        _caretRenderedPositions.Clear();
        if (_editor.ViewModel is not { } vm || _editor.Model.IsDisposed()) return;
        var selections = vm.GetSelections();
        var vp = vm.ViewLayout.GetLinesViewportData();
        var visibleRange = VisibleRangeOf(vm, vp);
        for (var i = 0; i < selections.Count; i++)
        {
            var viewPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(selections[i].Position);
            var shaped = GetShapedLine(viewPos.LineNumber, visibleRange);
            _caretRenderedPositions.Add(new Point(
                (float)shaped.GetX(viewPos.Column),
                (float)vm.ViewLayout.GetVerticalOffsetForLineNumber(viewPos.LineNumber)));
        }
        InvalidateLayers(CodeEditorLayers.Cursors);
    }

    private void StopCaretAnimation()
    {
        _caretAnimTimer?.Dispose();
        _caretAnimTimer = null;
        _caretAnimating = false;
    }

    private void ScheduleNextCaretFrame()
    {
        _caretAnimTimer?.Dispose();
        _caretAnimTimer = null;
        if (!_caretAnimating || _disposed || _root?.Clock is not { } clock) return;

        _caretAnimTimer = clock.Schedule(TimeSpan.FromMilliseconds(CaretFrameIntervalMs), () =>
        {
            _caretAnimTimer = null;
            if (!_caretAnimating || _disposed || _root?.Clock is not { } activeClock) return;

            var elapsed = (activeClock.Now - _caretAnimStart).TotalMilliseconds;
            var t = Math.Clamp(elapsed / CaretAnimDurationMs, 0.0, 1.0);
            var inv = 1.0 - t;
            var eased = (float)(1.0 - inv * inv * inv); // smooth cubic ease-out

            var count = Math.Min(_caretFromPositions.Count, _caretTargetPositions.Count);
            if (_caretRenderedPositions.Count != count)
            {
                _caretRenderedPositions.Clear();
                for (var i = 0; i < count; i++) _caretRenderedPositions.Add(_caretTargetPositions[i]);
            }
            for (var i = 0; i < count; i++)
            {
                var a = _caretFromPositions[i];
                var b = _caretTargetPositions[i];
                _caretRenderedPositions[i] = new Point(a.X + (b.X - a.X) * eased, a.Y + (b.Y - a.Y) * eased);
            }

            InvalidateLayers(CodeEditorLayers.Cursors);
            if (t >= 1.0)
            {
                _caretAnimating = false;
            }
            else
            {
                ScheduleNextCaretFrame();
            }
        });
    }

    public void ResetBlinkTimer()
    {
        _blinkPhaseOn = true;
        _cursorOpacity = 1f;
        _cursorHeightScale = 1f;
        _blinkStartTime = _root?.Clock?.Now ?? TimeSpan.Zero;
        InvalidateLayers(CodeEditorLayers.Cursors);
        _blinkTimer?.Dispose();
        _blinkTimer = null;
        if (!_focused || _root?.Clock is null) return;
        if (string.Equals(_editor.CursorBlinking, "solid", StringComparison.OrdinalIgnoreCase)) return;
        ScheduleNextBlink();
    }

    private void ScheduleNextBlink()
    {
        _blinkTimer?.Dispose();
        _blinkTimer = null;
        if (!_focused || _disposed || _root?.Clock is not { } clock) return;
        var mode = _editor.CursorBlinking;
        if (string.Equals(mode, "solid", StringComparison.OrdinalIgnoreCase)) return;

        if (string.Equals(mode, "blink", StringComparison.OrdinalIgnoreCase))
        {
            _blinkTimer = clock.Schedule(TimeSpan.FromMilliseconds(530), () =>
            {
                _blinkTimer = null;
                if (!_focused || _disposed || !string.Equals(_editor.CursorBlinking, "blink", StringComparison.OrdinalIgnoreCase)) return;
                _blinkPhaseOn = !_blinkPhaseOn;
                _cursorOpacity = _blinkPhaseOn ? 1f : 0f;
                _cursorHeightScale = 1f;
                InvalidateLayers(CodeEditorLayers.Cursors);
                ScheduleNextBlink();
            });
            return;
        }

        _blinkTimer = clock.Schedule(TimeSpan.FromMilliseconds(BlinkFrameIntervalMs), () =>
        {
            _blinkTimer = null;
            if (!_focused || _disposed || _root?.Clock is not { } activeClock) return;
            var elapsedMs = Math.Max(0.0, (activeClock.Now - _blinkStartTime).TotalMilliseconds);
            var phase = (elapsedMs % BlinkFadePeriodMs) / BlinkFadePeriodMs;
            var wave = (float)(0.5 * (1.0 + Math.Cos(phase * 2.0 * Math.PI)));

            switch (_editor.CursorBlinking)
            {
                case "smooth":
                    // Ease-in-out full fade 0.0 <-> 1.0
                    _cursorOpacity = wave * wave * (3f - 2f * wave);
                    _cursorHeightScale = 1f;
                    break;
                case "phase":
                    // Continuous sinusoidal pulse 0.15 <-> 1.0
                    _cursorOpacity = 0.15f + 0.85f * wave;
                    _cursorHeightScale = 1f;
                    break;
                case "expand":
                    // Smooth vertical expand/collapse centered vertically 0.0 <-> 1.0
                    _cursorOpacity = 1f;
                    _cursorHeightScale = wave;
                    break;
                default:
                    _cursorOpacity = 1f;
                    _cursorHeightScale = 1f;
                    return;
            }

            InvalidateLayers(CodeEditorLayers.Cursors);
            ScheduleNextBlink();
        });
    }

    public void Dispose()
    {
        _disposed = true;
        _deferredInvalidation?.Dispose();
        _deferredInvalidation = null;
        _deferredLayers = CodeEditorLayers.None;
        _editor.MarkerService.MarkerChanged -= OnMarkersChanged;
        Detach();
        _caretRenderedPositions.Clear();
        _caretFromPositions.Clear();
        _caretTargetPositions.Clear();
        _cachedMarkers.Clear();
        _ghostTexts.Clear();
        _viewZones.Clear();
        _currentChords.Clear();
        _overrideScratch.Clear();
        _textCache.Dispose();
    }
}
