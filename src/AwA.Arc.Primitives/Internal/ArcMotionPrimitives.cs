using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwA.Arc.Primitives;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Motion choreography style for <see cref="ArcBlurSwap"/> (P2 BlurSwap, P26 Pop, ActionButton arrow, ThemeSwitcher rotation).
/// </summary>
public enum ArcSwapMode
{
    /// <summary>P2 BlurSwap: incoming rises 4px out of 4px blur (240ms enter); outgoing lifts -3px with 2px blur (160ms).</summary>
    BlurSwap,

    /// <summary>P2/P26 Pop: incoming scales from 0.6 out of 2px blur on Snappy spring; outgoing shrinks to 0.6 (160ms).</summary>
    Pop,

    /// <summary>ActionButton idle -> working/success: outgoing arrow leaves +8px right, incoming glyph pops in.</summary>
    ArrowOut,

    /// <summary>ActionButton working/success -> idle: incoming arrow glides in from -6px left, outgoing glyph shrinks out.</summary>
    ArrowIn,

    /// <summary>ThemeSwitcher light -> dark clockwise +/-30deg rotation + 0.7 scale swap.</summary>
    ThemeCw,

    /// <summary>ThemeSwitcher dark -> light counter-clockwise +/-30deg rotation + 0.7 scale swap.</summary>
    ThemeCcw,
}

/// <summary>
/// P2 / P26 presence-aware content swapper mirroring AtomUI.Arc's <c>ArcContentSwap</c> and <c>ButtonsGlyphSwap</c>.
/// Never animates on first mount; keeps outgoing content out-of-flow during its 160ms exit so layout size always matches
/// the incoming content; degrades cleanly to 120ms fade under Reduced motion and immediate replacement under Off.
/// </summary>
public sealed partial class ArcBlurSwap : Component
{
    private const int FullExitMs = 175;
    private const int ReducedExitMs = 135;

    private State<int> _generation => field ??= new(0);
    private State<bool> _hasExiting => field ??= new(false);

    private string? _lastKey;
    private Node? _lastNode;
    private Node? _exitingNode;
    private string? _exitingKey;
    private ArcSwapMode _activeMode = ArcSwapMode.BlurSwap;
    private IDisposable? _exitTimer;

    /// <summary>Identity key for the current content. Animations trigger only when this key changes after mount.</summary>
    public string ContentKey { get; set; } = "";

    /// <summary>Visual swap mode (default <see cref="ArcSwapMode.BlurSwap"/>).</summary>
    public ArcSwapMode Mode { get; set; } = ArcSwapMode.BlurSwap;

    /// <summary>Additional classes applied to the inline swap wrapper.</summary>
    public string? Class { get; set; }

    /// <summary>Current content node.</summary>
    public Node? Content { get; set; }

    /// <summary>
    /// Key of content that was already on screen before this component mounted. When it differs from <see cref="ContentKey"/>,
    /// the first build animates from <see cref="SeedContent"/> as if it had been mounted here all along.
    /// </summary>
    public string? SeedKey { get; set; }

    /// <summary>Content belonging to <see cref="SeedKey"/>.</summary>
    public Node? SeedContent { get; set; }

    protected override void OnUnmount()
    {
        _exitTimer?.Dispose();
        _exitTimer = null;
        _exitingNode = null;
        _exitingKey = null;
        _lastNode = null;
        _lastKey = null;
    }

