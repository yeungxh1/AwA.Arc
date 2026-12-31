using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Whether a <see cref="TypewriterTerminalLine"/> is typed at a prompt or printed by the program.</summary>
public enum TypewriterTerminalLineKind
{
    /// <summary>Typed character by character after the prompt.</summary>
    Command,

    /// <summary>Printed whole, as a program's output.</summary>
    Output,
}

/// <summary>Semantic color tone of a <see cref="TypewriterTerminalLine"/> or span.</summary>
public enum TypewriterTerminalTone
{
    /// <summary>The terminal's text color.</summary>
    Default,

    /// <summary>Quieter text, for progress and comments.</summary>
    Muted,

    /// <summary>The accent color, for links and highlights.</summary>
    Accent,

    /// <summary>The success color.</summary>
    Success,

    /// <summary>The warning color.</summary>
    Warning,

    /// <summary>The danger color, for errors.</summary>
    Danger,
}

/// <summary>Visual shape of the terminal caret drawn at the active typing or idle prompt position.</summary>
public enum TypewriterTerminalCaretStyle
{
    /// <summary>Classic solid terminal block caret (official Arc default).</summary>
    Block,

    /// <summary>Slim 2px vertical bar caret.</summary>
    Bar,

    /// <summary>2px horizontal underline caret.</summary>
    Underline,
}

/// <summary>A styled semantic text run inside a <see cref="TypewriterTerminalLine"/>.</summary>
public sealed record TypewriterTerminalSpan(
    string Text,
    TypewriterTerminalTone Tone = TypewriterTerminalTone.Default,
    bool Bold = false,
    bool Dim = false);

/// <summary>One line of a <see cref="TypewriterTerminal"/> script: a command to type or a line of output.</summary>
public sealed record TypewriterTerminalLine(
    string Text,
    TypewriterTerminalLineKind Kind = TypewriterTerminalLineKind.Output,
    TypewriterTerminalTone Tone = TypewriterTerminalTone.Default,
    TimeSpan Pause = default,
    IReadOnlyList<TypewriterTerminalSpan>? Spans = null)
{
    /// <summary>A command typed after the prompt.</summary>
    public static TypewriterTerminalLine Command(string text, TimeSpan pause = default)
        => new(text, TypewriterTerminalLineKind.Command, TypewriterTerminalTone.Default, pause);

    /// <summary>A line of output in the given tone.</summary>
    public static TypewriterTerminalLine Output(
        string text,
        TypewriterTerminalTone tone = TypewriterTerminalTone.Default,
        TimeSpan pause = default)
        => new(text, TypewriterTerminalLineKind.Output, tone, pause);

    /// <summary>A line composed of multiple semantic color spans (flags, badges, timings, progress bars).</summary>
    public static TypewriterTerminalLine FromSpans(
        IReadOnlyList<TypewriterTerminalSpan> spans,
        TypewriterTerminalLineKind kind = TypewriterTerminalLineKind.Output,
        TimeSpan pause = default)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < spans.Count; i++)
        {
            sb.Append(spans[i].Text);
        }
        return new TypewriterTerminalLine(sb.ToString(), kind, TypewriterTerminalTone.Default, pause, spans);
    }

    /// <summary>Returns the plain text length/content (stripping ANSI SGR sequences if present).</summary>
    internal string GetPlainText()
    {
        if (Spans is { Count: > 0 } spans)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < spans.Count; i++)
            {
                sb.Append(spans[i].Text);
            }
            return sb.ToString();
        }
        return TypewriterTerminalPainter.StripAnsi(Text);
    }
}

/// <summary>
/// A terminal window that plays a script: each command is typed after the prompt at a person's uneven pace, its output
/// follows line by line, and a block caret blinks whenever the terminal waits.
/// Rendered via <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame
/// DOM rebuilds and 1:1 visual, algorithmic, and keyboard fidelity with official <c>TKCode.Arc.TypewriterTerminal</c>.
/// </summary>
public sealed partial class TypewriterTerminal : Component
{
    /// <summary>How long the caret keeps blinking at the final prompt before it rests, solid, to save frames.</summary>
    internal const double IdleBlinkSeconds = 12.0;

    internal const double BlinkPeriod = 1.06;

    private static readonly TimeSpan FrameStep = TimeSpan.FromMilliseconds(16);

