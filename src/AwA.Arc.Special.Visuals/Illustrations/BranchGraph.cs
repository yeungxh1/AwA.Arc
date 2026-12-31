using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Git pull request integration strategy previewed by <see cref="BranchGraph"/>.</summary>
public enum BranchGraphStrategy
{
    Before,
    Merge,
    Rebase,
    Squash,
}

/// <summary>Visual role of a commit node inside <see cref="BranchGraph"/>.</summary>
public enum BranchGraphCommitKind
{
    Commit,
    Branch,
    Merge,
}

/// <summary>Single commit entry in a <see cref="BranchGraph"/> history (listed oldest first; newest renders on top).</summary>
public sealed record BranchGraphCommit(
    string Id,
    string Branch,
    string Message,
    string Author = "",
    string? Hash = null,
    string Date = "",
    BranchGraphCommitKind Kind = BranchGraphCommitKind.Commit,
    string? Tag = null,
    int? Additions = null,
    int? Deletions = null)
{
    /// <summary>Parent commit ids separated by commas, spaces, or semicolons (first parent on this branch).</summary>
    public string? Parents { get; init; }

    /// <summary>Optional extended commit message body shown in the detail card (up to 2 lines).</summary>
    public string? Body { get; init; }

    /// <summary>Optional number of files changed, displayed in the detail card footer.</summary>
    public int? Files { get; init; }

    /// <summary>Optional author avatar hue override when <see cref="AuthorAvatar"/> is not provided.</summary>
    public Color? AuthorColor { get; init; }

    /// <summary>Optional author avatar bitmap.</summary>
    public Bitmap? AuthorAvatar { get; init; }
}