    protected override Node Build()
    {
        var motion = ArcThemeManager.MotionLevel;
        string key = ContentKey ?? "";
        var mode = Mode;
        Node currentNode = Content ?? new Fragment();

        if (_lastKey is null && SeedKey is not null)
        {
            _lastKey = SeedKey;
            _lastNode = SeedContent;
        }

        UseEffect(() =>
        {
            if (_lastKey is null)
            {
                _lastKey = key;
                _lastNode = currentNode;
                return null;
            }

            if (string.Equals(_lastKey, key, StringComparison.Ordinal))
            {
                _lastNode = currentNode;
                return null;
            }

            var prevNode = _lastNode;
            var prevKey = _lastKey;
            _lastKey = key;
            _lastNode = currentNode;
            _activeMode = mode;

            _exitTimer?.Dispose();
            _exitTimer = null;

            if (motion != ArcMotionLevel.Off && prevNode is not null && Root?.Clock is { } clock)
            {
                _exitingNode = prevNode;
                _exitingKey = prevKey;
                int nextGen = _generation.Peek() + 1;
                _generation.Value = nextGen;
                _hasExiting.Value = true;

                int exitMs = motion == ArcMotionLevel.Full ? FullExitMs : ReducedExitMs;
                _exitTimer = clock.Schedule(TimeSpan.FromMilliseconds(exitMs), () =>
                {
                    _exitTimer = null;
                    if (!IsMounted) return;
                    if (_generation.Peek() == nextGen)
                    {
                        _exitingNode = null;
                        _exitingKey = null;
                        _hasExiting.Value = false;
                    }
                });
            }
            else
            {
                _exitingNode = null;
                _exitingKey = null;
                if (_hasExiting.Peek())
                {
                    _hasExiting.Value = false;
                }
            }

            return null;
        }, key, motion, mode);

        // Zero-frame-flash swap detection: on the exact frame ContentKey changes, render the new incoming
        // enter animation + previous outgoing exit animation immediately (before UseEffect commits state),
        // using the exact next generation key so UseEffect's state commit reuses both DOM nodes seamlessly.
        int storedGen = _generation.Value;
        bool isStartingSwap = _lastKey is not null
            && !string.Equals(_lastKey, key, StringComparison.Ordinal)
            && motion != ArcMotionLevel.Off
            && _lastNode is not null;

        int gen = isStartingSwap ? storedGen + 1 : storedGen;
        bool hasExiting = motion != ArcMotionLevel.Off && (isStartingSwap || (_hasExiting.Value && _exitingNode is not null));
        Node? exitNode = isStartingSwap ? _lastNode : _exitingNode;
        string? exitKey = isStartingSwap ? _lastKey : _exitingKey;
        ArcSwapMode effectiveMode = isStartingSwap ? mode : _activeMode;

        string? enterAnim = gen > 0 && motion != ArcMotionLevel.Off
            ? EnterClassFor(effectiveMode, motion == ArcMotionLevel.Full)
            : null;
        string? exitAnim = hasExiting
            ? ExitClassFor(effectiveMode, motion == ArcMotionLevel.Full)
            : null;

        if (gen == 0 && !hasExiting)
        {
            // Nothing has ever swapped: the wrapper alone lays the content out identically, so skip the keyed layer.
            // The first swap remounts the content into "in-1" / "out-1" exactly like every later swap does.
            var idle = new Span
            {
                Class = WrapperClass(),
                Children = [currentNode],
            };
            idle.Attributes["data-slot"] = "arc-blur-swap";
            return idle;
        }

        var incoming = new Span
        {
            Key = gen == 0 ? "in-0" : FormattableString.Invariant($"in-{gen}-{key}"),
            Class = enterAnim is null
                ? "inline-flex items-center justify-center whitespace-nowrap"
                : "inline-flex items-center justify-center whitespace-nowrap " + enterAnim,
            Children = [currentNode],
        };

        var children = new NodeList(hasExiting ? 2 : 1);
        if (hasExiting && exitNode is not null)
        {
            var outgoing = new Span
            {
                Key = FormattableString.Invariant($"out-{gen}-{exitKey}"),
                Class = exitAnim is null
                    ? "pointer-events-none select-none absolute inset-0 flex items-center justify-center whitespace-nowrap"
                    : "pointer-events-none select-none absolute inset-0 flex items-center justify-center whitespace-nowrap " + exitAnim,
                Children = [exitNode],
            };
            outgoing.Attributes["aria-hidden"] = "true";
            children.Add(outgoing);
        }

        children.Add(incoming);

        var wrapper = new Span
        {
            Class = WrapperClass(),
            Children = children,
        };
        wrapper.Attributes["data-slot"] = "arc-blur-swap";
        return wrapper;
    }

    private string WrapperClass() => ArcParts.Cn("relative inline-flex items-center justify-center whitespace-nowrap", Class);

    private static string EnterClassFor(ArcSwapMode mode, bool full)
    {
        if (!full) return "animate-arc-fade-in";
        return mode switch
        {
            ArcSwapMode.Pop => "animate-arc-icon-pop",
            ArcSwapMode.ArrowOut => "animate-arc-icon-pop",
            ArcSwapMode.ArrowIn => "animate-arc-arrow-in",
            ArcSwapMode.ThemeCw => "animate-arc-theme-in-cw",
            ArcSwapMode.ThemeCcw => "animate-arc-theme-in-ccw",
            _ => "animate-arc-blur-swap",
        };
    }

    private static string ExitClassFor(ArcSwapMode mode, bool full)
    {
        if (!full) return "animate-arc-fade-out";
        return mode switch
        {
            ArcSwapMode.Pop => "animate-arc-icon-exit",
            ArcSwapMode.ArrowOut => "animate-arc-arrow-out",
            ArcSwapMode.ArrowIn => "animate-arc-icon-exit",
            ArcSwapMode.ThemeCw => "animate-arc-theme-out-cw",
            ArcSwapMode.ThemeCcw => "animate-arc-theme-out-ccw",
            _ => "animate-arc-blur-exit",
        };
    }
}

/// <summary>
/// P5 SpringWidth: faithful AwAUI port of AtomUI.Arc's <c>SpringSizeDecorator</c> (Width axis).
/// Smoothly springs width via <see cref="SpringSolver"/> + imperative <c>SetStyleOverride</c>
/// (zero per-frame DOM rebuilds, default <see cref="ArcSpring.Morph"/>) with velocity
/// preservation when <see cref="ContentKey"/> changes, never animating on initial mount or passive resizes,
/// and releasing width back to intrinsic <c>auto</c> once settled.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Frame timer is disposed in Component.OnUnmount.")]
public sealed partial class ArcSpringWidth : Component
{

    private Ref<Element> _outerRef => field ??= new();
    private Ref<Element> _innerRef => field ??= new();
    private State<bool> _animating => field ??= new(false);