    private static readonly IReadOnlyList<TypewriterTerminalLine> s_defaultLines =
    [
        TypewriterTerminalLine.Command("lantern init my-site"),
        TypewriterTerminalLine.Output("Creating a new site in ./my-site", TypewriterTerminalTone.Muted),
        TypewriterTerminalLine.Output("Installing 14 packages...", TypewriterTerminalTone.Muted, TimeSpan.FromSeconds(0.6)),
        TypewriterTerminalLine.Output("Ready in 2.3s", TypewriterTerminalTone.Success, TimeSpan.FromSeconds(0.9)),
        TypewriterTerminalLine.Command("cd my-site && lantern dev"),
        TypewriterTerminalLine.Output("Local:   http://localhost:4321", TypewriterTerminalTone.Accent),
        TypewriterTerminalLine.Output("Watching for changes", TypewriterTerminalTone.Muted),
    ];

    // Discrete UI chrome state (mutated ONLY on play/pause/finish/copy transitions — NEVER per animation frame!)
    private readonly State<int> _chromeVersion = new(0);

    // Imperative retained refs, scroll controller, clock player & painter
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _screenSurfaceRef = new();
    private readonly Ref<Element> _replayRef = new();
    private readonly Ref<Element> _copyRef = new();
    private readonly Ref<Element> _playPauseRef = new();
    private readonly Ref<Element> _speedRef = new();
    private readonly ScrollController _scrollController = new();
    private readonly TypewriterTerminalPlayer _player = new();
    private readonly TypewriterTerminalPainter _painter = new();

    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private IDisposable? _copyResetTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _initialized;
    private bool _isPlaying;
    private bool _isFinished;
    private bool _caretShown = true;
    private bool _copied;
    private double _blink;
    private double _idle;
    private double _localSpeedMultiplier = 1.0;
    private bool _hasLocalSpeedOverride;
    private int _loadedScriptHash;
    private bool _scriptLoaded;
    private string? _cachedTranscript;
    private int _cachedTranscriptHash;
    private string? _cachedTranscriptPrompt;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private bool _hasLastMotionLevel;

    // --- Public Properties (100% backwards-compatible + full TKCode.Arc surface) --------------------------------------

    /// <summary>The title in the window's bar, also its accessible name.</summary>
    public string? Title { get; set; } = "Terminal";

    /// <summary>The prompt drawn before each command (a space follows it).</summary>
    public string Prompt { get; set; } = "$";

    /// <summary>The script, in order: commands to type and lines of output.</summary>
    public IReadOnlyList<TypewriterTerminalLine>? Lines { get; set; }

    /// <summary>The typing pace in characters per second; each keystroke varies around it (default 28).</summary>
    public double TypingSpeed { get; set; } = 28.0;

    /// <summary>Optional playback speed multiplier applied to <see cref="TypingSpeed"/> (default 1.0).</summary>
    public double SpeedMultiplier { get; set; } = 1.0;

    /// <summary>The pause between a command's last keystroke and its output, as if Enter was pressed and the program started.</summary>
    public TimeSpan CommandDelay { get; set; } = TimeSpan.FromMilliseconds(450);

    /// <summary>The pause between two lines of output.</summary>
    public TimeSpan OutputDelay { get; set; } = TimeSpan.FromMilliseconds(90);

    /// <summary>Whether the script starts over after <see cref="LoopDelay"/> at the final prompt.</summary>
    public bool IsLooping { get; set; }

