using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// One span of the trace shown by <see cref="ObservabilityTrace"/>. <see cref="StartMs"/> and <see cref="DurationMs"/> are in
/// milliseconds. Spans are ordered as a tree by <see cref="ParentId"/>, then by start.
/// </summary>
/// <param name="Id">Unique id of the span.</param>
/// <param name="Name">Operation name shown in the waterfall (e.g. "payments.charge").</param>
/// <param name="Service">Id of the service that ran the span (matches <see cref="TraceService.Id"/>).</param>
/// <param name="StartMs">Start in milliseconds from the trace start.</param>
/// <param name="DurationMs">Duration in milliseconds.</param>
/// <param name="ParentId">Id of the calling span; null for the root.</param>
/// <param name="Error">Short badge text for a failed span (e.g. "503"). An empty string fails the span with
/// <see cref="ObservabilityTraceLabels.Error"/> as its badge (the same as <paramref name="Failed"/>).</param>
/// <param name="Slow">Marks the span to highlight; otherwise the span with the most time of its own is picked.</param>
/// <param name="Failed">Marks the span as failed without a custom badge text (error: true).</param>
public sealed record TraceSpan(
    string Id,
    string Name,
    string Service,
    double StartMs,
    double DurationMs,
    string? ParentId = null,
    string? Error = null,
    bool Slow = false,
    bool Failed = false)
{
    /// <summary>True when the span failed (<see cref="Failed"/> or any <see cref="Error"/> text).</summary>
    public bool IsFailed => Failed || Error is not null;
}

/// <summary>Name and mark of one service in the <see cref="ObservabilityTrace"/> service map.</summary>
/// <param name="Id">Service id referenced by <see cref="TraceSpan.Service"/>.</param>
/// <param name="Label">Name shown under the node.</param>
/// <param name="Icon">SVG path data on a 24 by 24 viewBox painted in <paramref name="Color"/>, inline <c>&lt;svg&gt;</c> markup,
/// or an image URL / file / resource for a full color logo.</param>
/// <param name="Color">Color of the icon (and of the service dot in the waterfall).</param>
/// <param name="Detail">Replaces the hover tag text of the service.</param>
public sealed record TraceService(
    string Id,
    string Label,
    string? Icon = null,
    Color? Color = null,
    string? Detail = null)
{
    /// <summary>Any node used as the mark instead of <see cref="Icon"/> (rendered at 16 by 16 over the node).</summary>
    public Node? IconContent { get; init; }
}

/// <summary>Words shown by <see cref="ObservabilityTrace"/>.</summary>
/// <param name="Slow">Word before the slow span's duration.</param>
/// <param name="Error">Badge text for a span that failed without its own text.</param>
/// <param name="Spans">Word after the span count in the header.</param>
/// <param name="Services">Word after the service count in the header.</param>
public sealed record ObservabilityTraceLabels(
    string Slow = "Slow",
    string Error = "Error",
    string Spans = "spans",
    string Services = "services")
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ObservabilityTraceLabels FromLocalization(AwAUI.Localization.LocalizationManager localization)
    {
        System.ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ObservabilityTraceLabels ResolveCached(AwAUI.Localization.LocalizationManager localization) =>
        FromLocalization(localization);

    private static ObservabilityTraceLabels CreateLocalized(AwAUI.Localization.LocalizationManager localization)
    {
        System.ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new ObservabilityTraceLabels();
        return new ObservabilityTraceLabels(
            ArcLocalization.Text(localization, "arc.ObservabilityTrace.Slow", d.Slow),
            ArcLocalization.Text(localization, "arc.ObservabilityTrace.Error", d.Error),
            ArcLocalization.Text(localization, "arc.ObservabilityTrace.Spans", d.Spans),
            ArcLocalization.Text(localization, "arc.ObservabilityTrace.Services", d.Services));
    }
}