    private Action? _stepAction;
    private UIClock? _clock;
    private IDisposable? _frameTimer;
    private Action? _onSettled;
    private SpringSpec _springSpec;
    private TimeSpan _springStart;
    private double _springX0;
    private double _springV0;
    private double _currentWidth;
    private double _targetWidth;
    private double _velocity;
    private int _buildCount;

    private string? _lastKey;
    private double _lastNaturalWidth;

    // SwapContent mode: the blur-swap layers are mounted by the first key change, not up front
    private bool _swapMounted;
    private Node? _lastSwapContent;
    private string? _swapSeedKey;
    private Node? _swapSeedContent;

    /// <summary>Identity key that triggers a spring width transition whenever it changes after mount.</summary>
    public string ContentKey { get; set; } = "";

    /// <summary>Spring preset when width grows (defaults to <see cref="ArcSpring.Morph"/>).</summary>
    public ArcSpring Spring { get; set; } = ArcSpring.Morph;

    /// <summary>Optional spring preset when width shrinks; defaults to <see cref="Spring"/>.</summary>
    public ArcSpring? ShrinkSpring { get; set; }

    public string? Class { get; set; }
    public NodeList? Children { get; set; }

    /// <summary>
    /// Content that blur-swaps whenever <see cref="ContentKey"/> changes; used instead of <see cref="Children"/>.
    /// Until the first change it renders directly inside the outer element, without the measuring and
    /// <see cref="ArcBlurSwap"/> layers, so labels that never change stay two elements deep.
    /// </summary>
    public Node? SwapContent { get; set; }

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _frameTimer is not null;

    protected override void OnUnmount()
    {
        StopSpring();
        _swapMounted = false;
        _lastSwapContent = null;
        _swapSeedKey = null;
        _swapSeedContent = null;
        _stepAction = null;
        _lastKey = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        string key = ContentKey ?? "";
        var spring = Spring;
        var shrinkSpring = ShrinkSpring;

        UseEffect(() =>
        {
            if (_lastKey is null)
            {
                _lastKey = key;
                Root?.RequestAfterLayout(() =>
                {
                    if (!IsMounted) return;
                    double w = MeasureInnerWidth();
                    if (w > 0.5)
                    {
                        _lastNaturalWidth = w;
                    }
                });
                return null;
            }

            if (string.Equals(_lastKey, key, StringComparison.Ordinal))
            {
                return null;
            }
            _lastKey = key;

            var motion = ArcThemeManager.Peek().MotionLevel;
            var clock = Root?.Clock;
            SampleRunningSpring();
            double fromW = _animating.Peek()
                ? _currentWidth
                : (_lastNaturalWidth > 0.5 ? _lastNaturalWidth : MeasureInnerWidth());

            if (motion != ArcMotionLevel.Full || clock is null || fromW <= 0.5)
            {
                StopSpring();
                ClearWidthOverride();
                _animating.Value = false;
                Root?.RequestAfterLayout(() =>
                {
                    if (!IsMounted) return;
                    double w = MeasureInnerWidth();
                    if (w > 0.5) _lastNaturalWidth = w;
                });
                return null;
            }

            if (!_animating.Peek())
            {
                _currentWidth = fromW;
                _targetWidth = fromW;
                _velocity = 0.0;
            }
            ApplyWidthOverride(_currentWidth);
            _animating.Value = true;

            bool cancelled = false;
            Root?.RequestAfterLayout(() =>
            {
                if (cancelled || !IsMounted) return;
                double targetW = MeasureInnerWidth();
                if (targetW <= 0.5 || Math.Abs(targetW - fromW) < 0.75)
                {
                    if (targetW > 0.5) _lastNaturalWidth = targetW;
                    StopSpring();
                    ClearWidthOverride();
                    _animating.Value = false;
                    return;
                }

                _lastNaturalWidth = targetW;
                var effectiveSpring = targetW < fromW && shrinkSpring.HasValue ? shrinkSpring.Value : spring;
                StartSpring(Root?.Clock, targetW, ArcMotionPresets.Get(effectiveSpring), () =>
                {
                    if (!cancelled && IsMounted)
                    {
                        ClearWidthOverride();
                        _animating.Value = false;
                    }
                });
            });

            return () => { cancelled = true; };
        }, key, spring, shrinkSpring);

        var motion = ArcThemeManager.MotionLevel;
        bool animating = _animating.Value;

        // Zero-frame-flash width lock: on the exact frame ContentKey changes (before UseEffect fires),
        // immediately hold the previously measured natural width so layout NEVER jumps to the new width
        // for 1 frame and snaps back!
        bool keyChanged = _lastKey is not null
            && !string.Equals(_lastKey, key, StringComparison.Ordinal);
        bool holdPrevWidth = !animating && keyChanged && motion == ArcMotionLevel.Full && _lastNaturalWidth > 0.5;
        bool lockWidth = animating || holdPrevWidth;
        double effectiveWidth = animating ? _currentWidth : _lastNaturalWidth;

        Node content;
        if (SwapContent is { } swapContent)
        {
            if (!_swapMounted && keyChanged && motion != ArcMotionLevel.Off)
            {
                _swapMounted = true;
                _swapSeedKey = _lastKey;
                _swapSeedContent = _lastSwapContent;
            }
            _lastSwapContent = swapContent;
            content = _swapMounted
                ? MeasuredLayer([new ArcBlurSwap
                {
                    ContentKey = key,
                    Mode = ArcSwapMode.BlurSwap,
                    Content = swapContent,
                    SeedKey = _swapSeedKey,
                    SeedContent = _swapSeedContent,
                }])
                : swapContent;
        }
        else
        {
            content = MeasuredLayer(Children ?? new NodeList());
        }

        var outer = new Span
        {
            Ref = _outerRef,
            Class = ArcParts.Cn("relative inline-flex items-center justify-center whitespace-nowrap", Class),
            Style = lockWidth
                ? FormattableString.Invariant($"width: {Math.Max(0.0, effectiveWidth):0.##}px;")
                : null,
            Children = [content],
        };
        outer.Attributes["data-slot"] = "arc-spring-width";
        if (lockWidth)
        {
            outer.Attributes["data-animating"] = "true";
        }
        return outer;
    }