    /// <summary>How long a looping script rests at the final prompt before it starts over.</summary>
    public TimeSpan LoopDelay { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>Whether the script plays on its own once mounted (true); otherwise call <see cref="Play"/>.</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Whether a Replay button shows in the title bar once a non-looping script has finished.</summary>
    public bool ShowsReplay { get; set; } = true;

    /// <summary>The label of the Replay button.</summary>
    public string ReplayText { get; set; } = "Replay";

    /// <summary>Whether an optional Copy-commands icon button shows in the title bar.</summary>
    public bool ShowsCopy { get; set; }

    /// <summary>Whether optional inline Play/Pause and Speed controls show in the title bar.</summary>
    public bool ShowsControls { get; set; }

    /// <summary>Shape of the terminal caret (Block by default, matching official Arc).</summary>
    public TypewriterTerminalCaretStyle CaretStyle { get; set; } = TypewriterTerminalCaretStyle.Block;

    /// <summary>Optional caret color override; defaults to <see cref="ArcDesignTokens.TextSecondary"/>.</summary>
    public Color? CaretColor { get; set; }

    /// <summary>Optional fixed terminal window height in pixels; enables scrolling to follow the newest line.</summary>
    public double? Height { get; set; }

    /// <summary>Optional maximum terminal width in pixels.</summary>
    public double? MaxWidth { get; set; }

    /// <summary>Optional per-instance motion level override; defaults to the active Arc theme motion level.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Raised when a line is complete: a command after its Enter, an output line as it appears.</summary>
    public Action<int, TypewriterTerminalLine>? OnLineCompleted { get; set; }

    /// <summary>Raised when the last line is out.</summary>
    public Action? OnCompleted { get; set; }

    /// <summary>Raised when the Copy button or <see cref="CopyCommands"/> is invoked, passing the copied commands.</summary>
    public Action<string>? OnCopied { get; set; }

    /// <summary>Optional controller callback invoked with this instance once mounted (for imperative control in demos/tests).</summary>
    public Action<TypewriterTerminal>? ControllerRef { get; set; }

    /// <summary>Optional custom CSS classes appended to the outer terminal window.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // --- Inspectable State & Imperative API ---------------------------------------------------------------------------

    /// <summary>Whether the script is playing.</summary>
    public bool IsPlaying => _isPlaying;

    /// <summary>Whether every line is out and the terminal waits at its final prompt.</summary>
    public bool IsFinished => _isFinished;

    /// <summary>The number of lines that are complete.</summary>
    public int CompletedLines => Math.Min(_player.Line, ActiveLines.Count);

    /// <summary>Number of characters typed on the currently active command line.</summary>
    public int CurrentChars => _player.Chars;

    /// <summary>Whether the caret is currently visible (solid during typing/reduced motion, blinking while waiting).</summary>
    public bool IsCaretShown => _caretShown;

    /// <summary>The whole script as plain text, with prompts: what assistive technology reads.</summary>
    public string Transcript => GetTranscript();

    /// <summary>Only the command lines from the script, joined by newlines (for copy-command workflows).</summary>
    public string CommandTranscript => BuildCommandTranscript();

    internal int LayoutCount => _painter.LayoutCount;
    internal double LineHeight => _painter.LineHeight;
    internal ScrollController ScreenScroll => _scrollController;

    private IReadOnlyList<TypewriterTerminalLine> ActiveLines => Lines ?? s_defaultLines;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;

    private double EffectiveSpeedMultiplier => _hasLocalSpeedOverride ? _localSpeedMultiplier : SpeedMultiplier;

    /// <summary>Plays the script from where it is.</summary>
    public void Play()
    {
        EnsureScript();
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            Complete();
            return;
        }
        if (_player.IsFinished && !IsLooping)
        {
            _player.Restart();
            InvalidateScreen(layoutChanged: false);
            UpdateFinished();
        }
        ApplyTiming();
        SetPlaying(true);
        _idle = 0.0;
        StartLoop();
    }

    /// <summary>Holds the script where it is; <see cref="Play"/> carries on.</summary>
    public void Pause()
    {
        SetPlaying(false);
        _caretShown = true;
        StopLoop();
        InvalidateScreen(layoutChanged: false);
    }

    /// <summary>Starts the script again from its first line.</summary>
    public void Restart()
    {
        EnsureScript();
        _player.Restart();
        _caretShown = true;
        _blink = 0.0;
        _idle = 0.0;
        InvalidateScreen(layoutChanged: false);
        UpdateFinished();
        ScrollToCurrent();
        Play();
    }

    /// <summary>Backwards-compatible alias for <see cref="Restart"/>.</summary>
    public void Replay() => Restart();

    /// <summary>Shows every line at once.</summary>
    public void Complete()
    {
        EnsureScript();
        bool wasFinished = _player.IsFinished;
        _player.Complete();
        _caretShown = true;
        _blink = 0.0;
        _idle = 0.0;
        InvalidateScreen(layoutChanged: false);
        UpdateFinished();
        ScrollToCurrent();
        if (!wasFinished)
        {
            OnCompleted?.Invoke();
        }
        if (!IsLooping)
        {
            SetPlaying(false);
            if (!IsFullMotion)
            {
                StopLoop();
            }
        }
    }

