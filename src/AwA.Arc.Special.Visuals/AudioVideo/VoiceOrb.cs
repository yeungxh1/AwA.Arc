using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Glowing fluid voice assistant sphere matching official Arc <c>VoiceOrb</c> 1:1:
/// breathes gently at rest (5.027 s), swells with input level and emits dual concentric ripples while listening,
/// draws in with a 160°/s luminous rim band and centre swirl while thinking, and grows organic 5-harmonic fluid marble
/// lobes pulsing with output level while speaking. Muted while listening desaturates and quiets the sphere.
/// <para>
/// Every state change glides on 10 coupled springs (k=55, c=17, preserving velocity on interruption). The sphere body
/// is rendered from a reused CPU domain-warped Perlin marble texture clipped to a 96-point closed Catmull-Rom cubic
/// Bézier outline inside <see cref="DrawingSurface"/> via <see cref="DrawingSurfaceElement.InvalidatePaint"/> with
/// zero per-frame DOM rebuilds.
/// </para>
/// <para>
/// When <see cref="ShowControls"/> and <see cref="ShowTranscript"/> are both <see langword="false"/>, renders the pure
/// frameless <c>Size × Size</c> orb (1:1 with <c>TKCode.Arc.VoiceOrb</c>) suitable for composing with
/// <see cref="VoiceTranscript"/> and <see cref="VoiceControls"/>. By default both are <see langword="true"/> for
/// standalone studio usage and backwards compatibility.
/// </para>
/// </summary>
public sealed partial class VoiceOrb : Component
{
    private const double PulseHold = 1.5;
    private const double PulseDecay = 0.9;
    private const double DefaultRingThickness = 2.2;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly VoiceOrbState[] s_states = [VoiceOrbState.Idle, VoiceOrbState.Listening, VoiceOrbState.Thinking, VoiceOrbState.Speaking];
    private static readonly (double[] Cos, double[] Sin) s_outlineTrig = BuildOutlineTrig();

    private static (double[] Cos, double[] Sin) BuildOutlineTrig()
    {
        var cos = new double[VoiceOrbModel.Points];
        var sin = new double[VoiceOrbModel.Points];
        for (int i = 0; i < VoiceOrbModel.Points; i++)
        {
            (sin[i], cos[i]) = Math.SinCos(2.0 * Math.PI * i / VoiceOrbModel.Points);
        }
        return (cos, sin);
    }

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<VoiceOrbState> _state = new(VoiceOrbState.Idle);
    private readonly State<bool> _muted = new(false);
    private readonly State<int> _turnIndex = new(0);

    private readonly VoiceOrbModel _model = new();
    private readonly VoiceOrbTexture _texture = new();
    private readonly double[] _radii = new double[VoiceOrbModel.Points];
    private readonly Action<DrawingSurfacePaintContext> _drawOrb;
    private PathBuilder? _outlineBuilder;
    private Action? _stepFrame;

    private Bitmap? _textureBitmap;
    private VectorPath? _outlinePath;
    private (float Radius, double Scale, Color Tint) _haloCacheKey;
    private Paint _cachedHaloPaint;
    private bool _hasCachedHalo;
    private bool _initialized;
    private bool _paletteDirty = true;
    private bool _textureDirty = true;
    private (int Side, double Flow, double Twist, double Band, double BandAngle, double Saturation) _textureInputs = (-1, 0, 0, 0, 0, 0);
    private (Color? Tint, Color? Tint2, Color Accent, bool Dark, float Size) _paletteKey;
    private VoiceOrbTexture.Palette _palette;
    private Color _resolvedTint;
    private Color _resolvedTint2;
    private double _pulse;
    private double _pulseAt = double.NegativeInfinity;
    private IDisposable? _timer;
    private DemoViewport? _viewport;

    /// <summary>Creates a new <see cref="VoiceOrb"/>.</summary>
    public VoiceOrb()
    {
        _drawOrb = PaintOrb;
    }

    // ------------------------------------------------------------------ Public API