    private Span MeasuredLayer(NodeList children) => new()
    {
        Ref = _innerRef,
        Class = "inline-flex items-center justify-center whitespace-nowrap shrink-0",
        Children = children,
    };

    private void SampleRunningSpring()
    {
        if (_frameTimer is not null && _clock is not null)
        {
            double elapsed = Math.Max(0.0, (_clock.Now - _springStart).TotalSeconds);
            var (dx, v) = SpringSolver.Evaluate(_springSpec, _springX0, _springV0, elapsed);
            _currentWidth = _targetWidth + dx;
            _velocity = v;
        }
    }

    private void StartSpring(UIClock? clock, double target, SpringSpec spec, Action onSettled)
    {
        if (clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            StopSpring();
            _currentWidth = target;
            _targetWidth = target;
            _velocity = 0.0;
            onSettled();
            return;
        }

        SampleRunningSpring();
        if (Math.Abs(_currentWidth - target) < 1e-4 && Math.Abs(_velocity) < 1e-3)
        {
            StopSpring();
            _currentWidth = target;
            _targetWidth = target;
            _velocity = 0.0;
            onSettled();
            return;
        }

        StopSpring();
        _clock = clock;
        _springSpec = spec;
        _targetWidth = target;
        _springX0 = _currentWidth - target;
        _springV0 = _velocity;
        _springStart = clock.Now;
        _onSettled = onSettled;
        ScheduleNextFrame();
    }

    private void ScheduleNextFrame()
    {
        if (!IsMounted || _clock is null) return;
        _stepAction ??= StepSpring;
        _frameTimer = _clock.ScheduleFrame(_stepAction);
    }

    private void StepSpring()
    {
        _frameTimer = null;
        if (!IsMounted || _clock is null)
        {
            StopSpring();
            return;
        }

        double elapsed = Math.Max(0.0, (_clock.Now - _springStart).TotalSeconds);
        var (dx, v) = SpringSolver.Evaluate(_springSpec, _springX0, _springV0, elapsed);
        if ((Math.Abs(dx) < 0.002 && Math.Abs(v) < 0.01) || elapsed > 8.0)
        {
            var settled = _onSettled;
            StopSpring();
            _currentWidth = _targetWidth;
            _velocity = 0.0;
            ApplyWidthOverride(_targetWidth);
            settled?.Invoke();
            return;
        }

        _currentWidth = _targetWidth + dx;
        _velocity = v;
        ApplyWidthOverride(_currentWidth);
        ScheduleNextFrame();
    }

    private void StopSpring()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _clock = null;
        _onSettled = null;
    }

    private void ApplyWidthOverride(double width)
    {
        _outerRef.Current?.SetStyleOverride("width", FormattableString.Invariant($"{Math.Max(0.0, width):0.##}px"));
    }

    private void ClearWidthOverride()
    {
        _outerRef.Current?.SetStyleOverride("width", null);
    }

    private double MeasureInnerWidth()
    {
        // Without the measuring layer the outer element is never width-locked, so its own width is the natural width
        if ((_innerRef.Current ?? _outerRef.Current) is not { IsAttached: true } el) return 0;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        return rect.IsFinite ? rect.Width : 0;
    }
}

/// <summary>
/// P15 StrokeDraw: renders an SVG path (24x24 Lucide coordinates) with an animated stroke-draw sweep
/// on a retained <see cref="DrawingSurface"/> driven by <see cref="UIClock"/> + <see cref="SpringSolver"/>
/// with zero per-frame DOM rebuilds.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Frame timer is disposed in Component.OnUnmount.")]
public sealed partial class ArcStrokeDraw : Component
{

    private Ref<Element> _surfaceRef => field ??= new();
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action? _stepAction;
    private UIClock? _clock;
    private IDisposable? _frameTimer;

    private SpringSpec _springSpec;
    private TimeSpan _springStart;
    private double _springX0;
    private double _springV0;
    private double _progress;
    private double _velocity;
    private bool _started;