    /// <summary>Copies all command lines (or the full transcript if there are no commands) and triggers feedback.</summary>
    public void CopyCommands()
    {
        string text = BuildCommandTranscript();
        if (string.IsNullOrEmpty(text))
        {
            text = GetTranscript();
        }
        OnCopied?.Invoke(text);
        _copied = true;
        NotifyChromeChanged();

        _copyResetTimer?.Dispose();
        _copyResetTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(1600), () =>
        {
            _copyResetTimer = null;
            if (!IsMounted) return;
            _copied = false;
            NotifyChromeChanged();
        });
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _copyResetTimer?.Dispose();
        _copyResetTimer = null;
    }

    // --- Frame Loop (Zero Per-Frame DOM Rebuilds) ---------------------------------------------------------------------

    private void StartLoop()
    {
        if (_frameTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _frameTimer = clock.Schedule(FrameStep, OnFrameTick);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastTickTime = false;
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        if (DemoViewport.Enabled && AutoPlay &&
            (_viewport ??= new(_rootRef, StartLoop)).WaitIfHidden(Root))
            return;

        TimeSpan now = clock.Now;
        double dt = _hasLastTickTime
            ? Math.Clamp((now - _lastTickTime).TotalSeconds, 0.0, 0.1)
            : 0.016;
        _lastTickTime = now;
        _hasLastTickTime = true;

        bool keepRunning = Step(dt);
        if (keepRunning && IsMounted && _frameTimer is null)
        {
            _frameTimer = clock.Schedule(FrameStep, OnFrameTick);
        }
    }

    private bool Step(double dt)
    {
        EnsureScript();
        ApplyTiming();

        int lineBefore = _player.Line;
        int change = _player.Step(dt);
        if (change > 0)
        {
            InvalidateScreen(layoutChanged: false);
        }
        if (change == 2)
        {
            OnLinesAdvanced(lineBefore);
        }

        // The caret is solid while keys are struck and blinks while the terminal waits.
        bool shown = !IsFullMotion || _player.SinceKey < 0.5;
        if (!shown)
        {
            _blink += dt;
            shown = (_blink % BlinkPeriod) < (BlinkPeriod * 0.5);
        }
        else
        {
            _blink = 0.0;
        }
        if (shown != _caretShown)
        {
            _caretShown = shown;
            InvalidateScreen(layoutChanged: false);
        }

        if (_player.IsFinished && !IsLooping)
        {
            _idle += dt;
            if (_idle > IdleBlinkSeconds || !IsFullMotion)
            {
                _caretShown = true;
                InvalidateScreen(layoutChanged: false);
                return false;
            }
        }
        return true;
    }

    private void OnLinesAdvanced(int lineBefore)
    {
        IReadOnlyList<TypewriterTerminalLine> lines = ActiveLines;
        int line = _player.Line;
        if (line < lineBefore)
        {
            // The loop started over.
            UpdateFinished();
            ScrollToCurrent();
            return;
        }

        for (int i = lineBefore; i < line && i < lines.Count; i++)
        {
            OnLineCompleted?.Invoke(i, lines[i]);
        }

        ScrollToCurrent();

        if (_player.IsFinished)
        {
            _idle = 0.0;
            if (!IsLooping)
            {
                // The caret may keep blinking for a while, but the script itself is over.
                SetPlaying(false);
            }
            UpdateFinished();
            OnCompleted?.Invoke();
        }
    }

    private void ScrollToCurrent()
    {
        double maxOffset = _scrollController.MaxOffset.Y;
        if (maxOffset <= 0.5)
        {
            return;
        }

        double viewportH = _scrollController.ViewportSize.Height;
        if (viewportH <= 0.5)
        {
            return;
        }

        Rect bounds = _painter.LineBounds(_player.Line);
        double top = bounds.Top;
        double bottom = bounds.Bottom + TypewriterTerminalPainter.ScreenPadBottom;
        double currentY = _scrollController.OffsetY;

        if (bottom > currentY + viewportH)
        {
            double target = Math.Clamp(bottom - viewportH, 0.0, maxOffset);
            _scrollController.JumpTo(0.0, target);
        }
        else if (top < currentY)
        {
            double target = Math.Clamp(Math.Max(0.0, top - TypewriterTerminalPainter.ScreenPadTop), 0.0, maxOffset);
            _scrollController.JumpTo(0.0, target);
        }
    }

    private void SetPlaying(bool value)
    {
        if (_isPlaying == value) return;
        _isPlaying = value;
        NotifyChromeChanged();
    }

    private void UpdateFinished()
    {
        bool finished = _scriptLoaded && _player.IsFinished;
        if (_isFinished != finished)
        {
            _isFinished = finished;
            NotifyChromeChanged();
        }
    }

    private void NotifyChromeChanged()
    {
        if (IsMounted)
        {
            _chromeVersion.Value = _chromeVersion.Peek() + 1;
        }
    }

    private void InvalidateScreen(bool layoutChanged)
    {
        if (_screenSurfaceRef.Current is DrawingSurfaceElement surface)
        {
            if (layoutChanged)
            {
                surface.InvalidateLayout();
            }
            else
            {
                surface.InvalidatePaint();
            }
        }
    }

    // --- Script Sync & Timing -----------------------------------------------------------------------------------------

    private void EnsureScript()
    {
        IReadOnlyList<TypewriterTerminalLine> lines = ActiveLines;
        int hash = ComputeScriptHash(lines);
        if (_scriptLoaded && hash == _loadedScriptHash)
        {
            return;
        }

        _loadedScriptHash = hash;
        _scriptLoaded = true;
        _cachedTranscript = null;

        int count = lines.Count;
        var lengths = new int[count];
        var commands = new bool[count];
        var pauses = new double[count];
        for (int i = 0; i < count; i++)
        {
            TypewriterTerminalLine line = lines[i];
            lengths[i] = line.GetPlainText().Length;
            commands[i] = line.Kind == TypewriterTerminalLineKind.Command;
            pauses[i] = Math.Max(0.0, line.Pause.TotalSeconds);
        }

        // A script edited while playing keeps its place as far as it still exists.
        int keep = _player.Count > 0 ? Math.Min(_player.Line, count) : 0;
        ApplyTiming();
        _player.Load(lengths, commands, pauses);
        if (keep > 0)
        {
            for (int guard = 0; _player.Line < keep && guard < 1_000_000; guard++)
            {
                _player.Step(1.0);
            }
        }
        _painter.Reset();
        InvalidateScreen(layoutChanged: true);
        UpdateFinished();
    }

    private void ApplyTiming()
    {
        double mult = Math.Clamp(EffectiveSpeedMultiplier, 0.1, 10.0);
        _player.Speed = Math.Max(1.0, TypingSpeed * mult);
        _player.AfterCommand = Math.Max(0.0, CommandDelay.TotalSeconds);
        _player.BetweenOutput = Math.Max(0.0, OutputDelay.TotalSeconds);
        _player.LoopDelay = Math.Max(0.0, LoopDelay.TotalSeconds);
        _player.IsLooping = IsLooping;
        _player.TypesInstantly = !IsFullMotion;
    }

    private static int ComputeScriptHash(IReadOnlyList<TypewriterTerminalLine> lines)
    {
        var h = new HashCode();
        h.Add(lines.Count);
        for (int i = 0; i < lines.Count; i++)
        {
            TypewriterTerminalLine line = lines[i];
            h.Add(line.Text, StringComparer.Ordinal);
            h.Add((int)line.Kind);
            h.Add((int)line.Tone);
            h.Add(line.Pause);
            if (line.Spans is { Count: > 0 } spans)
            {
                h.Add(spans.Count);
                for (int j = 0; j < spans.Count; j++)
                {
                    TypewriterTerminalSpan s = spans[j];
                    h.Add(s.Text, StringComparer.Ordinal);
                    h.Add((int)s.Tone);
                    h.Add(s.Bold);
                    h.Add(s.Dim);
                }
            }
        }
        return h.ToHashCode();
    }

    private string GetTranscript()
    {
        IReadOnlyList<TypewriterTerminalLine> lines = ActiveLines;
        int hash = ComputeScriptHash(lines);
        string prompt = Prompt ?? "$";
        if (_cachedTranscript is not null
            && _cachedTranscriptHash == hash
            && string.Equals(_cachedTranscriptPrompt, prompt, StringComparison.Ordinal))
        {
            return _cachedTranscript;
        }

        var builder = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
        {
            TypewriterTerminalLine line = lines[i];
            if (builder.Length > 0)
            {
                builder.Append('\n');
            }
            if (line.Kind == TypewriterTerminalLineKind.Command)
            {
                builder.Append(prompt).Append(' ');
            }
            builder.Append(line.GetPlainText());
        }
        _cachedTranscript = builder.ToString();
        _cachedTranscriptHash = hash;
        _cachedTranscriptPrompt = prompt;
        return _cachedTranscript;
    }

    private string BuildCommandTranscript()
    {
        IReadOnlyList<TypewriterTerminalLine> lines = ActiveLines;
        var builder = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
        {
            TypewriterTerminalLine line = lines[i];
            if (line.Kind != TypewriterTerminalLineKind.Command) continue;
            if (builder.Length > 0) builder.Append('\n');
            builder.Append(line.GetPlainText());
        }
        return builder.ToString();
    }

    // --- Keyboard & Button Handlers -----------------------------------------------------------------------------------

    private void OnKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented) return;

        // Ignore key events originating from inner chrome buttons so Space/Enter activate buttons naturally.
        if (IsFromInnerButton(e.Target))
        {
            return;
        }

        switch (e.PhysicalKey)
        {
            case PhysicalKey.Space:
                e.PreventDefault();
                e.StopPropagation();
                if (_isPlaying && !(_player.IsFinished && !IsLooping))
                {
                    Pause();
                }
                else
                {
                    Play();
                }
                break;

            case PhysicalKey.End:
            case PhysicalKey.Enter:
            case PhysicalKey.NumpadEnter:
                e.PreventDefault();
                e.StopPropagation();
                Complete();
                break;

            case PhysicalKey.Home:
                e.PreventDefault();
                e.StopPropagation();
                Restart();
                break;
        }
    }

    private bool IsFromInnerButton(Element? target)
    {
        Element? cur = target;
        while (cur is not null && !ReferenceEquals(cur, _rootRef.Current))
        {
            if (ReferenceEquals(cur, _replayRef.Current)
                || ReferenceEquals(cur, _copyRef.Current)
                || ReferenceEquals(cur, _playPauseRef.Current)
                || ReferenceEquals(cur, _speedRef.Current))
            {
                return true;
            }
            cur = cur.Parent;
        }
        return false;
    }

    private void OnReplayClick(PointerEvent _)
    {
        // The button hides as the script restarts; keep keyboard focus in the terminal.
        bool hadFocus = _replayRef.Current?.IsFocused == true;
        Restart();
        if (hadFocus)
        {
            _rootRef.Current?.Focus();
        }
    }

    private void OnCycleSpeedClick(PointerEvent _)
    {
        double cur = EffectiveSpeedMultiplier;
        _localSpeedMultiplier = cur < 0.75 ? 1.0 : cur < 1.5 ? 2.0 : 0.5;
        _hasLocalSpeedOverride = true;
        ApplyTiming();
        NotifyChromeChanged();
    }

    // --- DrawingSurface Callbacks -------------------------------------------------------------------------------------

    private Size MeasureScreen(DrawingSurfaceMeasureContext ctx)
    {
        EnsureScript();
        ArcDesignTokens tokens = ArcThemeManager.PeekTokens();
        return _painter.Measure(
            ctx.TextEngine,
            ctx.AvailableWidth,
            ActiveLines,
            Prompt ?? "$",
            tokens,
            _loadedScriptHash);
    }

    private void PaintScreen(DrawingSurfacePaintContext ctx)
    {
        EnsureScript();
        ArcDesignTokens tokens = ArcThemeManager.PeekTokens();
        _painter.Paint(
            ctx.DrawingContext,
            ctx.ContentBox,
            ctx.TextEngine,
            tokens,
            ActiveLines,
            Prompt ?? "$",
            _loadedScriptHash,
            _player,
            _caretShown,
            CaretStyle,
            CaretColor);
    }

    // --- Component Tree -----------------------------------------------------------------------------------------------

    protected override Node Build()
    {
        // Subscribe to reactive Arc theme updates & discrete chrome state (never mutated per frame).
        ArcDesignTokens tokens = ArcTheme.Tokens;
        _ = _chromeVersion.Value;

        EnsureScript();
        ApplyTiming();

        ArcMotionLevel motion = MotionLevel ?? tokens.MotionLevel;
        if (_hasLastMotionLevel && _lastMotionLevel != motion)
        {
            _lastMotionLevel = motion;
            ApplyTiming();
            if (motion == ArcMotionLevel.Off && (_isPlaying || AutoPlay))
            {
                Complete();
            }
            _caretShown = true;
            InvalidateScreen(layoutChanged: false);
        }
        else if (!_hasLastMotionLevel)
        {
            _lastMotionLevel = motion;
            _hasLastMotionLevel = true;
        }

        // If IsLooping was flipped on while already playing/finished, keep loop alive.
        if (_initialized && IsLooping && _isPlaying && _frameTimer is null && motion != ArcMotionLevel.Off)
        {
            StartLoop();
        }

        UseEffect(() =>
        {
            ControllerRef?.Invoke(this);
            if (!_initialized)
            {
                _initialized = true;
                EnsureScript();
                if (AutoPlay && !_player.IsFinished)
                {
                    Play();
                }
                else if (_isPlaying)
                {
                    StartLoop();
                }
            }
            return null;
        });

        bool showReplay = _isFinished && ShowsReplay && !IsLooping;
        string titleText = Title ?? "Terminal";

        // Title bar left: three macOS traffic-light dots (11px, 7px spacing, 0.85 opacity, Danger/Warning/Success).
        var dots = new Div
        {
            Class = "flex shrink-0 items-center",
            Style = FormattableString.Invariant($"gap: {TypewriterTerminalPainter.DotSpacing}px;"),
            Children =
            [
                BuildWindowDot(tokens.Danger),
                BuildWindowDot(tokens.Warning),
                BuildWindowDot(tokens.Success),
            ],
        };
        dots.Attributes["aria-hidden"] = "true";
        dots.Attributes["data-slot"] = "arc-typewriter-terminal-dots";

        // Title bar right: optional inline Controls / Copy + official Replay button (shown when finished & !IsLooping).
        var rightActions = new NodeList(4);

        if (ShowsControls)
        {
            bool activelyPlaying = _isPlaying && !(_isFinished && !IsLooping);
            var playPauseBtn = new UIButton
            {
                Ref = _playPauseRef,
                Class = "inline-flex h-7 items-center gap-1 rounded-control px-2 text-xs font-medium text-secondary hover:bg-surface hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    if (activelyPlaying) Pause();
                    else Play();
                },
                Children =
                [
                    ArcSpecialParts.Glyph(activelyPlaying ? ArcIcons.Pause : ArcIcons.Play, "size-3.5 shrink-0 pointer-events-none"),
                    new UIText(activelyPlaying ? "Pause" : "Play"),
                ],
            };
            playPauseBtn.Attributes["type"] = "button";
            playPauseBtn.Attributes["data-slot"] = "arc-typewriter-terminal-play";
            playPauseBtn.Attributes["aria-label"] = activelyPlaying ? "Pause" : "Play";
            rightActions.Add(playPauseBtn);

            string speedLabel = FormattableString.Invariant($"{EffectiveSpeedMultiplier:0.#}x");
            var speedBtn = new UIButton
            {
                Ref = _speedRef,
                Class = "inline-flex h-7 items-center rounded-control px-2 font-mono text-[11px] font-medium text-secondary hover:bg-surface hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = OnCycleSpeedClick,
                Children = [new UIText(speedLabel)],
            };
            speedBtn.Attributes["type"] = "button";
            speedBtn.Attributes["data-slot"] = "arc-typewriter-terminal-speed";
            speedBtn.Attributes["aria-label"] = $"Typing speed {speedLabel}";
            rightActions.Add(speedBtn);
        }

        if (ShowsCopy)
        {
            var copyBtn = new UIButton
            {
                Ref = _copyRef,
                Class = ArcSpecialParts.Cn(
                    "inline-flex h-7 items-center gap-1.5 rounded-control px-2 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    _copied
                        ? "text-success"
                        : "text-secondary hover:bg-surface hover:text-foreground"),
                OnClick = _ => CopyCommands(),
                Children =
                [
                    ArcSpecialParts.Glyph(_copied ? ArcIcons.Check : ArcIcons.Copy, "size-3.5 shrink-0 pointer-events-none"),
                ],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["data-slot"] = "arc-typewriter-terminal-copy";
            copyBtn.Attributes["aria-label"] = _copied ? "Copied" : "Copy commands";
            rightActions.Add(copyBtn);
        }

        var replayBtn = new UIButton
        {
            Ref = _replayRef,
            Class = "inline-flex h-7 items-center rounded-control px-2.5 text-xs font-medium text-secondary hover:bg-surface hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = showReplay ? "gap: 6px;" : "display: none; gap: 6px;",
            OnClick = OnReplayClick,
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.RotateCcw, "size-3.5 shrink-0 pointer-events-none"),
                new UIText(ReplayText),
            ],
        };
        replayBtn.Attributes["type"] = "button";
        replayBtn.Attributes["data-slot"] = "arc-typewriter-terminal-replay";
        replayBtn.Attributes["data-visible"] = showReplay ? "true" : "false";
        replayBtn.Attributes["aria-label"] = ReplayText;
        if (!showReplay)
        {
            replayBtn.Attributes["aria-hidden"] = "true";
            replayBtn.TabIndex = -1;
        }
        rightActions.Add(replayBtn);

        var titleBar = new Div
        {
            Class = "flex shrink-0 items-center border-b border-border-subtle bg-surface-muted select-none",
            Style = FormattableString.Invariant(
                $"height: {TypewriterTerminalPainter.TitleBarHeight}px; padding: 0 {TypewriterTerminalPainter.TitleBarPadRight}px 0 {TypewriterTerminalPainter.TitleBarPadLeft}px;"),
            Children =
            [
                new Div
                {
                    Class = "flex flex-1 min-w-0 items-center justify-start",
                    Children = [dots],
                },
                new UIText(titleText)
                {
                    Class = "shrink min-w-0 truncate px-3 text-center font-mono text-xs text-secondary",
                },
                new Div
                {
                    Class = "flex flex-1 min-w-0 items-center justify-end gap-1",
                    Children = rightActions,
                },
            ],
        };
        titleBar.Attributes["data-slot"] = "arc-typewriter-terminal-titlebar";

        var screenSurface = new DrawingSurface
        {
            Ref = _screenSurfaceRef,
            Class = "block w-full",
            Measure = MeasureScreen,
            Draw = PaintScreen,
            AlwaysRepaint = true,
            ClipToBounds = true,
        };
        screenSurface.Attributes["data-slot"] = "arc-typewriter-terminal-screen";
        screenSurface.Attributes["role"] = "document";
        screenSurface.Attributes["aria-label"] = GetTranscript();

        var scrollArea = new Div
        {
            ScrollController = _scrollController,
            Class = Height.HasValue
                ? "flex-1 min-h-0 w-full overflow-y-auto overflow-x-hidden"
                : "w-full overflow-y-auto overflow-x-hidden",
            Style = Height.HasValue ? null : "flex: 1 1 auto; min-height: 0;",
            Children = [screenSurface],
        };
        scrollArea.Attributes["data-slot"] = "arc-typewriter-terminal-scroll";

        var styleParts = new StringBuilder();
        if (Height.HasValue && double.IsFinite(Height.Value) && Height.Value > 0.0)
        {
            styleParts.Append(FormattableString.Invariant($"height: {Height.Value:0.##}px; "));
        }
        if (MaxWidth.HasValue && double.IsFinite(MaxWidth.Value) && MaxWidth.Value > 0.0)
        {
            styleParts.Append(FormattableString.Invariant($"max-width: {MaxWidth.Value:0.##}px; "));
        }

        var root = new Div
        {
            Ref = _rootRef,
            TabIndex = 0,
            Style = styleParts.Length > 0 ? styleParts.ToString() : null,
            OnKeyDown = OnKeyDown,
            Children =
            [
                titleBar,
                scrollArea,
            ],
        };
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = titleText;
        root.Attributes["aria-description"] = GetTranscript();
        root.Attributes["data-playing"] = _isPlaying ? "true" : "false";
        root.Attributes["data-finished"] = _isFinished ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-typewriter-terminal",
            "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-4 focus-visible:ring-offset-background",
            Class,
            Rest);
    }

    private static Node BuildWindowDot(Color color)
    {
        string bg = ArcSpecialParts.CssColor(color, TypewriterTerminalPainter.DotOpacity);
        return new Span
        {
            Class = "inline-block shrink-0 rounded-full",
            Style = FormattableString.Invariant(
                $"width: {TypewriterTerminalPainter.DotSize}px; height: {TypewriterTerminalPainter.DotSize}px; background-color: {bg};"),
        };
    }
}