    /// <summary>Optional controlled orb state.</summary>
    public VoiceOrbState? State { get; set; }

    /// <summary>Optional explicit microphone input level (0..1); null uses <see cref="LevelSource"/> or simulated speech.</summary>
    public double? InputLevel { get; set; }

    /// <summary>Optional explicit assistant speech output level (0..1); null uses <see cref="PulseOutput"/>, <see cref="LevelSource"/>, or simulated speech.</summary>
    public double? OutputLevel { get; set; }

    /// <summary>Optional controlled mute state (applies while listening).</summary>
    public bool? IsMuted { get; set; }

    /// <summary>Diameter of the orb canvas in logical pixels (default 208; body is ~60 %, rest is halo and ripples).</summary>
    public float Size { get; set; } = 208f;

    /// <summary>Primary tint color; defaults to the theme accent.</summary>
    public Color? Tint { get; set; }

    /// <summary>Secondary tint color for marble veins; defaults to <see cref="DeriveTint2"/> of the primary tint.</summary>
    public Color? Tint2 { get; set; }

    /// <summary>Optional custom audio level source used when explicit levels are not set.</summary>
    public IVoiceOrbLevelSource? LevelSource { get; set; }

    /// <summary>Optional per-state accessible labels (English defaults when null).</summary>
    private VoiceOrbLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public VoiceOrbLabels Labels
    {
        get => _labelsOverride ?? VoiceOrbLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private VoiceOrbLabels EffectiveLabels =>
        _labelsOverride ?? VoiceOrbLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional per-instance motion level override (e.g. for Reduced Motion demos).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Whether the ambient fluid animation runs automatically in Full motion (default true).</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Whether to render the state and mute controls beneath the orb (default true for standalone mode; set false for pure orb).</summary>
    public bool ShowControls { get; set; } = true;

    /// <summary>Whether to show the live caption beneath the orb (default true for standalone mode; set false for pure orb).</summary>
    public bool ShowTranscript { get; set; } = true;

    /// <summary>Fixed accessible name override; when null or default in pure mode, derives from <see cref="Labels"/>.</summary>
    public string? Label { get; set; }

    /// <summary>Optional script turns shown in the standalone transcript caption.</summary>
    public IReadOnlyList<VoiceOrbScriptTurn>? Script { get; set; }

    /// <summary>Invoked when the component mounts so callers can call <see cref="PulseOutput"/>.</summary>
    public Action<VoiceOrb>? OnReady { get; set; }

    /// <summary>Invoked when the orb state changes interactively.</summary>
    public Action<VoiceOrbState>? OnStateChanged { get; set; }

    /// <summary>Invoked when mute is toggled.</summary>
    public Action<bool>? OnMuteChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Internal inspection (tests)

    internal VoiceOrbModel Model => _model;

    internal VoiceOrbTexture Texture => _texture;

    internal bool IsLooping => _timer is not null;

    internal (Color Tint, Color Tint2) ResolvedColors => (_resolvedTint, _resolvedTint2);

    // ------------------------------------------------------------------ Public methods & color math

    /// <summary>
    /// Pushes one pulse of the assistant's voice (0 to 1, e.g. when a word is spoken). Drives the speaking orb
    /// with sharp attack and linear decay for 1.5 s when <see cref="OutputLevel"/> is not set.
    /// </summary>
    public void PulseOutput(double strength = 0.75)
    {
        if (double.IsNaN(strength))
        {
            return;
        }
        _pulse = Math.Clamp(strength, 0.0, 1.0);
        _pulseAt = _model.Time;
        // Keep the pulse decay on its original clock, even during a hidden preview.
        if (_viewport is not null && IsMounted) EnsureTimer();
    }

    /// <summary>
    /// Derives the lighter vein tint when <see cref="Tint2"/> is not set: brighter (at least 68 % OKLCH lightness),
    /// 55 % chroma, warm hues shifted up to +40° toward orange/gold.
    /// </summary>
    public static Color DeriveTint2(Color tint)
    {
        var (l, c, h) = Oklch.FromColor(tint);
        double warm = Math.Max(0.0, Math.Cos((h - 50.0) * Math.PI / 180.0));
        return Oklch.ToColor(Math.Min(0.99, Math.Max(l + 0.2, 0.68)), c * 0.55, h + 40.0 * warm);
    }

    /// <summary>Resolves the primary and secondary marble tints from overrides and theme accent.</summary>
    public static (Color Tint, Color Tint2) ResolveColors(Color? tint, Color? tint2, Color accent)
    {
        Color main = tint ?? accent;
        return (main, tint2 ?? DeriveTint2(main));
    }

    /// <summary>The halo's alpha at normalized radius <paramref name="r"/> (share of size) for the idle orb.</summary>
    internal static double HaloAlpha(double r)
    {
        double rr = Math.Max(r, 0.26);
        double decay = Math.Exp(-(rr - 0.30) * Math.Log(2.0) / 0.04);
        double t = Math.Clamp((r - 0.40) / 0.07, 0.0, 1.0);
        double taper = 1.0 - t * t * (3.0 - 2.0 * t);
        return Math.Min(1.0, 0.086 * decay * taper);
    }

    /// <summary>Deterministically advances the orb by <paramref name="dt"/> seconds (frame loop &amp; tests).</summary>
    internal bool Step(double dt)
    {
        var state = State ?? _state.Peek();
        bool muted = IsMuted ?? _muted.Peek();
        _model.SetState(state, muted);

        double level = 0.0;
        bool sharp = false;
        if (state == VoiceOrbState.Listening && !muted)
        {
            double? input = InputLevel;
            level = input.HasValue && !double.IsNaN(input.Value)
                ? input.Value
                : (LevelSource ?? VoiceOrbSimulatedLevels.Default).ReadInput(_model.Time);
        }
        else if (state == VoiceOrbState.Speaking)
        {
            double? output = OutputLevel;
            if (output.HasValue && !double.IsNaN(output.Value))
            {
                level = output.Value;
            }
            else if (_model.Time - _pulseAt < PulseHold)
            {
                level = Math.Max(0.0, _pulse - PulseDecay * (_model.Time - _pulseAt));
                sharp = true;
            }
            else
            {
                level = (LevelSource ?? VoiceOrbSimulatedLevels.Default).ReadOutput(_model.Time);
            }
        }

        _model.Step(dt, level, sharp);
        UpdateFrame(invalidateSurface: true);
        return true;
    }

    // ------------------------------------------------------------------ Lifecycle & Build

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private float ClampedSize => Math.Clamp(float.IsFinite(Size) && Size > 0 ? Size : 208f, 32f, 512f);

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
        if (AutoPlay && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            EnsureTimer();
        }
    }