    private string? _cachedPathData;
    private float _cachedSize;
    private VectorPath? _cachedVectorPath;
    private DisplayList? _cachedCompleteList;
    private float _cachedTotalLen = 1f;
    private Color _strokeColor;
    private float _strokeWidth = 2.0f;
    private Color _lastBuiltColor;
    private float _lastBuiltStrokeWidth = float.NaN;
    private int _paintVersion;
    private int _buildCount;
    private int _paintCount;

    /// <summary>SVG path data in a 24x24 viewBox (e.g. Check = "M20 6 9 17l-5-5").</summary>
    public string PathData { get; set; } = "";

    /// <summary>Rendered square size in logical pixels.</summary>
    public float Size { get; set; } = 14f;

    /// <summary>Stroke width in logical pixels.</summary>
    public float StrokeWidth { get; set; } = 2.0f;

    /// <summary>Stroke color; defaults to <see cref="ArcDesignTokens.ControlGlyph"/>.</summary>
    public Color? StrokeColor { get; set; }

    /// <summary>Spring preset for the stroke draw-in.</summary>
    public ArcSpring Spring { get; set; } = ArcSpring.Snappy;

    public string? Class { get; set; }

    internal int BuildCount => _buildCount;
    internal int PaintCount => _paintCount;
    internal bool IsAnimating => _frameTimer is not null;
    internal double Progress => _progress;

    protected override void OnUnmount()
    {
        StopLoop();
        _cachedVectorPath = null;
        _cachedCompleteList = null;
        _cachedPathData = null;
        _drawDelegate = null;
        _stepAction = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        var color = StrokeColor ?? ArcThemeManager.Tokens.ControlGlyph;
        var pathData = PathData ?? "";
        var spring = Spring;
        float size = Size;
        float strokeWidth = StrokeWidth;

        if (!_started)
        {
            _progress = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full ? 0.0 : 1.0;
        }

        UseEffect(() =>
        {
            _started = true;
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full && Root?.Clock is { } clock)
            {
                StartDrawSpring(clock, ArcMotionPresets.Get(spring));
            }
            else
            {
                StopLoop();
                _progress = 1.0;
                _velocity = 0.0;
                InvalidateSurfacePaint();
            }
            return null;
        }, pathData, spring);

        bool geometryChanged = !string.Equals(_cachedPathData, pathData, StringComparison.Ordinal)
            || Math.Abs(_cachedSize - size) > 0.01f;
        if (geometryChanged)
        {
            _cachedPathData = pathData;
            _cachedSize = size;
            var contours = ArcPathMorph.ParseAndResample(pathData, 24);
            float scale = size / 24f;
            _cachedTotalLen = Math.Max(1f, ArcPathMorph.TotalLength(contours, scale));
            _cachedVectorPath = ArcPathMorph.InterpolateToPath(contours, contours, 0, scale);
            _cachedCompleteList = null;
        }

        _strokeColor = color;
        _strokeWidth = strokeWidth;

        if (geometryChanged || _lastBuiltColor != color || !_lastBuiltStrokeWidth.Equals(strokeWidth))
        {
            _lastBuiltColor = color;
            _lastBuiltStrokeWidth = strokeWidth;
            _cachedCompleteList = null;
            _paintVersion++;
        }

        _drawDelegate ??= PaintSurface;
        return new DrawingSurface(_drawDelegate)
        {
            Key = "arc-stroke-draw-surface",
            Ref = _surfaceRef,
            Width = size,
            Height = size,
            PaintVersion = _paintVersion,
            AlwaysRepaint = false,
            ClipToBounds = true,
            Class = ArcParts.Cn("shrink-0 pointer-events-none", Class),
        };
    }

    private void StartDrawSpring(UIClock clock, SpringSpec spec)
    {
        StopLoop();
        _clock = clock;
        _springSpec = spec;
        _progress = 0.0;
        _velocity = 0.0;
        _springX0 = -1.0;
        _springV0 = 0.0;
        _springStart = clock.Now;
        InvalidateSurfacePaint();
        ScheduleNextFrame();
    }

    private void ScheduleNextFrame()
    {
        if (!IsMounted || _clock is null) return;
        _stepAction ??= StepSpring;
        _frameTimer = _clock.ScheduleFrame(_stepAction);
    }

    private void StepSpring()
    {
        _frameTimer = null;
        if (!IsMounted || _clock is null)
        {
            StopLoop();
            return;
        }

        double elapsed = Math.Max(0.0, (_clock.Now - _springStart).TotalSeconds);
        var (dx, v) = SpringSolver.Evaluate(_springSpec, _springX0, _springV0, elapsed);
        if ((Math.Abs(dx) < 0.002 && Math.Abs(v) < 0.01) || elapsed > 8.0)
        {
            _progress = 1.0;
            _velocity = 0.0;
            StopLoop();
            InvalidateSurfacePaint();
            return;
        }

        _progress = 1.0 + dx;
        _velocity = v;
        InvalidateSurfacePaint();
        ScheduleNextFrame();
    }

    private void StopLoop()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _clock = null;
    }

    private void InvalidateSurfacePaint()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        var vectorPath = _cachedVectorPath;
        if (vectorPath is null) return;

        double p = Math.Clamp(_progress, 0.0, 1.0);
        float drawn = (float)(_cachedTotalLen * p);
        if (drawn <= 0.01f) return;

        var dc = ctx.DrawingContext;
        bool hasOffset = ctx.ContentBox.X != 0f || ctx.ContentBox.Y != 0f;
        if (hasOffset)
        {
            dc.Save();
            dc.Translate(ctx.ContentBox.X, ctx.ContentBox.Y);
        }

        try
        {
            if (p >= 0.995)
            {
                if (_cachedCompleteList is null)
                {
                    using var rec = new DrawingContext(16);
                    rec.StrokePath(vectorPath, _strokeColor, new Stroke(_strokeWidth, StrokeCap.Round, StrokeJoin.Round));
                    _cachedCompleteList = rec.Finish();
                }
                dc.DrawDisplayList(_cachedCompleteList);
            }
            else
            {
                float gap = _cachedTotalLen + 4f;
                var stroke = new Stroke(_strokeWidth, StrokeCap.Round, StrokeJoin.Round, dashes: [drawn, gap], dashOffset: 0f);
                dc.StrokePath(vectorPath, _strokeColor, stroke);
            }
        }
        finally
        {
            if (hasOffset)
            {
                dc.Restore();
            }
        }
    }
}

