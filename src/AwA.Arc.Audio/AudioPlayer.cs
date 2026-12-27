using System;
using System.Globalization;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Audio;

/// <summary>
/// Full-featured AwAUI audio player component bridged to any <see cref="IAudioPlayer"/> (defaulting to
/// <see cref="ArcAudio.CreatePlayer"/>). Renders optional cover art, track title/subtitle, prev/next
/// playlist navigation, play/pause, authentic PCM WAV peak waveform drag-scrubber, elapsed/duration readout,
/// interactive volume bar, mute toggle, loop toggle, and keyboard shortcuts.
/// </summary>
public sealed partial class AudioPlayer : Component
{
    private const int WaveformBars = 48;

    private readonly State<int> _revision = new(0);
    private readonly Ref<Element> _waveRef = new();
    private readonly Ref<Element> _volumeRef = new();

    private IAudioPlayer? _ownedPlayer;
    private IAudioPlayer? _subscribedPlayer;
    private AudioSource? _loadedSource;
    private float[]? _peaks;
    private bool _scrubbingWave;
    private bool _scrubbingVolume;
    private bool _loopInitialized;
    private bool _inBuild;
    private int _buildCount;
    private int _paintVersion;
    private int _lastDisplayedPosSec = -1;
    private int _lastDisplayedDurSec = -1;
    private readonly Action<DrawingSurfacePaintContext> _drawWave;
    private readonly Action<DrawingSurfacePaintContext> _drawVolume;
    private readonly Action<DrawingSurfacePaintContext> _drawCover;

    internal int BuildCount => _buildCount;

    public AudioPlayer()
    {
        _drawWave = PaintWaveform;
        _drawVolume = PaintVolumeBar;
        _drawCover = PaintCover;
    }

    public IAudioPlayer? Player { get; set; }
    public AudioSource? Source { get; set; }
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public Action<DrawingContext, Rect>? DrawCover { get; set; }
    public Bitmap? Cover { get; set; }
    public bool ShowWaveform { get; set; } = true;
    public bool DefaultLoop { get; set; }
    public float Width { get; set; } = 460f;
    public Action? OnPrevious { get; set; }
    public Action? OnNext { get; set; }
    public Action<AudioPlaybackState>? OnStateChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public IAudioPlayer ActivePlayer => Player ?? (_ownedPlayer ??= ArcAudio.CreatePlayer());

    /// <summary>True when playback is running on a simulated (silent) backend rather than an audible native backend.</summary>
    public bool IsSimulated => Player is null ? ArcAudio.IsSimulated : Player is SimulatedAudioPlayer;

    protected override void OnUnmount()
    {
        Unsubscribe();
        _ownedPlayer?.Dispose();
        _ownedPlayer = null;
    }

    private void SyncPlayer(IAudioPlayer player)
    {
        if (!ReferenceEquals(_subscribedPlayer, player))
        {
            Unsubscribe();
            _subscribedPlayer = player;
            player.StateChanged += OnPlayerStateChanged;
            player.PositionChanged += OnPlayerTick;
            player.DurationChanged += OnPlayerTick;
        }

        if (!_loopInitialized && DefaultLoop)
        {
            _loopInitialized = true;
            player.IsLooping = true;
        }

        if (Source is not null && !SourcesEqual(_loadedSource, Source))
        {
            _loadedSource = Source;
            _peaks = Source is BytesAudioSource bytes ? WavFile.ComputePeaks(bytes.Data.Span, WaveformBars) : null;
            _ = player.LoadAsync(Source);
        }
    }