    protected override void OnUnmount()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        DisposeTextureBitmap();
    }

    protected override Node Build()
    {
        _ = _labelsOverride is null ? VoiceOrbLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var currentState = State ?? _state.Value;
        bool muted = IsMuted ?? _muted.Value;
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        var tokens = ArcThemeManager.Tokens;
        float size = ClampedSize;

        SyncPaletteKey(tokens, size);

        if (!_initialized)
        {
            _initialized = true;
            _model.SetState(currentState, muted);
            _model.Snap();
            _model.PoseStill();
            UpdateFrame(invalidateSurface: false);
        }
        else
        {
            _model.SetState(currentState, muted);
            if (motion != ArcMotionLevel.Full)
            {
                _model.Snap();
                _model.PoseStill();
                _viewport?.Cancel();
                _timer?.Dispose();
                _timer = null;
                UpdateFrame(invalidateSurface: true);
            }
            else if (_paletteDirty)
            {
                UpdateFrame(invalidateSurface: true);
            }
        }

        if (motion == ArcMotionLevel.Full && (AutoPlay || currentState != VoiceOrbState.Idle || _model.IsSettling))
        {
            EnsureTimer();
        }

        string accessibleName = Label ?? EffectiveLabels.For(currentState, muted);

        var surface = new DrawingSurface(_drawOrb)
        {
            Ref = _surfaceRef,
            Width = size,
            Height = size,
            Class = "block pointer-events-none",
            Style = FormattableString.Invariant($"width:{size:0.##}px;height:{size:0.##}px;"),
        };
        surface.Attributes["data-slot"] = "arc-voice-orb-canvas";

        // Pure frameless orb mode (1:1 with TKCode.Arc VoiceOrb)
        if (!ShowControls && !ShowTranscript)
        {
            var pure = new Div
            {
                Role = Role.Image,
                AriaLabel = accessibleName,
                Class = "relative inline-flex items-center justify-center shrink-0 select-none",
                Style = FormattableString.Invariant($"width:{size:0.##}px;height:{size:0.##}px;"),
                Children = [surface],
            };
            pure.Attributes["data-state"] = currentState.ToString().ToLowerInvariant();
            pure.Attributes["data-muted"] = (muted && currentState == VoiceOrbState.Listening) ? "true" : "false";
            return ArcSpecialParts.Style(pure, "arc-voice-orb", null, Class, Rest);
        }

        // Standalone studio mode (backwards-compatible default for new VoiceOrb())
        var orbTrigger = new UIButton
        {
            AriaLabel = accessibleName,
            Class = "relative inline-flex items-center justify-center rounded-pill outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer transition-transform active:scale-95",
            Style = FormattableString.Invariant($"width:{size:0.##}px;height:{size:0.##}px;"),
            OnClick = _ => CycleState(currentState),
            Children = [surface],
        };
        orbTrigger.Attributes["type"] = "button";
        orbTrigger.Attributes["data-slot"] = "arc-voice-orb-trigger";

        var children = new NodeList { orbTrigger };

        if (ShowTranscript)
        {
            var script = Script is { Count: > 0 } s ? s : VoiceOrbSamples.WeekendTrip;
            var turn = script[_turnIndex.Value % script.Count];
            string caption = currentState switch
            {
                VoiceOrbState.Listening => muted ? "Microphone muted" : turn.User,
                VoiceOrbState.Thinking => "Thinking through options...",
                VoiceOrbState.Speaking => turn.Assistant,
                _ => VoiceOrbSamples.WeekendTrip.Intro,
            };
            VoiceTranscriptSpeaker speaker = currentState switch
            {
                VoiceOrbState.Speaking => VoiceTranscriptSpeaker.Assistant,
                VoiceOrbState.Listening => muted ? VoiceTranscriptSpeaker.System : VoiceTranscriptSpeaker.User,
                _ => VoiceTranscriptSpeaker.System,
            };
            var transcript = new VoiceTranscript
            {
                Text = caption,
                Turn = _turnIndex.Value * 4 + (int)currentState,
                Speaker = speaker,
                IsComplete = true,
                MotionLevelOverride = MotionLevelOverride,
                Class = "w-[320px]",
            };
            var transcriptWrap = new Div
            {
                Class = "flex w-full items-center justify-center px-2",
                Children = [transcript],
            };
            transcriptWrap.Attributes["data-slot"] = "arc-voice-orb-transcript";
            children.Add(transcriptWrap);
        }

        if (ShowControls)
        {
            var stateButtons = new NodeList(s_states.Length);
            for (int i = 0; i < s_states.Length; i++)
            {
                var st = s_states[i];
                bool active = st == currentState;
                var stBtn = new UIButton
                {
                    Key = st.ToString(),
                    Class = ArcSpecialParts.Cn(
                        "inline-flex h-8 items-center rounded-pill px-3 text-xs font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                        active ? "bg-foreground text-background shadow-resting" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => SelectState(st),
                    Children = [new UIText(StateLabel(st))],
                };
                stBtn.Attributes["type"] = "button";
                stBtn.Attributes["data-slot"] = "arc-voice-orb-state";
                stateButtons.Add(stBtn);
            }

            var muteBtn = new UIButton
            {
                AriaLabel = muted ? "Unmute microphone" : "Mute microphone",
                Class = ArcSpecialParts.Cn(
                    "inline-flex size-8 items-center justify-center rounded-pill transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    muted
                        ? "bg-foreground text-surface"
                        : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    bool next = !muted;
                    _muted.Value = next;
                    EnsureTimer();
                    OnMuteChanged?.Invoke(next);
                },
                Children = [ArcSpecialParts.Glyph(muted ? VoiceControlsIcons.MicOff : ArcIcons.Mic, "size-4 pointer-events-none")],
            };
            muteBtn.Attributes["type"] = "button";
            muteBtn.Attributes["aria-pressed"] = muted ? "true" : "false";
            muteBtn.Attributes["data-slot"] = "arc-voice-orb-mute";

            children.Add(new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-1 rounded-pill border border-border bg-surface p-1 shadow-resting",
                Children = [.. stateButtons, muteBtn],
            });
        }

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = accessibleName,
            Children = children,
        };
        root.Attributes["data-state"] = currentState.ToString().ToLowerInvariant();
        root.Attributes["data-muted"] = (muted && currentState == VoiceOrbState.Listening) ? "true" : "false";
        return ArcSpecialParts.Style(
            root,
            "arc-voice-orb",
            "inline-flex flex-col items-center gap-3.5 rounded-surface border border-border bg-surface-raised p-6 text-foreground shadow-raised",
            Class,
            Rest);
    }

    // ------------------------------------------------------------------ Frame loop & CPU marble texture

    private void CycleState(VoiceOrbState current)
    {
        var next = current switch
        {
            VoiceOrbState.Idle => VoiceOrbState.Listening,
            VoiceOrbState.Listening => VoiceOrbState.Thinking,
            VoiceOrbState.Thinking => VoiceOrbState.Speaking,
            _ => VoiceOrbState.Idle,
        };
        if (next == VoiceOrbState.Idle)
        {
            _turnIndex.Update(v => v + 1);
        }
        SelectState(next);
    }

    private void SelectState(VoiceOrbState next)
    {
        _state.Value = next;
        _model.SetState(next, IsMuted ?? _muted.Peek());
        EnsureTimer();
        OnStateChanged?.Invoke(next);
    }

    private void EnsureTimer()
    {
        if (_timer is not null || Root?.Clock is null)
        {
            return;
        }
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            return;
        }
        _timer = Root.Clock.Schedule(s_frameInterval, _stepFrame ??= StepFrame);
    }

    private void StepFrame()
    {
        _timer = null;
        if (!IsMounted || EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            return;
        }
        if (DemoViewport.Enabled && LevelSource is null && _model.Time - _pulseAt >= PulseHold &&
            (_viewport ??= new(_surfaceRef, EnsureTimer)).WaitIfHidden(Root))
            return;

        Step(s_frameInterval.TotalSeconds);
        var st = State ?? _state.Peek();
        bool keepRunning = AutoPlay || st != VoiceOrbState.Idle || _model.IsSettling || _model.Envelope > 0.005;
        if (keepRunning)
        {
            EnsureTimer();
        }
    }

    private void SyncPaletteKey(ArcDesignTokens tokens, float size)
    {
        var key = (Tint, Tint2, tokens.Accent, tokens.IsDark, size);
        if (key != _paletteKey)
        {
            _paletteKey = key;
            _paletteDirty = true;
        }
    }

    private void RebuildPalette(ArcDesignTokens tokens)
    {
        _paletteDirty = false;
        bool dark = tokens.IsDark;
        var (tint, tint2) = ResolveColors(Tint, Tint2, tokens.Accent);
        _resolvedTint = tint;
        _resolvedTint2 = tint2;

        var (l, c, h) = Oklch.FromColor(tint);
        double warm = Math.Max(0.0, Math.Cos((h - 50.0) * Math.PI / 180.0));
        Color body = Oklch.ToColor(Math.Max(0.0, l * 0.92), c, h + 18.0 * (1.0 - warm) * Math.Min(1.0, c / 0.05));
        Color band = Oklch.MixOklab(tint2, Color.White, 0.6);
        _palette = new VoiceOrbTexture.Palette(
            body,
            tint2,
            band,
            dark ? Color.White : Oklch.MixOklab(tint2, Color.White, 0.4),
            dark ? 0.10 : 0.18,
            dark ? 0.06 : 0.12,
            dark ? 0.45 : 0.08);
    }

    private void UpdateFrame(bool invalidateSurface)
    {
        var tokens = ArcThemeManager.PeekTokens();
        float size = ClampedSize;
        SyncPaletteKey(tokens, size);

        _model.Outline(size, _radii);
        _outlinePath = BuildCatmullRomOutline(_outlineBuilder ??= new PathBuilder(), _radii);

        bool paletteChanged = _paletteDirty;
        if (paletteChanged)
        {
            RebuildPalette(tokens);
        }

        int side = VoiceOrbTexture.SideFor(size);
        _texture.Ensure(side);
        var inputs = (side, _model.Flow, _model.Twist, _model.BandStrength, _model.BandAngle, _model.SaturationFactor);
        if (paletteChanged || inputs != _textureInputs)
        {
            _textureInputs = inputs;
            _texture.Render(_model, in _palette);
            _textureDirty = true;
        }

        if (invalidateSurface)
        {
            (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void UploadTexture()
    {
        if (!_textureDirty || _texture.Side == 0)
        {
            return;
        }
        _textureDirty = false;
        int side = _texture.Side;
        if (_textureBitmap is null || _textureBitmap.Width != side || _textureBitmap.Height != side)
        {
            DisposeTextureBitmap();
            _textureBitmap = new Bitmap(new PixelSize(side, side), PixelFormat.Bgra8888);
        }
        _texture.CopyToBitmap(_textureBitmap);
    }

    private void DisposeTextureBitmap()
    {
        _textureBitmap?.Dispose();
        _textureBitmap = null;
        _textureDirty = true;
    }

    // ------------------------------------------------------------------ DrawingContext Render (1:1 TKCode.Arc)

    private void PaintOrb(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        float size = MathF.Min(rect.Width, rect.Height);
        if (size <= 4f)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        SyncPaletteKey(tokens, size);
        if (_paletteDirty || _outlinePath is null || _texture.Side == 0)
        {
            UpdateFrame(invalidateSurface: false);
        }
        UploadTexture();

        float cx = rect.Center.X;
        float cy = rect.Center.Y;
        dc.Save();
        dc.Translate(cx, cy);

        // 1. 25-stop exponential atmospheric halo (halves every 0.04*size, fades to 0 by 0.47*size)
        float haloR = (float)(VoiceOrbModel.HaloExtent * size);
        double haloScale = Math.Clamp(_model.HaloStrength, 0.0, 3.0) / 3.0;
        if (haloScale > 0.002)
        {
            var key = (haloR, haloScale, _resolvedTint);
            if (!_hasCachedHalo || key != _haloCacheKey)
            {
                var stops = new GradientStop[25];
                for (int i = 0; i <= 24; i++)
                {
                    double r = 0.23 + i * 0.01;
                    double baseAlpha = Math.Min(1.0, 3.0 * HaloAlpha(r));
                    float offset = (float)Math.Clamp(r / VoiceOrbModel.HaloExtent, 0.0, 1.0);
                    stops[i] = new GradientStop(offset, Oklch.WithAlpha(_resolvedTint, baseAlpha * haloScale));
                }
                _cachedHaloPaint = new Paint(new RadialGradientBrush(Point.Zero, haloR, stops));
                _haloCacheKey = key;
                _hasCachedHalo = true;
            }
            dc.FillEllipse(new Rect(-haloR, -haloR, haloR * 2f, haloR * 2f), _cachedHaloPaint);
        }

        // 2. Dual concentric listening acoustic ripple rings (soft outer stroke + crisp inner stroke)
        double mean = _model.MeanRadius(size);
        double strokeScale = size / 200.0;
        float ringWidth = (float)(DefaultRingThickness * strokeScale);
        float softWidth = (float)(DefaultRingThickness * 2.8 * strokeScale);
        for (int ring = 0; ring < 2; ring++)
        {
            var (offset, alpha) = _model.RippleRing(ring, size);
            if (alpha <= 0.004)
            {
                continue;
            }
            float rr = (float)(mean + offset);
            var ringRect = new Rect(-rr, -rr, rr * 2f, rr * 2f);
            var ringPath = VectorPath.FromEllipse(ringRect);
            float pad = softWidth + 2f;
            dc.PushLayer(new LayerOptions((float)alpha, BlendMode.SrcOver, new Rect(-rr - pad, -rr - pad, (rr + pad) * 2f, (rr + pad) * 2f)));
            dc.StrokePath(ringPath, Oklch.WithAlpha(_resolvedTint, 0.30), new Stroke(softWidth));
            dc.StrokePath(ringPath, _resolvedTint, new Stroke(ringWidth));
            dc.PopLayer();
        }

        // 3. Domain-warped CPU fluid marble texture clipped to the 96-point Catmull-Rom organic outline
        if (_textureBitmap is not null && _outlinePath is not null)
        {
            float extent = (float)(VoiceOrbTexture.Extent * mean);
            dc.Save();
            dc.ClipPath(_outlinePath, antiAlias: true);
            dc.DrawImage(_textureBitmap, new Rect(-extent, -extent, extent * 2f, extent * 2f), ImageSampling.Linear, 1f);
            dc.Restore();
        }

        // 4. Thinking band luminous outer rim spill
        double band = _model.BandStrength;
        if (band > 0.01)
        {
            double angle = _model.BandAngle;
            float gx = (float)(Math.Cos(angle) * mean * 0.93);
            float gy = (float)(Math.Sin(angle) * mean * 0.93);
            float gr = (float)(mean * 0.42);
            double glowOpacity = 0.5 * Math.Min(1.0, band);
            var glowBrush = new RadialGradientBrush(
                new Point(gx, gy),
                gr,
                [
                    new GradientStop(0.00f, Oklch.WithAlpha(_palette.Band, 0.85 * glowOpacity)),
                    new GradientStop(0.45f, Oklch.WithAlpha(_palette.Band, 0.35 * glowOpacity)),
                    new GradientStop(1.00f, Oklch.WithAlpha(_palette.Band, 0.0)),
                ]);
            dc.FillEllipse(new Rect(gx - gr, gy - gr, gr * 2f, gr * 2f), new Paint(glowBrush));
        }

        dc.Restore();
    }

    private static VectorPath BuildCatmullRomOutline(PathBuilder pb, double[] radii)
    {
        int n = radii.Length;
        Span<Point> points = stackalloc Point[VoiceOrbModel.Points];
        var (cos, sin) = s_outlineTrig;
        for (int i = 0; i < n; i++)
        {
            points[i] = new Point((float)(cos[i] * radii[i]), (float)(sin[i] * radii[i]));
        }
        pb.Clear();
        pb.MoveTo(points[0]);
        for (int i = 0; i < n; i++)
        {
            var p0 = points[(i - 1 + n) % n];
            var p1 = points[i];
            var p2 = points[(i + 1) % n];
            var p3 = points[(i + 2) % n];
            var c1 = new Point(p1.X + (p2.X - p0.X) / 6f, p1.Y + (p2.Y - p0.Y) / 6f);
            var c2 = new Point(p2.X - (p3.X - p1.X) / 6f, p2.Y - (p3.Y - p1.Y) / 6f);
            pb.CubicTo(c1, c2, p2);
        }
        pb.Close();
        return pb.ToPath();
    }

    private static string StateLabel(VoiceOrbState state) => state switch
    {
        VoiceOrbState.Listening => "Listen",
        VoiceOrbState.Thinking => "Think",
        VoiceOrbState.Speaking => "Speak",
        _ => "Idle",
    };
}