/// <summary>
/// P6 SpringSizeDisclosure: faithful port of AtomUI.Arc's <c>SpringSizeDecorator</c> (Height mode).
/// Collapses to literally 0px (unmounted content) when closed and settled, and springs real numeric
/// height via <see cref="SpringSolver"/> + imperative <c>SetStyleOverrides</c> (zero per-frame DOM rebuilds,
/// default <see cref="ArcSpring.Smooth"/>) with velocity preservation when opening or closing — avoiding
/// CSS Grid <c>0fr</c> discrete/intrinsic-height issues.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Frame timer is disposed in Component.OnUnmount.")]
public sealed partial class ArcSpringDisclosure : Component
{

    private Ref<Element> _outerRef => field ??= new();
    private Ref<Element> _innerRef => field ??= new();
    private State<bool> _mounted => field ??= new(false);
    private State<bool> _animating => field ??= new(false);
    private KeyValuePair<string, string>[] _styleBuf => field ??= new KeyValuePair<string, string>[2];

    private Action? _stepAction;
    private UIClock? _clock;
    private IDisposable? _frameTimer;
    private Action? _onSettled;
    private SpringSpec _springSpec;
    private TimeSpan _springStart;
    private double _springX0;
    private double _springV0;
    private double _currentHeight;
    private double _targetHeight;
    private double _velocity;
    private int _buildCount;

    private bool _initialized;
    private bool _wasOpen;
    private double _lastNaturalHeight = 40.0;

    /// <summary>Whether the disclosure panel is expanded.</summary>
    public bool IsOpen { get; set; }

    /// <summary>Spring preset used for expand/collapse (defaults to <see cref="ArcSpring.Smooth"/>).</summary>
    public ArcSpring Spring { get; set; } = ArcSpring.Smooth;

    public string? Class { get; set; }
    public NodeList? Children { get; set; }

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _frameTimer is not null;

    protected override void OnUnmount()
    {
        StopSpring();
        _stepAction = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        bool open = IsOpen;
        var spring = Spring;

        bool storedMounted = _mounted.Value;
        bool storedAnimating = _animating.Value;
        bool isStartingOpen = _initialized && open && !storedMounted
            && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full
            && Root?.Clock is not null;

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _wasOpen = open;
                _mounted.Value = open;
                _animating.Value = false;
                if (!open)
                {
                    StopSpring();
                    _currentHeight = 0.0;
                    _targetHeight = 0.0;
                    _velocity = 0.0;
                }
                return null;
            }

            if (open == _wasOpen)
            {
                return null;
            }
            _wasOpen = open;

            var motion = ArcThemeManager.Peek().MotionLevel;
            var clock = Root?.Clock;

            if (motion != ArcMotionLevel.Full || clock is null)
            {
                StopSpring();
                ClearHeightOverrides();
                _animating.Value = false;
                _mounted.Value = open;
                return null;
            }

