using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Continuous horizontal row of customer wordmarks with Play/Pause toggle, hover pause,
/// speed selector, soft edge masks, and zero-rebuild 60Hz+ seamless <c>translate3d</c> scrolling.
/// </summary>
public sealed partial class LogoMarquee : Component
{
    private const double GapPx = 16.0;
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static readonly string[] DefaultLogos =
    [
        "KESTREL", "NORTHWIND", "SOLSTICE", "VERIDIAN", "HALCYON", "MERIDIAN", "HYPERION", "VANGUARD",
    ];

    private static readonly string[] SpeedLabels = ["Slow", "Normal", "Fast"];
    private static readonly double[] SpeedPxPerSec = [32.0, 60.0, 108.0];

    private readonly State<bool> _playing = new(true);
    private readonly State<int> _speedIndex = new(1);
    private readonly Ref<Element> _trackRef = new();
    private readonly Ref<Element> _firstHalfRef = new();

    private double _offsetPx;
    private bool _hovered;
    private int _buildVersion;
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private Action? _tickAction;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    public string Eyebrow { get; set; } = "Powering modern engineering teams worldwide";
    public IReadOnlyList<string>? Logos { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    protected override Node Build()
    {
        var logos = Logos is { Count: > 0 } ? Logos : DefaultLogos;
        bool playing = _playing.Value;
        int speedIdx = Math.Clamp(_speedIndex.Value, 0, SpeedPxPerSec.Length - 1);
        bool allowMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

        _buildVersion++;
        UseEffect(() =>
        {
            ApplyTrackPose();
            return null;
        }, _buildVersion);

        UseEffect(() =>
        {
            if (playing && allowMotion)
            {
                EnsureTimer();
            }
            else
            {
                StopTimer();
            }
            return null;
        }, playing, allowMotion, speedIdx);

        Node BuildHalf(Ref<Element>? halfRef, string keyPrefix, bool ariaHidden)
        {
            var items = new NodeList(logos.Count);
            for (int i = 0; i < logos.Count; i++)
            {
                items.Add(new Div
                {
                    Key = $"{keyPrefix}-{i}",
                    Class = "inline-flex items-center gap-2 rounded-pill border border-border-subtle bg-surface-raised px-4 py-2 text-xs font-bold tracking-[0.18em] text-secondary shrink-0 select-none",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Sparkles, "size-3 text-accent"),
                        new UIText(logos[i]),
                    ],
                });
            }
            var group = new Div
            {
                Key = keyPrefix,
                Ref = halfRef,
                Class = "flex items-center gap-4 shrink-0 whitespace-nowrap",
                Children = items,
            };
            if (ariaHidden) group.Attributes["aria-hidden"] = "true";
            return group;
        }

        var speedPills = new NodeList(SpeedLabels.Length);
        for (int i = 0; i < SpeedLabels.Length; i++)
        {
            int captured = i;
            speedPills.Add(BlockParts.PillButton(SpeedLabels[i], i == speedIdx, () => _speedIndex.Value = captured));
        }

        var controls = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new Button
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _playing.Value = !_playing.Peek(),
                    Children =
                    [
                        BlockParts.Glyph(playing ? ArcIcons.Pause : ArcIcons.Play, "size-3.5"),
                        new UIText(playing ? "Pause" : "Play"),
                    ],
                },
                new Div { Class = "flex items-center gap-1", Children = speedPills },
            ],
        };

        var track = new Div
        {
            Ref = _trackRef,
            Class = "flex items-center gap-4 whitespace-nowrap will-change-transform",
            Children =
            [
                BuildHalf(_firstHalfRef, "half-a", ariaHidden: false),
                BuildHalf(null, "half-b", ariaHidden: true),
            ],
        };

        var viewport = new Div
        {
            Class = "relative overflow-hidden py-6 px-4 bg-surface",
            OnPointerEnter = _ => _hovered = true,
            OnPointerLeave = _ =>
            {
                _hovered = false;
                _hasLastTickTime = false;
            },
            Children =
            [
                track,
                new Div
                {
                    Class = "pointer-events-none absolute inset-y-0 left-0 w-10 bg-gradient-to-r from-surface to-transparent",
                },
                new Div
                {
                    Class = "pointer-events-none absolute inset-y-0 right-0 w-10 bg-gradient-to-l from-surface to-transparent",
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-logo-marquee",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Customer marquee", Eyebrow, controls, ArcIcons.Globe),
                viewport,
            ]);
    }

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _tickAction ??= Tick;
        _hasLastTickTime = false;
        _timer = clock.Schedule(s_frameStep, _tickAction);
    }

    private void Tick()
    {
        _timer = null;
        if (!IsMounted || !_playing.Peek() || Root?.Clock is not { } clock) return;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _hasLastTickTime = false;
            return;
        }

        if (DemoViewport.Enabled && !_hovered &&
            (_viewport ??= new(_trackRef, EnsureTimer)).WaitIfHidden(Root))
            return;

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : (1.0 / 60.0);
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0005 || dt > 0.05) dt = 1.0 / 60.0;

        if (!_hovered)
        {
            int idx = Math.Clamp(_speedIndex.Peek(), 0, SpeedPxPerSec.Length - 1);
            double halfW = _firstHalfRef.Current is { } halfEl && halfEl.BoundingRect.Width > 32f
                ? halfEl.BoundingRect.Width + GapPx
                : 960.0;

            _offsetPx += SpeedPxPerSec[idx] * dt;
            if (_offsetPx >= halfW)
            {
                _offsetPx %= halfW;
            }

            ApplyTrackPose();
        }

        _timer = clock.Schedule(s_frameStep, _tickAction!);
    }

    private void ApplyTrackPose()
    {
        if (_trackRef.Current is not { } trackEl) return;
        float tx = -(float)Math.Round(_offsetPx, 2);
        if (tx == 0f)
        {
            trackEl.ClearVisualOverride();
            return;
        }
        trackEl.SetVisualOverride(new VisualProps { TranslateX = tx });
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasLastTickTime = false;
    }
}
