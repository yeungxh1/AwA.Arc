using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIPortal = AwAUI.UI.Portal;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Application launch / loading splash screen overlay with brand emblem, title, live status readout,
/// determinate or indeterminate progress bar, optional auto-close timer, and fullscreen portal support.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Timer is disposed in Component.OnUnmount.")]
public sealed partial class SplashScreen : Component
{
    private ControllableState<bool> _open => field ??= new();
    private IDisposable? _autoCloseTimer;
    private Ref<Element>? _pulseRef;

    /// <summary>Controlled visibility of the splash screen.</summary>
    public bool? Open { get; set; }

    /// <summary>Initial uncontrolled visibility (default true).</summary>
    public bool DefaultOpen { get; set; } = true;

    /// <summary>Invoked when the splash screen opens or closes.</summary>
    public Action<bool>? OpenChanged { get; set; }

    /// <summary>Primary product or application name.</summary>
    public string Title { get; set; } = "AwA.Arc";

    /// <summary>Optional subtitle or version line.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Current loading status message displayed beneath the progress bar.</summary>
    public string? StatusMessage { get; set; } = "Initializing workspace...";

    /// <summary>Optional brand icon displayed inside the centered emblem badge.</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Optional custom logo node overriding <see cref="Icon"/>.</summary>
    public Node? Logo { get; set; }

    /// <summary>Determinate progress percentage (0..100). When null, shows an indeterminate loading bar.</summary>
    public double? Progress { get; set; }

    /// <summary>Optional auto-dismiss timeout in milliseconds. Values &lt;= 0 disable auto-dismiss.</summary>
    public int AutoCloseMs { get; set; }

    /// <summary>Renders as a fixed full-viewport portal overlay when true; inline framed card when false.</summary>
    public bool Fullscreen { get; set; }

    /// <summary>Shows a Skip / Dismiss button when true.</summary>
    public bool Dismissible { get; set; }

    /// <summary>Additional Tailwind classes merged onto the splash surface.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _autoCloseTimer?.Dispose();
        _autoCloseTimer = null;
    }

    protected override Node Build()
    {
        bool open = _open.Sync(Open, DefaultOpen, OpenChanged);

        UseEffect(() =>
        {
            _autoCloseTimer?.Dispose();
            _autoCloseTimer = null;
            if (!open || AutoCloseMs <= 0 || Root?.Clock is not { } clock) return null;
            _autoCloseTimer = clock.Schedule(TimeSpan.FromMilliseconds(AutoCloseMs), () =>
            {
                _autoCloseTimer = null;
                if (IsMounted) _open.Set(false);
            });
            return () =>
            {
                _autoCloseTimer?.Dispose();
                _autoCloseTimer = null;
            };
        }, open, AutoCloseMs);

        var pulse = DemoViewport.Enabled && open && !Progress.HasValue ? _pulseRef ??= new() : null;
        UseEffect(() =>
        {
            if (pulse is null || Root is not { } root) return null;

            void SyncPulse()
            {
                if (pulse.Current is { } fill)
                    fill.SetStyleOverride("animation", DemoViewport.IsOffscreen(root, fill) ? "none" : null);
            }

            SyncPulse();
            var watch = ArcLayoutWatch.Subscribe(root, SyncPulse);
            return () =>
            {
                watch.Dispose();
                pulse.Current?.SetStyleOverride("animation", null);
            };
        }, pulse);

        if (!open)
        {
            return new Fragment();
        }

        double? clampedProgress = Progress.HasValue ? Math.Clamp(Progress.Value, 0.0, 100.0) : null;

        Node emblem = Logo ?? new Div
        {
            Class = "flex size-14 items-center justify-center rounded-surface bg-accent text-accent-foreground shadow-floating",
            Children = [ArcParts.Glyph(Icon ?? ArcIcons.Sparkles, "size-7 pointer-events-none")],
        };

        var stack = new NodeList(5)
        {
            emblem,
            new UIText(Title) { Class = "mt-4 text-lg font-semibold tracking-tight text-foreground" },
        };

        if (!string.IsNullOrEmpty(Subtitle))
        {
            stack.Add(new UIText(Subtitle) { Class = "mt-0.5 text-xs text-secondary" });
        }

        var trackBar = new Div
        {
            Class = "mt-5 h-1.5 w-52 overflow-hidden rounded-pill bg-control-track",
            Children =
            [
                new Div
                {
                    Ref = pulse,
                    Class = ArcParts.Cn(
                        "h-full rounded-pill bg-accent transition-all duration-200",
                        clampedProgress is null ? "w-2/5 animate-pulse" : null),
                    Style = clampedProgress.HasValue
                        ? FormattableString.Invariant($"width: {clampedProgress.Value:0.##}%;")
                        : null,
                },
            ],
        };
        trackBar.Attributes["data-slot"] = "arc-splash-progress";
        stack.Add(trackBar);

        if (!string.IsNullOrEmpty(StatusMessage) || clampedProgress.HasValue)
        {
            string statusLine = !string.IsNullOrEmpty(StatusMessage) && clampedProgress.HasValue
                ? string.Format(CultureInfo.InvariantCulture, "{0} ({1:0}%)", StatusMessage, clampedProgress.Value)
                : StatusMessage ?? string.Format(CultureInfo.InvariantCulture, "{0:0}%", clampedProgress!.Value);

            stack.Add(new UIText(statusLine) { Class = "mt-2 text-xs tabular-nums text-muted" });
        }

        if (Dismissible)
        {
            var skipBtn = new UIButton("Skip")
            {
                Class = "mt-4 inline-flex h-7 items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => _open.Set(false),
            };
            skipBtn.Attributes["type"] = "button";
            skipBtn.Attributes["data-slot"] = "arc-splash-dismiss";
            stack.Add(skipBtn);
        }

        var surface = new Div
        {
            Role = Role.Status,
            AriaLabel = Title,
            Children = stack,
        };
        surface.Attributes["data-fullscreen"] = Fullscreen ? "true" : "false";
        if (clampedProgress.HasValue)
        {
            surface.Attributes["data-progress"] = clampedProgress.Value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        if (Fullscreen)
        {
            var overlay = ArcParts.Style(
                surface,
                "arc-splash-screen",
                "fixed inset-0 z-50 flex flex-col items-center justify-center bg-background/95 p-8 text-center",
                Class,
                Rest);
            return new UIPortal
            {
                ZOrder = OverlayZOrder.Toast,
                Children = [overlay],
            };
        }

        return ArcParts.Style(
            surface,
            "arc-splash-screen",
            "flex min-h-[240px] w-full flex-col items-center justify-center rounded-surface border border-border bg-surface p-8 text-center shadow-resting",
            Class,
            Rest);
    }
}