            if (open)
            {
                SampleRunningSpring();
                if (!_animating.Peek())
                {
                    _currentHeight = 0.0;
                    _targetHeight = 0.0;
                    _velocity = 0.0;
                }
                _mounted.Value = true;
                _animating.Value = true;

                bool cancelled = false;
                Root?.RequestAfterLayout(() =>
                {
                    if (cancelled || !IsMounted || !IsOpen) return;
                    double target = _innerRef.Current is { IsAttached: true } el
                        ? (el.BoundingRect.Height > 0f ? el.BoundingRect.Height : el.GetBoundingClientRect().Height)
                        : 0;
                    if (target > 0.5)
                    {
                        _lastNaturalHeight = target;
                        StartSpring(Root?.Clock, target, ArcMotionPresets.Get(spring), () =>
                        {
                            if (!cancelled && IsMounted && IsOpen)
                            {
                                ClearHeightOverrides();
                                _animating.Value = false;
                            }
                        });
                    }
                    else
                    {
                        StopSpring();
                        ClearHeightOverrides();
                        _animating.Value = false;
                    }
                });

                return () => { cancelled = true; };
            }
            else
            {
                SampleRunningSpring();
                double currentH = _animating.Peek()
                    ? _currentHeight
                    : (_innerRef.Current is { IsAttached: true } el
                        ? (el.BoundingRect.Height > 0f ? el.BoundingRect.Height : el.GetBoundingClientRect().Height)
                        : _lastNaturalHeight);

                if (currentH > 0.5)
                {
                    _lastNaturalHeight = Math.Max(_lastNaturalHeight, currentH);
                    if (!_animating.Peek())
                    {
                        _currentHeight = currentH;
                        _targetHeight = currentH;
                        _velocity = 0.0;
                    }
                    _animating.Value = true;

                    bool cancelled = false;
                    StartSpring(clock, 0.0, ArcMotionPresets.Get(spring), () =>
                    {
                        if (!cancelled && IsMounted && !IsOpen)
                        {
                            ClearHeightOverrides();
                            _animating.Value = false;
                            _mounted.Value = false;
                        }
                    });
                    return () => { cancelled = true; };
                }

                StopSpring();
                ClearHeightOverrides();
                _animating.Value = false;
                _mounted.Value = false;
                return null;
            }
        }, open, spring);

        bool mounted = _initialized ? storedMounted : open;
        bool animating = (_initialized ? storedAnimating : false) || isStartingOpen;

        if (!mounted && !open)
        {
            return new Fragment([]);
        }

        var inner = new Div
        {
            Ref = _innerRef,
            Class = "w-full",
            Children = Children ?? [],
        };

        if (animating)
        {
            double clampedH = isStartingOpen ? 0.0 : Math.Max(0.0, _currentHeight);
            double fadeDenom = Math.Max(1.0, Math.Min(_lastNaturalHeight, 44.0));
            double opacity = Math.Clamp(clampedH / fadeDenom, 0.0, 1.0);
            var clip = new Div
            {
                Ref = _outerRef,
                Class = ArcParts.Cn("w-full overflow-hidden", Class),
                Style = FormattableString.Invariant($"height: {clampedH:0.##}px; opacity: {opacity:0.###};"),
                Children = [inner],
            };
            clip.Attributes["data-slot"] = "arc-disclosure";
            clip.Attributes["data-state"] = open ? "open" : "closed";
            return clip;
        }

        var rest = new Div
        {
            Ref = _outerRef,
            Class = ArcParts.Cn("w-full", Class),
            Children = [inner],
        };
        rest.Attributes["data-slot"] = "arc-disclosure";
        rest.Attributes["data-state"] = "open";
        return rest;
    }

    private void SampleRunningSpring()
    {
        if (_frameTimer is not null && _clock is not null)
        {
            double elapsed = Math.Max(0.0, (_clock.Now - _springStart).TotalSeconds);
            var (dx, v) = SpringSolver.Evaluate(_springSpec, _springX0, _springV0, elapsed);
            _currentHeight = _targetHeight + dx;
            _velocity = v;
        }
    }

    private void StartSpring(UIClock? clock, double target, SpringSpec spec, Action onSettled)
    {
        if (clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            StopSpring();
            _currentHeight = target;
            _targetHeight = target;
            _velocity = 0.0;
            onSettled();
            return;
        }

        SampleRunningSpring();
        if (Math.Abs(_currentHeight - target) < 1e-4 && Math.Abs(_velocity) < 1e-3)
        {
            StopSpring();
            _currentHeight = target;
            _targetHeight = target;
            _velocity = 0.0;
            onSettled();
            return;
        }

        StopSpring();
        _clock = clock;
        _springSpec = spec;
        _targetHeight = target;
        _springX0 = _currentHeight - target;
        _springV0 = _velocity;
        _springStart = clock.Now;
        _onSettled = onSettled;
        ApplyHeightOverrides(_currentHeight);
        ScheduleNextFrame();
    }

    private void ScheduleNextFrame()
    {
        if (!IsMounted || _clock is null) return;
        _stepAction ??= StepSpring;
        _frameTimer = _clock.ScheduleFrame(_stepAction);
    }

    private void StepSpring()
    {
        _frameTimer = null;
        if (!IsMounted || _clock is null)
        {
            StopSpring();
            return;
        }

        double elapsed = Math.Max(0.0, (_clock.Now - _springStart).TotalSeconds);
        var (dx, v) = SpringSolver.Evaluate(_springSpec, _springX0, _springV0, elapsed);
        if ((Math.Abs(dx) < 0.002 && Math.Abs(v) < 0.01) || elapsed > 8.0)
        {
            var settled = _onSettled;
            StopSpring();
            _currentHeight = _targetHeight;
            _velocity = 0.0;
            ApplyHeightOverrides(_targetHeight);
            settled?.Invoke();
            return;
        }

        _currentHeight = _targetHeight + dx;
        _velocity = v;
        ApplyHeightOverrides(_currentHeight);
        ScheduleNextFrame();
    }

    private void StopSpring()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _clock = null;
        _onSettled = null;
    }

    private void ApplyHeightOverrides(double height)
    {
        if (_outerRef.Current is not { } el) return;
        double clampedH = Math.Max(0.0, height);
        double fadeDenom = Math.Max(1.0, Math.Min(_lastNaturalHeight, 44.0));
        double opacity = Math.Clamp(clampedH / fadeDenom, 0.0, 1.0);
        _styleBuf[0] = new KeyValuePair<string, string>("height", FormattableString.Invariant($"{clampedH:0.##}px"));
        _styleBuf[1] = new KeyValuePair<string, string>("opacity", FormattableString.Invariant($"{opacity:0.###}"));
        el.SetStyleOverrides(_styleBuf);
    }

    private void ClearHeightOverrides()
    {
        if (_outerRef.Current is not { } el) return;
        el.SetStyleOverride("height", null);
        el.SetStyleOverride("opacity", null);
    }
}