/// <summary>
/// An animated distributed trace illustration. A playhead sweeps the trace and the waterfall builds itself span by span:
/// rows slide in as their span starts, bars grow in the accent while they run and settle to neutral when they end, and
/// the trace duration counts up in the header. Beside it a small service map lights up each service as a packet carries
/// the request along its edge. Once the trace completes, the slow span is highlighted with its duration and the path to
/// its service lights up, while a failed span turns red with a badge and a dot on its service. Hovering a span or a
/// service highlights both and shows a short tag (mouse only).
/// <para>
/// The whole story is a pure function of time on a single <see cref="DrawingSurface"/>; the component never rebuilds per
/// frame. The loop runs only while something moves: it stops when paused (after easing to rest), at speed 0, off screen,
/// while the window is hidden, and under reduced motion (which shows the finished trace).
/// </para>
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Frame timer and host subscriptions are disposed in OnUnmount.")]
public sealed partial class ObservabilityTrace : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan s_probeStep = TimeSpan.FromMilliseconds(250);

    /// <summary>Critically damped spring for speed, pause and hover changes.</summary>
    private static readonly SpringSpec s_speedSpring = SpringSpec.FromVisual(0.45, 0.0);

    private static readonly TraceSpan[] s_defaultSpans =
    [
        new("root", "GET /checkout", "gateway", 0, 842),
        new("auth", "auth.verify", "auth", 14, 42, ParentId: "root"),
        new("order", "checkout.create", "checkout", 60, 770, ParentId: "root"),
        new("reserve", "inventory.reserve", "inventory", 78, 118, ParentId: "order"),
        new("query", "SELECT stock", "postgres", 96, 84, ParentId: "reserve"),
        new("charge", "payments.charge", "payments", 202, 520, ParentId: "order"),
        new("email", "email.send", "email", 736, 78, ParentId: "order", Error: "503"),
    ];

    private static readonly TraceService[] s_defaultServices =
    [
        new("gateway", "Gateway"),
        new("auth", "Auth"),
        new("checkout", "Checkout"),
        new("inventory", "Inventory"),
        new("postgres", "Postgres"),
        new("payments", "Payments"),
        new("email", "Email"),
    ];

    private Ref<Element>? _surfaceRef;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Action<Rect, float>? _contentBoxDelegate;
    private Action? _tickDelegate;
    private ServerRackTextCache? _textCache;
    private readonly State<int> _overlayRevision = new(0);

    private Ref<Element> SurfaceRef => _surfaceRef ??= new Ref<Element>();
    private ServerRackTextCache TextCache => _textCache ??= new ServerRackTextCache();

    private ObservabilityTraceModel _model = null!;
    private IReadOnlyList<TraceSpan>? _builtSpans;
    private IReadOnlyList<TraceService>? _builtServices;
    private ObservabilityTraceLabels? _builtLabels;
    private int _modelVersion;

    private int _hoveredRow = -1;
    private int _hoveredService = -1;

    private double _storyTime;
    private double _effectiveSpeed = double.NaN;
    private double _speedVelocity;
    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private int _paintVersion;
    private int _overlayMask = -1;

    private UIHost? _host;
    private Action<AwAUI.Platform.AppLifecycle>? _lifecycleHandler;
    private Action<AwAUI.Platform.WindowState>? _windowStateHandler;
    private bool _hostHidden;

    public ObservabilityTrace()
    {
    }

    /// <summary>The spans of one trace. Defaults to a 7 span checkout trace.</summary>
    public IReadOnlyList<TraceSpan>? Spans { get; set; }

    /// <summary>Names and marks for the service map. Defaults to Gateway, Auth, Checkout, Inventory, Postgres, Payments, Email.
    /// A service without an entry is named after its id.</summary>
    public IReadOnlyList<TraceService>? Services { get; set; }

    /// <summary>Name of the traced request in the header. Defaults to the root span name.</summary>
    public string? Title { get; set; }

    /// <summary>Word before the slow duration, badge text for a failed span without text, and the counts in the header.</summary>
    private ObservabilityTraceLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ObservabilityTraceLabels Labels
    {
        get => _labelsOverride ?? ObservabilityTraceLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Multiplies the pace (default 1). At 1 the trace builds in about 4.6 seconds and the loop takes about 9.5. 0 holds still.</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Holds the diagram still where it is, easing to rest instead of stopping in one frame (default false).</summary>
    public bool Paused { get; set; }

    /// <summary>Color of the playhead, running spans, packets, and the slow span. Defaults to the accent token; errors stay on the danger token.</summary>
    public Color? Accent { get; set; }

    /// <summary>Hides the service map and gives the waterfall the full width (default false).</summary>
    public bool HideMap { get; set; }

    /// <summary>Accessible description of the diagram. Built from the spans, the slow span, and the failures when left out.</summary>
    public string? Label { get; set; }

    /// <summary>Optional visible caption under the diagram.</summary>
    public string? Caption { get; set; }

    /// <summary>Optional rich caption content under the diagram (used instead of <see cref="Caption"/> when set).</summary>
    public Node? CaptionContent { get; set; }

    /// <summary>Optional per-instance motion level override (otherwise the theme's motion level).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Extra classes on the root figure.</summary>
    public string? Class { get; set; }

    /// <summary>Inline styles on the root figure.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override bool PropsEqual(Component other) =>
        other is ObservabilityTrace o
        && ListsEqual(Spans, o.Spans)
        && ListsEqual(Services, o.Services)
        && string.Equals(Title, o.Title, StringComparison.Ordinal)
        && Equals(_labelsOverride, o._labelsOverride)
        && Speed.Equals(o.Speed)
        && Paused == o.Paused
        && Nullable.Equals(Accent, o.Accent)
        && HideMap == o.HideMap
        && string.Equals(Label, o.Label, StringComparison.Ordinal)
        && string.Equals(Caption, o.Caption, StringComparison.Ordinal)
        && ReferenceEquals(CaptionContent, o.CaptionContent)
        && MotionLevelOverride == o.MotionLevelOverride
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && string.Equals(Style, o.Style, StringComparison.Ordinal)
        && AttrsEqual(Rest, o.Rest);

    private static bool AttrsEqual(AttributeDictionary? a, AttributeDictionary? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        foreach (var kv in a)
        {
            if (!b.TryGetValue(kv.Key, out var val) || !Equals(kv.Value, val)) return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ Test hooks

    internal double StoryTime => _storyTime;
    internal double EffectiveSpeed => double.IsNaN(_effectiveSpeed) ? 0.0 : _effectiveSpeed;
    internal bool IsLoopRunning => _timer is not null;
    internal ObservabilityTraceModel Model => EnsureModel();
    internal string? SlowSpanId => EnsureModel() is { SlowRow: >= 0 } m ? m.Rows[m.SlowRow].Span.Id : null;
    internal int HoveredRow => _hoveredRow;
    internal int HoveredService => _hoveredService;

    /// <summary>Advances the story by <paramref name="seconds"/> of story time (tests).</summary>
    internal void Advance(double seconds)
    {
        _storyTime = WrapTime(_storyTime + Math.Max(0.0, seconds));
        InvalidateDiagram();
    }

    private ArcMotionLevel EffectiveMotion => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private bool Animates => EffectiveMotion == ArcMotionLevel.Full;

    private ObservabilityTraceLabels EffectiveLabels =>
        _labelsOverride ?? ObservabilityTraceLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private double TargetSpeed
    {
        get
        {
            double s = double.IsFinite(Speed) ? Math.Clamp(Speed, 0.0, 8.0) : 1.0;
            if (Paused) return 0.0;
            return _hoveredRow >= 0 || _hoveredService >= 0 ? s * 0.5 : s;
        }
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (double.IsNaN(_effectiveSpeed))
        {
            _effectiveSpeed = TargetSpeed;
            // Mounted held still (speed 0 or paused): hold on the finished trace rather than an empty one.
            if (_effectiveSpeed <= 0.0)
            {
                _storyTime = ObservabilityTraceModel.SweepSec + 1.0;
            }
        }
        AttachHost();
        EnsureLoop();
    }

    protected override void OnUnmount()
    {
        StopLoop();
        DetachHost();
        _textCache?.Clear();
        _layoutCache = null;
    }

    private void AttachHost()
    {
        DetachHost();
        if (Root?.Host is not { } host) return;
        _host = host;
        _lifecycleHandler = state =>
        {
            switch (state)
            {
                case AwAUI.Platform.AppLifecycle.Background:
                    SetHostHidden(true);
                    break;
                case AwAUI.Platform.AppLifecycle.Foreground:
                case AwAUI.Platform.AppLifecycle.Active:
                    SetHostHidden(false);
                    break;
            }
        };
        _windowStateHandler = state => SetHostHidden(state == AwAUI.Platform.WindowState.Minimized);
        host.LifecycleChanged += _lifecycleHandler;
        host.WindowStateChanged += _windowStateHandler;
    }

    private void DetachHost()
    {
        if (_host is not null)
        {
            if (_lifecycleHandler is not null) _host.LifecycleChanged -= _lifecycleHandler;
            if (_windowStateHandler is not null) _host.WindowStateChanged -= _windowStateHandler;
        }
        _host = null;
        _lifecycleHandler = null;
        _windowStateHandler = null;
        _hostHidden = false;
    }

    private void SetHostHidden(bool hidden)
    {
        if (_hostHidden == hidden) return;
        _hostHidden = hidden;
        _hasClock = false;
        EnsureLoop();
    }

    // ------------------------------------------------------------------ Render loop

    private bool WantsFrames()
    {
        if (!Animates || _hostHidden) return false;
        double target = TargetSpeed;
        double current = double.IsNaN(_effectiveSpeed) ? target : _effectiveSpeed;
        return target > 0.0 || Math.Abs(current - target) > 0.0005 || Math.Abs(_speedVelocity) > 0.002;
    }

    private void EnsureLoop()
    {
        if (!IsMounted || Root?.Clock is not { } clock) return;
        if (!WantsFrames())
        {
            StopLoop();
            return;
        }
        if (_timer is null)
        {
            _tickDelegate ??= OnTick;
            _timer = clock.Schedule(s_frameStep, _tickDelegate);
        }
    }

    private void StopLoop()
    {
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || Root?.Clock is not { } clock) return;

        if (!WantsFrames())
        {
            StopLoop();
            return;
        }

        // Off screen (or not laid out): don't advance or paint; probe cheaply until it scrolls back.
        if (!IsOnScreen())
        {
            _hasClock = false;
            _tickDelegate ??= OnTick;
            _timer = clock.Schedule(s_probeStep, _tickDelegate);
            return;
        }

        TimeSpan now = clock.Now;
        double dt = _hasClock ? (now - _lastClock).TotalSeconds : 1.0 / 60.0;
        _lastClock = now;
        _hasClock = true;
        dt = Math.Clamp(dt, 0.001, 0.05);

        double target = TargetSpeed;
        if (double.IsNaN(_effectiveSpeed)) _effectiveSpeed = target;
        ArcSpecialParts.StepSpring(ref _effectiveSpeed, ref _speedVelocity, target, dt, s_speedSpring);
        if (_effectiveSpeed < 0.0)
        {
            _effectiveSpeed = 0.0;
            _speedVelocity = Math.Max(0.0, _speedVelocity);
        }

        if (_effectiveSpeed > 0.00005)
        {
            _storyTime = WrapTime(_storyTime + dt * _effectiveSpeed);
            InvalidateDiagram();
            SyncOverlayMask();
        }

        EnsureLoop();
    }

    private static double WrapTime(double t)
    {
        double w = t % ObservabilityTraceModel.LoopSec;
        return w < 0.0 ? w + ObservabilityTraceModel.LoopSec : w;
    }

    private bool IsOnScreen()
    {
        if (_surfaceRef?.Current is not { IsAttached: true } el) return false;
        Rect r = el.GetBoundingClientRect();
        if (!r.IsFinite || r.Width <= 1f || r.Height <= 1f) return false;
        if (Root?.ViewportSize is { Width: > 0f, Height: > 0f } vp)
        {
            if (r.Bottom < -40f || r.Y > vp.Height + 40f || r.Right < -40f || r.X > vp.Width + 40f) return false;
        }
        return true;
    }

    private void InvalidateDiagram()
    {
        _paintVersion++;
        (_surfaceRef?.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    /// <summary>Story time used for painting: the finished, settled trace under reduced motion.</summary>
    private double PaintTime => Animates ? _storyTime : ObservabilityTraceModel.SweepSec + 1.0;

    // ------------------------------------------------------------------ Model

    private static bool ListsEqual<T>(IReadOnlyList<T>? a, IReadOnlyList<T>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        var eq = EqualityComparer<T>.Default;
        for (int i = 0; i < a.Count; i++)
        {
            if (!eq.Equals(a[i], b[i])) return false;
        }
        return true;
    }

    private ObservabilityTraceModel EnsureModel()
    {
        var spans = Spans is { Count: > 0 } ? Spans : s_defaultSpans;
        var services = Services ?? (Spans is { Count: > 0 } ? Array.Empty<TraceService>() : s_defaultServices);
        var labels = EffectiveLabels;
        if (_model is not null
            && ListsEqual(_builtSpans, spans)
            && ListsEqual(_builtServices, services)
            && Equals(_builtLabels, labels))
        {
            _builtSpans = spans;
            _builtServices = services;
            return _model;
        }

        _builtSpans = spans;
        _builtServices = services;
        _builtLabels = labels;
        _model = ObservabilityTraceModel.Build(spans, services, labels);
        _modelVersion++;
        _layoutCache = null;
        _overlayMask = -1;
        if (_hoveredRow >= _model.Rows.Count) _hoveredRow = -1;
        if (_hoveredService >= _model.Services.Count) _hoveredService = -1;
        return _model;
    }

    private string HeaderTitle(ObservabilityTraceModel model)
    {
        if (!string.IsNullOrWhiteSpace(Title)) return Title!;
        for (int i = 0; i < model.Rows.Count; i++)
        {
            if (model.Rows[i].Parent < 0) return model.Rows[i].Span.Name;
        }
        return "Trace";
    }

    /// <summary>The request, the services it crosses, the slow span with its duration, and any failed span with its error.</summary>
    internal string BuildAccessibleLabel()
    {
        var model = EnsureModel();
        if (!string.IsNullOrWhiteSpace(Label)) return Label!;
        var labels = EffectiveLabels;
        var sb = new StringBuilder();
        sb.Append("Distributed trace of ").Append(HeaderTitle(model)).Append(", ")
          .Append(ObservabilityTraceModel.FormatMs(model.TotalMs)).Append(", ")
          .Append(model.Rows.Count.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(labels.Spans);
        if (model.Services.Count > 0)
        {
            sb.Append(" across ").Append(model.Services.Count.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(labels.Services).Append(": ");
            for (int i = 0; i < model.Services.Count; i++)
            {
                if (i > 0) sb.Append(i == model.Services.Count - 1 ? " and " : ", ");
                sb.Append(model.Services[i].Label);
            }
        }
        sb.Append('.');
        if (model.SlowRow >= 0)
        {
            var slow = model.Rows[model.SlowRow];
            sb.Append(' ').Append(labels.Slow).Append(" span: ").Append(slow.Span.Name)
              .Append(" on ").Append(model.Services[slow.Service].Label)
              .Append(", ").Append(slow.DurationText).Append('.');
        }
        for (int i = 0; i < model.Rows.Count; i++)
        {
            var r = model.Rows[i];
            if (!r.Failed) continue;
            sb.Append(' ').Append(r.Span.Name).Append(" on ").Append(model.Services[r.Service].Label)
              .Append(" failed: ").Append(r.Badge).Append('.');
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ Build

    protected override Node Build()
    {
        _ = _overlayRevision.Value;
        _ = _labelsOverride is null ? ObservabilityTraceLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        _ = ArcThemeManager.Tokens;          // repaint on theme changes
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        bool animates = motion == ArcMotionLevel.Full;
        var model = EnsureModel();
        _paintVersion++;

        double speedKey = double.IsFinite(Speed) ? Speed : 1.0;
        UseEffect(() =>
        {
            if (!animates)
            {
                StopLoop();
                SyncOverlayMask();
                InvalidateDiagram();
            }
            else
            {
                EnsureLoop();
            }
            return null;
        }, animates, Paused, speedKey);

        _paintDelegate ??= PaintStage;
        _measureDelegate ??= MeasureStage;
        _contentBoxDelegate ??= OnStageBoxChanged;

        var surface = new DrawingSurface
        {
            Key = "trace-stage",
            Ref = SurfaceRef,
            Class = "block w-full select-none",
            Measure = _measureDelegate,
            Draw = _paintDelegate,
            PaintVersion = _paintVersion,
            LayoutVersion = _modelVersion * 2 + (HideMap ? 1 : 0),
            OnContentBoxChanged = _contentBoxDelegate,
            OnPointerMove = HandlePointerMove,
            OnPointerLeave = HandlePointerLeave,
        };
        surface.Attributes["role"] = "img";
        surface.Attributes["aria-label"] = BuildAccessibleLabel();
        surface.Attributes["data-slot"] = "arc-observability-trace-diagram";

        Node stage = surface;
        if (!HideMap && model.HasOverlayIcons)
        {
            var layers = new NodeList { surface };
            AddIconOverlays(layers, model);
            stage = new Div { Class = "relative w-full", Children = layers };
        }

        var panel = new Div
        {
            Class = "w-full overflow-hidden rounded-surface border border-border bg-surface text-foreground",
            Children = [stage],
        };
        panel.Attributes["data-slot"] = "arc-observability-trace-panel";

        var children = new NodeList { panel };
        if (CaptionContent is not null || !string.IsNullOrEmpty(Caption))
        {
            var caption = new Div
            {
                Class = "mt-3 text-center text-sm leading-relaxed text-secondary",
                Children = [CaptionContent ?? new UIText(Caption!)],
            };
            caption.Attributes["data-slot"] = "arc-observability-trace-caption";
            children.Add(caption);
        }

        var root = new Div { Children = children };
        root.Attributes["role"] = "figure";
        if (!string.IsNullOrEmpty(Style)) root.Style = Style;

        return ArcSpecialParts.Style(
            root,
            "arc-observability-trace",
            "flex w-full flex-col outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }

    /// <summary>Image / node marks are real elements placed over the drawn map at their node positions.</summary>
    private void AddIconOverlays(NodeList layers, ObservabilityTraceModel model)
    {
        var layout = _layoutCache;
        if (layout is null || !layout.ShowMap || layout.NodeCenters.Length != model.Services.Count) return;
        int mask = _overlayMask < 0 ? 0 : _overlayMask;
        for (int i = 0; i < model.Services.Count; i++)
        {
            var svc = model.Services[i];
            if (svc.IconKind is not (ObservabilityTraceIconKind.Image or ObservabilityTraceIconKind.Content)) continue;
            Point c = layout.NodeCenters[i];
            float size = TraceLayout.IconSize;
            bool lit = (mask & (1 << Math.Min(i, 30))) != 0;
            Node content = svc.IconKind == ObservabilityTraceIconKind.Image
                ? new Image
                {
                    Source = svc.ImageSource,
                    Alt = string.Empty,
                    Width = size,
                    Height = size,
                    Class = "block size-full",
                    Style = "object-fit: contain;",
                }
                : svc.Content!;
            var holder = new Div
            {
                Key = "trace-icon-" + svc.Id,
                Class = "pointer-events-none absolute flex items-center justify-center overflow-hidden",
                Style = FormattableString.Invariant(
                    $"left: {c.X - size * 0.5f:0.##}px; top: {c.Y - size * 0.5f:0.##}px; width: {size:0}px; height: {size:0}px; opacity: {(lit ? 1.0 : 0.45):0.##}; transition: opacity 300ms ease;"),
                Children = [content],
            };
            holder.Attributes["aria-hidden"] = "true";
            layers.Add(holder);
        }
    }

    /// <summary>Rebuilds the (few) overlay marks only when a service with one lights up or goes dark.</summary>
    private void SyncOverlayMask()
    {
        var model = _model;
        if (model is null || !model.HasOverlayIcons || HideMap) return;
        double t = PaintTime;
        int mask = 0;
        for (int i = 0; i < model.Services.Count && i < 31; i++)
        {
            if (model.Services[i].IconKind is not (ObservabilityTraceIconKind.Image or ObservabilityTraceIconKind.Content)) continue;
            if (ServiceLitAmount(model.Services[i], t) > 0.5) mask |= 1 << i;
        }
        if (mask != _overlayMask)
        {
            _overlayMask = mask;
            if (IsMounted) _overlayRevision.Update(static v => v + 1);
        }
    }

    private void OnStageBoxChanged(Rect box, float scale)
    {
        var model = _model;
        if (model is null || !model.HasOverlayIcons || HideMap || !IsMounted) return;
        var layout = GetLayout(box.Width);
        if (!ReferenceEquals(layout, _overlayLayout))
        {
            _overlayLayout = layout;
            SyncOverlayMask();
            _overlayRevision.Update(static v => v + 1);
        }
    }

    private TraceLayout? _overlayLayout;

    // ------------------------------------------------------------------ Input

    private void HandlePointerMove(PointerEvent e)
    {
        // Hover tags (and the hover highlight) are for a mouse only; touch shows the same diagram without them.
        if (e.PointerType != AwAUI.Platform.PointerType.Mouse)
        {
            return;
        }
        if (_surfaceRef?.Current is not { IsAttached: true } el || _layoutCache is not { } layout) return;
        Rect rect = el.GetBoundingClientRect();
        var p = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        int row = layout.HitRow(p, _model.Rows.Count);
        int svc = row >= 0 ? -1 : layout.HitService(p);
        SetHover(row, svc);
    }

    private void HandlePointerLeave(PointerEvent _) => SetHover(-1, -1);

    private void SetHover(int row, int service)
    {
        if (row == _hoveredRow && service == _hoveredService) return;
        _hoveredRow = row;
        _hoveredService = service;
        InvalidateDiagram();
        EnsureLoop();
    }
}