/// <summary>
/// Interactive git commit graph that previews how a pull request lands under Before, Merge, Rebase, and Squash
/// strategies with dynamic lane allocation, S-curve cubic Bezier branch-off &amp; merge connectors, first-load sweep,
/// lifted flying commit cards with landing rings, OKLab hash rewrite flash, branch ref pills, and floating commit
/// detail inspection — rendered via a single <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class BranchGraph : Component
{
    /// <summary>Pause after a strategy transition settles before autoplay picks the next strategy (seconds at speed 1).</summary>
    public const double DwellSeconds = 2.6;

    /// <summary>Maximum remaining wait after pointer leaves the stage during autoplay.</summary>
    public const double ResumeAfterHoverSeconds = 1.2;

    /// <summary>Card width threshold below which the strategy control stacks onto a second header row.</summary>
    public const double NarrowWidth = 600.0;

    private static readonly BranchGraphStrategy[] s_strategies =
    [
        BranchGraphStrategy.Before,
        BranchGraphStrategy.Merge,
        BranchGraphStrategy.Rebase,
        BranchGraphStrategy.Squash,
    ];

    private static readonly BranchGraphStrategy[] s_cycle =
    [
        BranchGraphStrategy.Rebase,
        BranchGraphStrategy.Merge,
        BranchGraphStrategy.Squash,
        BranchGraphStrategy.Before,
    ];

    private static readonly IReadOnlyList<BranchGraphCommit> s_sample = BranchGraphSamples.CreateCommits();
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _stageRef = new();
    private readonly BranchGraphStageEngine _engine = new();
    private State<BranchGraphStrategy> _strategy = new(BranchGraphStrategy.Before);
    private State<bool> _playing = new(true);
    private readonly State<bool> _narrow = new(false);
    private bool _stateSeeded;

    private BranchGraphModel? _model;
    private IReadOnlyList<BranchGraphCommit> _history = Array.Empty<BranchGraphCommit>();
    private bool _usesSample;
    private int _modelKey;
    private BranchGraphStrategy? _lastControlledStrategy;
    private BranchGraphCommit? _lastSelectedCommitProp;
    private bool _hasLastSelectedCommitProp;
    private int _revealedCount;
    private bool _stageFocusVisible;
    private bool _hovered;
    private bool _cycle;
    private int _cycleStep;
    private double _dwellRemaining;
    private bool _userInteracted;
    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private double _lastTickMs = double.NaN;

    // Public properties (backwards-compatible + full official Arc surface)
    public string? Title { get; set; }
    public string? PullRequestTitle { get; set; }
    public int PullRequestNumber { get; set; }
    public string? SourceBranch { get; set; }
    public string? TargetBranch { get; set; }
    public IReadOnlyList<BranchGraphCommit>? Commits { get; set; }
    public BranchGraphStrategy? Strategy { get; set; }
    public BranchGraphStrategy DefaultStrategy { get; set; } = BranchGraphStrategy.Before;
    public bool AutoPlay { get; set; } = true;
    public bool StartsFinished { get; set; }
    public bool AreControlsVisible { get; set; } = true;
    public bool ShowPlaybackControls { get; set; } = true;
    public double Speed { get; set; } = 1.0;
    private BranchGraphLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public BranchGraphLabels Labels
    {
        get => _labelsOverride ?? BranchGraphLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }
    public BranchGraphCommit? SelectedCommit { get; set; }
    public ArcMotionLevel? MotionLevelOverride { get; set; }
    public Action<BranchGraphStrategy>? OnStrategyChanged { get; set; }
    public Action<BranchGraphCommit>? OnSelectCommit { get; set; }
    public Action<BranchGraphCommit?>? OnSelectedCommitChanged { get; set; }
    public Action<BranchGraphCommit, int, BranchGraphCommitKind>? OnCommitDrawn { get; set; }
    public Action<BranchGraph>? OnReady { get; set; }
    public string? Class { get; set; }
    public string? Style { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Inspection / programmatic accessors
    public BranchGraphStrategy CurrentStrategy => Strategy ?? _strategy.Peek();
    public bool IsPlaying => _playing.Peek();
    public bool IsCycling => _cycle;
    public int RevealedCount => _revealedCount;
    public string SummaryText => _model?[CurrentStrategy].Summary ?? string.Empty;
    public string HeadingText => Title is not null ? Title : EffectiveTitle ?? "Branch history";

    internal BranchGraphStageEngine StageEngine => _engine;
    internal BranchGraphModel? GraphModel => _model;

    private BranchGraphLabels EffectiveLabels => _labelsOverride ?? BranchGraphLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private void RefreshLabels()
    {
        if (_labelsOverride is null)
        {
            _ = BranchGraphLabels.ResolveCached(ArcLocalization.ResolveManager(this));
        }
    }

    private string? EffectiveTitle => !string.IsNullOrWhiteSpace(PullRequestTitle)
        ? PullRequestTitle
        : (_usesSample ? BranchGraphSamples.PullRequestTitle : null);

    private int EffectiveNumber => PullRequestNumber > 0
        ? PullRequestNumber
        : (_usesSample ? BranchGraphSamples.PullRequestNumber : 0);

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    private bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;
    private double SafeSpeed => double.IsNaN(Speed) || Speed < 0.0 ? 0.0 : Speed;
    private bool Animates => IsFullMotion && SafeSpeed > 0.0;

    protected override void OnMount()
    {
        RefreshLabels();
        BranchGraphStrategy initial = Strategy ?? DefaultStrategy;
        if (_strategy.Peek() != initial)
        {
            _strategy.Value = initial;
        }
        _lastControlledStrategy = Strategy;
        RebuildModel(initial, isMount: true);

        bool canAutoPlay = AutoPlay && !StartsFinished && !Strategy.HasValue && IsFullMotion && _model is { MergeItem: >= 0 };
        _cycle = canAutoPlay;
        if (_playing.Peek() != canAutoPlay)
        {
            _playing.Value = canAutoPlay;
        }
        _cycleStep = 0;
        _dwellRemaining = DwellSeconds;

        if (StartsFinished || !Animates)
        {
            _engine.ShowAll();
        }
        else
        {
            _engine.StartSweep(animates: true);
        }

        if (SelectedCommit is not null)
        {
            _lastSelectedCommitProp = SelectedCommit;
            _hasLastSelectedCommitProp = true;
            _engine.SetActiveCommit(SelectedCommit, animates: false);
        }

        OnReady?.Invoke(this);
        EnsureLoop();
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    /// <summary>Switches to <paramref name="next"/> strategy (animated at full motion, instant otherwise).</summary>
    public void SelectStrategy(BranchGraphStrategy next, bool fromUser = true)
    {
        if (fromUser)
        {
            _userInteracted = true;
            StopCycle();
        }

        BranchGraphStrategy prev = CurrentStrategy;
        if (prev == next && !fromUser)
        {
            return;
        }

        _strategy.Value = next;
        _engine.GoTo(next, Animates);
        OnStrategyChanged?.Invoke(next);
        InvalidateSurface(layoutChanged: true);
        EnsureLoop();
    }

    /// <summary>Starts or resumes the autoplay strategy cycle.</summary>
    public void Play()
    {
        if (!IsFullMotion || Strategy.HasValue || _model is not { MergeItem: >= 0 })
        {
            return;
        }
        _userInteracted = true;
        _cycle = true;
        _playing.Value = true;
        _dwellRemaining = Math.Min(_dwellRemaining > 0.0 ? _dwellRemaining : DwellSeconds, 0.8);
        EnsureLoop();
    }

    /// <summary>Pauses the autoplay strategy cycle (manual strategy picks still animate).</summary>
    public void Pause()
    {
        _userInteracted = true;
        _cycle = false;
        _playing.Value = false;
    }

    /// <summary>Toggles autoplay cycle play/pause.</summary>
    public void TogglePlay()
    {
        if (_playing.Peek()) Pause();
        else Play();
    }

    /// <summary>Advances to the next strategy in the preview order.</summary>
    public void StepForward()
    {
        _userInteracted = true;
        StopCycle();
        int nextIdx = ((int)CurrentStrategy + 1) % s_strategies.Length;
        SelectStrategy(s_strategies[nextIdx], fromUser: true);
    }

    /// <summary>Re-runs the first-load sweep from Before and resumes autoplay when full motion is active.</summary>
    public void Restart()
    {
        _revealedCount = 0;
        _strategy.Value = BranchGraphStrategy.Before;
        if (_model is not null)
        {
            _engine.SetModel(_model, BranchGraphStrategy.Before, drawn: false);
            if (Animates)
            {
                _engine.StartSweep(animates: true);
            }
            else
            {
                _engine.ShowAll();
            }
        }
        _cycleStep = 0;
        _dwellRemaining = DwellSeconds;
        bool canPlay = !Strategy.HasValue && IsFullMotion && _model is { MergeItem: >= 0 };
        _cycle = canPlay;
        _playing.Value = canPlay;
        InvalidateSurface(layoutChanged: true);
        EnsureLoop();
    }

    /// <summary>Programmatically hovers an item index in the stage (-1 to clear).</summary>
    public void HoverItem(int itemIndex)
    {
        if (_engine.SetHover(itemIndex, Animates))
        {
            InvalidateSurface(layoutChanged: false);
            EnsureLoop();
        }
    }

    /// <summary>Programmatically selects/pins an item index in the stage (-1 to clear).</summary>
    public void SelectItem(int itemIndex)
    {
        StopCycle();
        if (_engine.SetActive(itemIndex, Animates))
        {
            InvalidateSurface(layoutChanged: false);
            EnsureLoop();
        }
    }

    /// <summary>Clears any pinned commit inspection card.</summary>
    public void ClearSelection() => SelectItem(-1);

    private void StopCycle()
    {
        _cycle = false;
        if (_playing.Peek())
        {
            _playing.Value = false;
        }
    }

    private void SyncProps()
    {
        if (!_stateSeeded)
        {
            _stateSeeded = true;
            BranchGraphStrategy initial = Strategy ?? DefaultStrategy;
            if (_strategy.Peek() != initial)
            {
                _strategy = new(initial);
            }
            _lastControlledStrategy = Strategy;
            RebuildModel(initial, isMount: false);

            bool canAutoPlay = AutoPlay && !StartsFinished && !Strategy.HasValue && IsFullMotion && _model is { MergeItem: >= 0 };
            _cycle = canAutoPlay;
            if (_playing.Peek() != canAutoPlay)
            {
                _playing = new(canAutoPlay);
            }
            _cycleStep = 0;
            _dwellRemaining = DwellSeconds;
            if (StartsFinished || !Animates)
            {
                _engine.ShowAll();
            }
            else
            {
                _engine.StartSweep(animates: true);
            }
            EnsureLoop();
        }
        else
        {
            int key = ComputeModelKey();
            if (_model is null || key != _modelKey)
            {
                RebuildModel(Strategy ?? _strategy.Peek(), isMount: false);
                if (StartsFinished || !Animates)
                {
                    _engine.ShowAll();
                }
                else
                {
                    _engine.StartSweep(animates: true);
                }
                EnsureLoop();
            }

            if (Strategy != _lastControlledStrategy)
            {
                _lastControlledStrategy = Strategy;
                if (Strategy.HasValue)
                {
                    _cycle = false;
                    if (_playing.Peek())
                    {
                        _playing = new(false);
                    }
                    if (_strategy.Peek() != Strategy.Value)
                    {
                        _strategy = new(Strategy.Value);
                    }
                    _engine.GoTo(Strategy.Value, Animates);
                    EnsureLoop();
                }
            }
        }

        if (!_hasLastSelectedCommitProp || !ReferenceEquals(_lastSelectedCommitProp, SelectedCommit))
        {
            _lastSelectedCommitProp = SelectedCommit;
            _hasLastSelectedCommitProp = true;
            if (SelectedCommit is not null)
            {
                _engine.SetActiveCommit(SelectedCommit, Animates);
                EnsureLoop();
            }
        }

        if (!Animates && _engine.NeedsFrames())
        {
            _engine.Settle(animates: false);
        }
    }

    private int ComputeModelKey()
    {
        var hc = new HashCode();
        hc.Add(Commits);
        hc.Add(Commits?.Count ?? -1);
        if (Commits is { Count: > 0 })
        {
            hc.Add(Commits[0].Id, StringComparer.Ordinal);
            hc.Add(Commits[^1].Id, StringComparer.Ordinal);
        }
        hc.Add(PullRequestTitle, StringComparer.Ordinal);
        hc.Add(PullRequestNumber);
        hc.Add(SourceBranch, StringComparer.Ordinal);
        hc.Add(TargetBranch, StringComparer.Ordinal);
        hc.Add(EffectiveLabels);
        return hc.ToHashCode();
    }

    private void RebuildModel(BranchGraphStrategy strategy, bool isMount)
    {
        if (Commits is { Count: > 0 } custom)
        {
            _history = custom;
            _usesSample = false;
        }
        else
        {
            _history = s_sample;
            _usesSample = true;
        }

        _modelKey = ComputeModelKey();
        _revealedCount = 0;
        var labels = EffectiveLabels;
        _model = BranchGraphModel.Build(_history, labels, EffectiveTitle, EffectiveNumber, SourceBranch, TargetBranch);
        _engine.ConfigureCallbacks(
            labels,
            item =>
            {
                if (item.Commit is not null)
                {
                    _revealedCount = Math.Min(_history.Count, _revealedCount + 1);
                    OnCommitDrawn?.Invoke(item.Commit, item.CommitIndex, item.Kind);
                }
            },
            commit =>
            {
                if (commit is not null)
                {
                    OnSelectCommit?.Invoke(commit);
                }
                OnSelectedCommitChanged?.Invoke(commit);
            });
        _engine.SetModel(_model, strategy, drawn: !isMount && (StartsFinished || !Animates));
    }

    private bool ShouldRunLoop()
        => IsMounted && (_engine.NeedsFrames() || (_cycle && _playing.Peek() && !Strategy.HasValue && Animates && _model is { MergeItem: >= 0 }));

    private Action? _onFrameTickAction;

    private void EnsureLoop()
    {
        if (_loopTimer is not null || Root?.Clock is null || !ShouldRunLoop())
        {
            return;
        }
        _lastTickMs = Root.Clock.Now.TotalMilliseconds;
        _onFrameTickAction ??= OnFrameTick;
        _loopTimer = Root.Clock.Schedule(s_frameInterval, _onFrameTickAction);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
        _lastTickMs = double.NaN;
    }

    private void OnFrameTick()
    {
        _loopTimer = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && (_viewport ??= new(_stageRef, EnsureLoop)).WaitIfHidden(Root))
            return;

        double nowMs = Root?.Clock?.Now.TotalMilliseconds ?? (_lastTickMs + 16.0);
        double dt = double.IsNaN(_lastTickMs) ? 0.016 : Math.Clamp((nowMs - _lastTickMs) / 1000.0, 0.001, 0.08);
        _lastTickMs = nowMs;

        bool animates = Animates;
        var (layoutChanged, stageNeedsFrames) = _engine.Tick(dt, SafeSpeed, animates);

        if (_cycle && _playing.Peek() && !Strategy.HasValue && animates && _model is { MergeItem: >= 0 })
        {
            if (!_hovered && _engine.RemainingSeconds <= 0.001)
            {
                _dwellRemaining -= dt * SafeSpeed;
                if (_dwellRemaining <= 0.0)
                {
                    BranchGraphStrategy next = s_cycle[_cycleStep % s_cycle.Length];
                    _cycleStep++;
                    _dwellRemaining = DwellSeconds;
                    _strategy.Value = next;
                    _engine.GoTo(next, animates: true);
                    OnStrategyChanged?.Invoke(next);
                    layoutChanged = true;
                    stageNeedsFrames = true;
                }
            }
        }

        InvalidateSurface(layoutChanged);

        if (stageNeedsFrames || ShouldRunLoop())
        {
            EnsureLoop();
        }
    }

    private void InvalidateSurface(bool layoutChanged)
    {
        if (_stageRef.Current is DrawingSurfaceElement surface)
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

    // ---- Stage input handlers ----

    private (Point LocalPt, double Width) GetStageLocalPoint(PointerEvent e)
    {
        var el = _stageRef.Current ?? e.CurrentTarget;
        if (el is null) return (e.Position, _engine.StageWidth);
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f) b = el.GetBoundingClientRect();
        double w = b.Width > 0f ? b.Width : _engine.StageWidth;
        return (new Point(e.Position.X - b.Left, e.Position.Y - b.Top), w);
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch) return;
        var (pt, width) = GetStageLocalPoint(e);
        int item = _engine.ItemAt(pt, width);
        bool changed = _engine.SetHover(item, Animates);
        _hovered = true;
        if (changed)
        {
            InvalidateSurface(layoutChanged: false);
            EnsureLoop();
        }
    }

    private void OnStagePointerLeave(PointerEvent _)
    {
        bool changed = _engine.SetHover(-1, Animates);
        if (_hovered)
        {
            _hovered = false;
            if (_cycle && _playing.Peek() && _dwellRemaining > ResumeAfterHoverSeconds)
            {
                _dwellRemaining = ResumeAfterHoverSeconds;
            }
        }
        if (changed)
        {
            InvalidateSurface(layoutChanged: false);
            EnsureLoop();
        }
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        if (e.PointerType != PointerType.Touch && e.Button != PointerButtons.Left) return;
        _userInteracted = true;
        StopCycle();
        var (pt, width) = GetStageLocalPoint(e);
        int item = _engine.ItemAt(pt, width);
        int nextActive = item >= 0 && item == _engine.ActiveItem ? -1 : item;
        _engine.SetActive(nextActive, Animates);
        _stageRef.Current?.Focus();
        InvalidateSurface(layoutChanged: false);
        EnsureLoop();
    }

    private void OnStageKeyDown(KeyEvent e)
    {
        if (e.Modifiers != KeyModifiers.None) return;
        if (_engine.HandleKeyDown(e.Key, Animates))
        {
            _userInteracted = true;
            StopCycle();
            _stageFocusVisible = true;
            e.PreventDefault();
            e.StopPropagation();
            InvalidateSurface(layoutChanged: false);
            EnsureLoop();
        }
    }

    private void OnStageFocus(FocusEvent _)
    {
        _stageFocusVisible = true;
        _engine.OnGotKeyboardFocus(Animates);
        InvalidateSurface(layoutChanged: false);
        EnsureLoop();
    }

    private void OnStageBlur(FocusEvent _)
    {
        _stageFocusVisible = false;
        InvalidateSurface(layoutChanged: false);
    }

    private void OnStageBoxChanged(Rect box, float _)
    {
        bool isNarrow = box.Width > 1f && (box.Width + 18f) < (float)NarrowWidth;
        if (isNarrow != _narrow.Peek())
        {
            _narrow.Value = isNarrow;
        }
    }

    // ---- Build ----

    protected override Node Build()
    {
        RefreshLabels();
        SyncProps();
        var tokens = ArcThemeManager.Tokens;
        var labels = EffectiveLabels;
        var strat = Strategy ?? _strategy.Value;
        bool isPlaying = _userInteracted ? _playing.Value : (AutoPlay && !StartsFinished && !Strategy.HasValue && _playing.Value);
        bool narrow = _narrow.Value;
        bool hasPr = _model is { MergeItem: >= 0 };

        // Heading: GitBranch icon + Title + #Number (official BranchGraphTheme.axaml)
        var headingChildren = new NodeList(3)
        {
            ArcSpecialParts.Glyph(ArcIcons.GitBranch, "size-4 text-muted shrink-0"),
            new UIText(HeadingText)
            {
                Class = "text-[15px] font-medium text-foreground truncate",
            },
        };
        int number = EffectiveNumber;
        if (number > 0)
        {
            headingChildren.Add(new UIText(FormattableString.Invariant($"#{number}"))
            {
                Class = "text-[13px] text-muted shrink-0 tabular-nums",
            });
        }

        var heading = new Div
        {
            Class = "flex items-center gap-2 min-w-0 flex-1",
            Children = headingChildren,
        };

        var headerChildren = new NodeList(2);
        if (HeadingText.Length > 0)
        {
            headerChildren.Add(heading);
        }

        if (AreControlsVisible && hasPr)
        {
            headerChildren.Add(BuildStrategyBar(strat, labels, narrow, IsFullMotion));
        }

        var header = new Div
        {
            Class = ArcSpecialParts.Cn(
                "flex items-center justify-between gap-2 min-h-[46px]",
                narrow ? "flex-col items-stretch px-3 py-1" : "flex-row pl-4 pr-1 py-1"),
            Children = headerChildren,
        };

        // Stage: single DrawingSurface with ClipToBounds=false so lifted cards & floating detail card shadows never clip
        var stageSurface = new DrawingSurface(ctx =>
        {
            _engine.Render(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), _stageFocusVisible);
        })
        {
            Ref = _stageRef,
            ClipToBounds = false,
            Measure = ctx =>
            {
                float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f ? ctx.AvailableWidth : 640f;
                float h = (float)_engine.StageHeightFor(_engine.RowsShown);
                return new Size(w, h);
            },
            OnContentBoxChanged = OnStageBoxChanged,
            TabIndex = 0,
            Role = Role.List,
            AriaLabel = labels.CommitList + ". " + SummaryText,
            Class = "block w-full select-none outline-none cursor-pointer",
            OnPointerMove = OnStagePointerMove,
            OnPointerLeave = OnStagePointerLeave,
            OnPointerDown = OnStagePointerDown,
            OnKeyDown = OnStageKeyDown,
            OnFocus = OnStageFocus,
            OnBlur = OnStageBlur,
        };
        stageSurface.Attributes["data-slot"] = "arc-branch-graph-stage";

        // Footer: summary line + subtle playback controls (official summary + play/pause/step)
        var summaryNode = new UIText(SummaryText)
        {
            Class = "text-[13px] text-secondary flex-1 min-w-[180px]",
            Style = "line-height: 18.2px;",
        };
        summaryNode.Attributes["data-slot"] = "arc-branch-graph-summary";

        var footerChildren = new NodeList(2) { summaryNode };
        if (ShowPlaybackControls && AreControlsVisible && hasPr && !Strategy.HasValue)
        {
            var playBtn = new UIButton
            {
                AriaLabel = isPlaying ? "Pause autoplay" : "Play autoplay",
                Class = "inline-flex items-center gap-1 rounded-pill px-2.5 h-[28px] text-xs font-medium text-secondary hover:text-foreground hover:bg-surface-muted border border-border-subtle bg-surface-raised/60 transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => TogglePlay(),
                Children =
                [
                    ArcSpecialParts.Glyph(isPlaying ? ArcIcons.Pause : ArcIcons.Play, "size-3 shrink-0"),
                    new UIText(isPlaying ? "Pause" : "Play"),
                ],
            };
            playBtn.Attributes["type"] = "button";
            playBtn.Attributes["data-slot"] = "arc-branch-graph-play";

            var stepBtn = new UIButton
            {
                AriaLabel = "Next strategy",
                Class = "inline-flex items-center gap-1 rounded-pill px-2.5 h-[28px] text-xs font-medium text-secondary hover:text-foreground hover:bg-surface-muted border border-border-subtle bg-surface-raised/60 transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => StepForward(),
                Children =
                [
                    ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-3 shrink-0"),
                    new UIText("Step"),
                ],
            };
            stepBtn.Attributes["type"] = "button";
            stepBtn.Attributes["data-slot"] = "arc-branch-graph-step";

            footerChildren.Add(new Div
            {
                Class = "flex items-center gap-1.5 shrink-0",
                Children = [playBtn, stepBtn],
            });
        }

        var footer = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 min-h-[32px] px-4 pb-1",
            Children = footerChildren,
        };

        string cardRadius = tokens.RadiusSurface <= 0.01 ? "0px" : "24px";
        string baseStyle = FormattableString.Invariant($"border-radius:{cardRadius};padding:8px;");
        string combinedStyle = string.IsNullOrWhiteSpace(Style) ? baseStyle : baseStyle + Style;

        var root = new Div
        {
            Role = Role.Group,
            AriaLabel = _model is { Source: { } src } && HeadingText.Length > 0
                ? labels.GraphName(HeadingText, src, _model.Target)
                : HeadingText,
            Style = combinedStyle,
            Children =
            [
                header,
                new Div { Class = "mt-2 w-full", Children = [stageSurface] },
                new Div { Class = "mt-2 w-full", Children = [footer] },
            ],
        };
        root.Attributes["data-strategy"] = strat.ToString().ToLowerInvariant();
        root.Attributes["data-playing"] = isPlaying ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-branch-graph",
            "relative flex w-full max-w-[920px] flex-col border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private Node BuildStrategyBar(BranchGraphStrategy activeStrategy, BranchGraphLabels labels, bool narrow, bool fullMotion)
    {
        int activeIdx = (int)activeStrategy;
        var segChildren = new NodeList(5);

        // Gliding raised pill indicator (official BranchGraphStrategyBar: SurfaceRaised, BorderSubtle, ShadowResting, RadiusPill)
        var indicator = new Span
        {
            Key = "__bg-strategy-pill",
            Class = ArcSpecialParts.Cn(
                "pointer-events-none absolute top-0 bottom-0 z-0 rounded-pill border border-border-subtle bg-surface-raised shadow-resting",
                fullMotion ? "transition-all duration-300" : null),
            Style = FormattableString.Invariant($"left:{activeIdx * 25}%;width:25%;"),
        };
        segChildren.Add(indicator);

        for (int i = 0; i < s_strategies.Length; i++)
        {
            var s = s_strategies[i];
            bool active = s == activeStrategy;
            string label = s switch
            {
                BranchGraphStrategy.Before => labels.Before,
                BranchGraphStrategy.Merge => labels.Merge,
                BranchGraphStrategy.Rebase => labels.Rebase,
                _ => labels.Squash,
            };
            var btn = new UIButton
            {
                Key = label,
                Role = Role.Radio,
                Class = ArcSpecialParts.Cn(
                    "relative z-10 inline-flex items-center justify-center rounded-pill min-h-[32px] min-w-[64px] px-3 text-[13px] font-normal whitespace-nowrap border-0 bg-transparent cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    fullMotion ? "transition-colors duration-150" : null,
                    active ? "text-foreground" : "text-secondary hover:text-foreground"),
                OnClick = _ => SelectStrategy(s, fromUser: true),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-checked"] = active ? "true" : "false";
            btn.Attributes["data-state"] = active ? "active" : "inactive";
            btn.Attributes["data-slot"] = s switch
            {
                BranchGraphStrategy.Before => "arc-branch-graph-strategy-before",
                BranchGraphStrategy.Merge => "arc-branch-graph-strategy-merge",
                BranchGraphStrategy.Rebase => "arc-branch-graph-strategy-rebase",
                _ => "arc-branch-graph-strategy-squash",
            };
            segChildren.Add(btn);
        }

        var track = new Div
        {
            Class = "relative grid grid-cols-4 items-center w-full",
            Children = segChildren,
        };

        var bar = new Div
        {
            AriaLabel = labels.StrategyGroup,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center rounded-pill border border-border-subtle bg-surface-muted p-[3px] shrink-0",
                narrow ? "w-full mt-2" : "ml-4"),
            Children = [track],
        };
        bar.Attributes["role"] = "radiogroup";
        bar.Attributes["data-slot"] = "arc-branch-graph-strategy-bar";
        return bar;
    }
}