/// <summary>
/// Endlessly rotating loading glyph (<see cref="ArcIcons.LoaderCircle"/> unless <see cref="Icon"/> is set). The rotation
/// runs on the compositor through <see cref="ArcAmbientMotion"/>, so a visible spinner costs no style, layout or repaint
/// per frame, and every spinner in a window turns in phase. It keeps turning at every motion level.
/// </summary>
public sealed partial class ArcSpinner : Component
{
    private Ref<Element> _glyphRef => field ??= new();

    /// <summary>Glyph to rotate; defaults to <see cref="ArcIcons.LoaderCircle"/>.</summary>
    public AwAUI.Svg.SvgDocument? Icon { get; set; }

    /// <summary>Classes for the glyph; defaults to <c>size-4 shrink-0 pointer-events-none</c>.</summary>
    public string? Class { get; set; }

    /// <summary>How the glyph appears when it mounts; played on the compositor together with the rotation.</summary>
    public ArcAmbientEntrance Entrance { get; set; }

    /// <summary>Additional attributes forwarded to the glyph element.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        UseEffect(() => ArcAmbientMotion.Attach(Root, _glyphRef, ArcAmbientEffect.Spin, Entrance) is { } loop ? loop.Dispose : null);

        var glyph = Class is null
            ? ArcParts.Glyph(Icon ?? ArcIcons.LoaderCircle)
            : ArcParts.Glyph(Icon ?? ArcIcons.LoaderCircle, Class);
        glyph.Ref = _glyphRef;
        glyph.Attributes["data-slot"] = "arc-spinner";
        if (Rest is { Count: > 0 })
        {
            glyph.MergeAttributes(Rest);
        }
        return glyph;
    }
}

/// <summary>
/// P14 RollingDigits: splits a formatted number string via <see cref="ArcFormatting.ToParts"/> and renders
/// each numeric digit inside a vertical 0..9 odometer reel transitioning on Arc's Smooth spring.
/// </summary>
public sealed partial class ArcRollingDigits : Component
{
    private const string ReelText = "0\n1\n2\n3\n4\n5\n6\n7\n8\n9";
    private static readonly string[] s_digitTransforms =
    [
        "transform: translateY(0%);",
        "transform: translateY(-10%);",
        "transform: translateY(-20%);",
        "transform: translateY(-30%);",
        "transform: translateY(-40%);",
        "transform: translateY(-50%);",
        "transform: translateY(-60%);",
        "transform: translateY(-70%);",
        "transform: translateY(-80%);",
        "transform: translateY(-90%);",
    ];

    private Ref<Element>? _reelRef;

    public string Text { get; set; } = "0";
    public string? Class { get; set; }

    protected override Node Build()
    {
        var parts = ArcFormatting.ToParts(Text ?? "0", CultureInfo.InvariantCulture);
        var nodes = new NodeList(parts.Count);
        // Timers and accessible values stay current. Only skip the transform
        // transition when this update cannot be seen.
        var reelRef = DemoViewport.Enabled ? _reelRef ??= new() : null;
        bool hidden = reelRef is not null && Root is { } root && DemoViewport.IsOffscreen(root, reelRef.Current);
        string reelClass = hidden
            ? "block text-center whitespace-pre leading-[1.15]"
            : "arc-digit-reel block text-center whitespace-pre leading-[1.15]";

        for (int i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            if (part.Kind == FormattedPartKind.Digit && part.Text.Length == 1 && part.Text[0] is >= '0' and <= '9')
            {
                int digit = part.Text[0] - '0';
                nodes.Add(new Span
                {
                    Key = $"d-{parts.Count - i}",
                    Class = "inline-block h-[1.15em] overflow-hidden align-bottom",
                    Children =
                    [
                        // The whole 0..9 reel is one text element, one digit per line
                        new UIText(ReelText)
                        {
                            Class = reelClass,
                            Style = s_digitTransforms[digit],
                        },
                    ],
                });
            }
            else
            {
                nodes.Add(new Span
                {
                    Key = $"lit-{i}-{part.Text}",
                    Class = "inline-block leading-none",
                    Children = [new UIText(part.Text)],
                });
            }
        }

        return new Span
        {
            Ref = reelRef,
            Class = ArcParts.Cn("inline-flex items-baseline tabular-nums", Class),
            Children = nodes,
        };
    }
}