    private static bool SourcesEqual(AudioSource? a, AudioSource? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.GetType() != b.GetType()) return false;
        return (a, b) switch
        {
            (UriAudioSource ua, UriAudioSource ub) => ua.Uri == ub.Uri,
            (BytesAudioSource ba, BytesAudioSource bb) =>
                string.Equals(ba.MediaType, bb.MediaType, StringComparison.OrdinalIgnoreCase) &&
                ba.Data.Length == bb.Data.Length &&
                MemoryMarshal.TryGetArray(ba.Data, out var sa) &&
                MemoryMarshal.TryGetArray(bb.Data, out var sb) &&
                ReferenceEquals(sa.Array, sb.Array) && sa.Offset == sb.Offset && sa.Count == sb.Count,
            _ => false,
        };
    }

    private void Unsubscribe()
    {
        if (_subscribedPlayer is not null)
        {
            _subscribedPlayer.StateChanged -= OnPlayerStateChanged;
            _subscribedPlayer.PositionChanged -= OnPlayerTick;
            _subscribedPlayer.DurationChanged -= OnPlayerTick;
            _subscribedPlayer = null;
        }
    }

    private void OnPlayerStateChanged(object? sender, EventArgs e)
    {
        if (_inBuild) return;
        if (_subscribedPlayer is not null)
        {
            OnStateChanged?.Invoke(_subscribedPlayer.State);
        }
        _revision.Value = _revision.Peek() + 1;
    }

    private void OnPlayerTick(object? sender, EventArgs e)
    {
        if (_inBuild) return;
        InvalidateWaveSurface();
        if (_subscribedPlayer is { } p)
        {
            int posSec = (int)Math.Max(0.0, Math.Floor(p.Position.TotalSeconds));
            int durSec = (int)Math.Max(0.0, Math.Floor(p.Duration.TotalSeconds));
            if (posSec == _lastDisplayedPosSec && durSec == _lastDisplayedDurSec)
            {
                return;
            }
        }
        _revision.Value = _revision.Peek() + 1;
    }

    private void InvalidateWaveSurface()
    {
        (_waveRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateVolumeSurface()
    {
        (_volumeRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void PaintWaveform(DrawingSurfacePaintContext ctx)
    {
        var player = ActivePlayer;
        var tokens = ArcThemeManager.PeekTokens();
        double durationSec = Math.Max(0.0, player.Duration.TotalSeconds);
        double positionSec = Math.Clamp(player.Position.TotalSeconds, 0.0, durationSec > 0 ? durationSec : 0.0);
        float progress = durationSec > 0 ? (float)(positionSec / durationSec) : 0f;
        DrawWaveform(ctx.DrawingContext, ctx.ContentBox, progress, _peaks, ShowWaveform, tokens.Accent, tokens.BorderStrong);
    }

    private void PaintCover(DrawingSurfacePaintContext ctx)
    {
        var bounds = ctx.ContentBox;
        if (DrawCover is { } coverDraw) coverDraw(ctx.DrawingContext, bounds);
        else if (Cover is { IsDisposed: false } coverBmp) ctx.DrawingContext.DrawImage(coverBmp, bounds);
    }

    private void PaintVolumeBar(DrawingSurfacePaintContext ctx)
    {
        var player = ActivePlayer;
        var tokens = ArcThemeManager.PeekTokens();
        float volLevel = player.IsMuted ? 0f : (float)Math.Clamp(player.Volume, 0.0, 1.0);
        DrawVolumeBar(ctx.DrawingContext, ctx.ContentBox, volLevel, tokens.Accent, tokens.BorderStrong);
    }

    private void SeekFromClientX(IAudioPlayer player, float clientX, float fallbackWidth, double durationSec)
    {
        if (durationSec <= 0) return;
        float localX = clientX;
        float width = fallbackWidth;
        if (_waveRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 1f)
            {
                localX -= rect.Left;
                width = rect.Width;
            }
        }
        double frac = Math.Clamp(localX / MathF.Max(1f, width), 0.0, 1.0);
        player.Seek(TimeSpan.FromSeconds(frac * durationSec));
    }

    private void VolumeFromClientX(IAudioPlayer player, float clientX, float fallbackWidth)
    {
        float localX = clientX;
        float width = fallbackWidth;
        if (_volumeRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 1f)
            {
                localX -= rect.Left;
                width = rect.Width;
            }
        }
        double vol = Math.Clamp(localX / MathF.Max(1f, width), 0.0, 1.0);
        bool wasMuted = player.IsMuted;
        bool nextMuted = vol < 0.01;
        if (Math.Abs(player.Volume - vol) < 0.002 && wasMuted == nextMuted) return;
        player.IsMuted = nextMuted;
        player.Volume = vol;
        InvalidateVolumeSurface();
        if (wasMuted != nextMuted)
        {
            _revision.Value = _revision.Peek() + 1;
        }
    }

    protected override Node Build()
    {
        _buildCount++;
        _paintVersion++;
        _ = _revision.Value;
        var player = ActivePlayer;
        _inBuild = true;
        try
        {
            SyncPlayer(player);
        }
        finally
        {
            _inBuild = false;
        }

        _ = ArcThemeManager.Tokens;
        bool playing = player.State == AudioPlaybackState.Playing;
        double durationSec = Math.Max(0.0, player.Duration.TotalSeconds);
        double positionSec = Math.Clamp(player.Position.TotalSeconds, 0.0, durationSec > 0 ? durationSec : 0.0);
        _lastDisplayedPosSec = (int)Math.Floor(positionSec);
        _lastDisplayedDurSec = (int)Math.Floor(durationSec);
        float w = Math.Clamp(Width, 260f, 1200f);

        var transportChildren = new NodeList(4);
        if (OnPrevious is not null)
        {
            var prevBtn = new UIButton
            {
                Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-pill border border-border bg-surface text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => OnPrevious(),
                Children = [new UIText("⏮")],
            };
            prevBtn.Attributes["type"] = "button";
            prevBtn.Attributes["data-slot"] = "arc-audio-prev";
            prevBtn.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.AudioPlayer.PreviousTrack", "Previous track");
            transportChildren.Add(prevBtn);
        }

        var playBtn = new UIButton
        {
            Class = "inline-flex size-9 shrink-0 items-center justify-center rounded-pill bg-accent text-sm font-semibold text-accent-foreground cursor-pointer",
            OnClick = _ =>
            {
                if (player.State == AudioPlaybackState.Playing) player.Pause();
                else player.Play();
            },
            Children = [new UIText(playing ? "❚❚" : "▶")],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["data-slot"] = "arc-audio-play";
        playBtn.Attributes["aria-label"] = playing
            ? ArcLocalization.Text(this, "arc.AudioPlayer.Pause", "Pause")
            : ArcLocalization.Text(this, "arc.AudioPlayer.Play", "Play");
        transportChildren.Add(playBtn);

        if (OnNext is not null)
        {
            var nextBtn = new UIButton
            {
                Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-pill border border-border bg-surface text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => OnNext(),
                Children = [new UIText("⏭")],
            };
            nextBtn.Attributes["type"] = "button";
            nextBtn.Attributes["data-slot"] = "arc-audio-next";
            nextBtn.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.AudioPlayer.NextTrack", "Next track");
            transportChildren.Add(nextBtn);
        }

        var muteBtn = new UIButton
        {
            Class = player.IsMuted
                ? "rounded-control border border-accent bg-accent px-2 py-1 text-xs text-accent-foreground cursor-pointer"
                : "rounded-control border border-border bg-surface px-2 py-1 text-xs text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                player.IsMuted = !player.IsMuted;
                _revision.Value = _revision.Peek() + 1;
            },
            Children = [new UIText(player.IsMuted ? ArcLocalization.Text(this, "arc.AudioPlayer.Muted", "Muted") : $"{Math.Round(player.Volume * 100)}%")],
        };
        muteBtn.Attributes["type"] = "button";
        muteBtn.Attributes["data-slot"] = "arc-audio-mute";

        var loopBtn = new UIButton
        {
            Class = player.IsLooping
                ? "rounded-control border border-accent bg-accent px-2 py-1 text-xs text-accent-foreground cursor-pointer"
                : "rounded-control border border-border bg-surface px-2 py-1 text-xs text-secondary hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                player.IsLooping = !player.IsLooping;
                _revision.Value = _revision.Peek() + 1;
            },
            Children = [new UIText(ArcLocalization.Text(this, "arc.AudioPlayer.Loop", "Loop"))],
        };
        loopBtn.Attributes["type"] = "button";
        loopBtn.Attributes["data-slot"] = "arc-audio-loop";

        const float volW = 54f;
        var volumeBar = new DrawingSurface(_drawVolume)
        {
            Ref = _volumeRef,
            Width = volW,
            Height = 14f,
            PaintVersion = _paintVersion,
            Style = "width: 54px; height: 14px;",
            Class = "block cursor-pointer select-none",
            OnPointerDown = e =>
            {
                _scrubbingVolume = true;
                _volumeRef.Current?.SetPointerCapture(e.PointerId);
                VolumeFromClientX(player, e.Position.X, volW);
            },
            OnPointerMove = e =>
            {
                if (!_scrubbingVolume) return;
                VolumeFromClientX(player, e.Position.X, volW);
            },
            OnPointerUp = e =>
            {
                if (!_scrubbingVolume) return;
                _scrubbingVolume = false;
                _volumeRef.Current?.ReleasePointerCapture(e.PointerId);
                _revision.Value = _revision.Peek() + 1;
            },
            OnPointerCancel = e =>
            {
                if (!_scrubbingVolume) return;
                _scrubbingVolume = false;
                _volumeRef.Current?.ReleasePointerCapture(e.PointerId);
            },
        };
        volumeBar.Attributes["data-slot"] = "arc-audio-volume";

        float waveW = MathF.Max(120f, w - 32f);
        float waveH = ShowWaveform ? 40f : 12f;
        var waveform = new DrawingSurface(_drawWave)
        {
            Ref = _waveRef,
            Width = waveW,
            Height = waveH,
            PaintVersion = _paintVersion,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", waveW, waveH),
            Class = "block cursor-pointer select-none",
            OnPointerDown = e =>
            {
                _scrubbingWave = true;
                _waveRef.Current?.SetPointerCapture(e.PointerId);
                SeekFromClientX(player, e.Position.X, waveW, durationSec);
            },
            OnPointerMove = e =>
            {
                if (!_scrubbingWave) return;
                SeekFromClientX(player, e.Position.X, waveW, durationSec);
            },
            OnPointerUp = e =>
            {
                _scrubbingWave = false;
                _waveRef.Current?.ReleasePointerCapture(e.PointerId);
            },
            OnPointerCancel = e =>
            {
                _scrubbingWave = false;
                _waveRef.Current?.ReleasePointerCapture(e.PointerId);
            },
        };
        waveform.Attributes["data-slot"] = "arc-audio-waveform";

        var leftHeader = new NodeList(3);
        if (DrawCover is not null || Cover is { IsDisposed: false })
        {
            leftHeader.Add(new Div
            {
                Class = "overflow-hidden rounded-control border border-border shrink-0",
                Style = "width: 48px; height: 48px;",
                Children =
                [
                    new DrawingSurface(_drawCover)
                    {
                        Width = 48f,
                        Height = 48f,
                        PaintVersion = _paintVersion,
                        AlwaysRepaint = false,
                        Style = "width: 48px; height: 48px;",
                        Class = "block",
                    },
                ],
            });
        }

        leftHeader.Add(new Div
        {
            Class = "flex items-center gap-1.5 shrink-0",
            Children = transportChildren,
        });

        leftHeader.Add(new Div
        {
            Class = "flex flex-col min-w-0",
            Children =
            [
                new Span { Class = "text-sm font-medium text-foreground truncate", Children = [new UIText(Title ?? ArcLocalization.Text(this, "arc.AudioPlayer.DefaultTitle", "Audio Track"))] },
                new Span { Class = "text-xs text-secondary truncate", Children = [new UIText(Subtitle ?? player.State.ToString())] },
            ],
        });

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children = leftHeader,
                },
                new Div
                {
                    Class = "flex items-center gap-1.5 shrink-0",
                    Children =
                    [
                        new Span { Class = "font-mono text-xs text-secondary", Children = [new UIText($"{FormatTime(player.Position)} / {FormatTime(player.Duration)}")] },
                        muteBtn,
                        volumeBar,
                        loopBtn,
                    ],
                },
            ],
        };

        var root = new Div
        {
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", w),
            TabIndex = 0,
            OnKeyDown = e =>
            {
                if (e.Key == " ")
                {
                    e.PreventDefault();
                    if (player.State == AudioPlaybackState.Playing) player.Pause();
                    else player.Play();
                }
                else if (e.Key == "ArrowLeft")
                {
                    e.PreventDefault();
                    player.Seek(player.Position - TimeSpan.FromSeconds(5));
                }
                else if (e.Key == "ArrowRight")
                {
                    e.PreventDefault();
                    player.Seek(player.Position + TimeSpan.FromSeconds(5));
                }
            },
            Children = [header, waveform],
        };
        root.Attributes["data-slot"] = "arc-audio-player";
        root.Attributes["data-state"] = player.State.ToString().ToLowerInvariant();
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("flex flex-col gap-3 rounded-panel border border-border bg-surface p-3.5 text-foreground shadow-resting outline-none", root.Class.Text, Class);
        return root;
    }

    private static string FormatTime(TimeSpan ts)
    {
        if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    private static void DrawWaveform(
        DrawingContext dc,
        Rect bounds,
        float progress,
        float[]? peaks,
        bool showWaveform,
        Color activeColor,
        Color idleColor)
    {
        float clamped = Math.Clamp(progress, 0f, 1f);
        if (!showWaveform)
        {
            float y = bounds.Top + (bounds.Height - 4f) * 0.5f;
            dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, y, bounds.Width, 4f), 2f), idleColor);
            float fillW = bounds.Width * clamped;
            if (fillW > 0.5f) dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, y, fillW, 4f), 2f), activeColor);
            float thumbX = Math.Clamp(bounds.Left + fillW, bounds.Left + 5f, bounds.Right - 5f);
            dc.FillCircle(new Point(thumbX, bounds.Top + bounds.Height * 0.5f), 5f, activeColor);
            return;
        }

        int bars = peaks?.Length ?? WaveformBars;
        float gap = 2f;
        float barW = MathF.Max(2f, (bounds.Width - (bars - 1) * gap) / bars);
        float playheadX = bounds.Left + bounds.Width * clamped;

        for (int i = 0; i < bars; i++)
        {
            float amp = peaks is not null
                ? peaks[i]
                : 0.25f + 0.7f * MathF.Abs(MathF.Sin(i * 0.48f + 0.7f) * MathF.Cos(i * 0.21f));
            float h = MathF.Max(4f, bounds.Height * amp);
            float x = bounds.Left + i * (barW + gap);
            float y = bounds.Top + (bounds.Height - h) * 0.5f;
            bool filled = x + barW * 0.5f <= playheadX;
            dc.FillRoundRect(new RoundRect(new Rect(x, y, barW, h), MathF.Min(2f, barW * 0.5f)), filled ? activeColor : idleColor);
        }
    }

    private static void DrawVolumeBar(DrawingContext dc, Rect bounds, float level, Color accent, Color trackColor)
    {
        float y = bounds.Top + (bounds.Height - 4f) * 0.5f;
        dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, y, bounds.Width, 4f), 2f), trackColor);
        float fillW = bounds.Width * Math.Clamp(level, 0f, 1f);
        if (fillW > 0.5f) dc.FillRoundRect(new RoundRect(new Rect(bounds.Left, y, fillW, 4f), 2f), accent);
        float thumbX = Math.Clamp(bounds.Left + fillW, bounds.Left + 4f, bounds.Right - 4f);
        dc.FillCircle(new Point(thumbX, bounds.Top + bounds.Height * 0.5f), 4f, accent);
    }
}
