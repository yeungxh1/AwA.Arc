using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>An editorial customer testimonial in <see cref="StudioPerspectives"/>.</summary>
public sealed record StudioTestimonial(string Quote, string Author, string Role, string Company, int RatingStars = 5);

/// <summary>
/// Rotating editorial testimonial stage showing one large quote, author &amp; company,
/// segmented progress indicators, Previous/Next arrows, and Play/Pause auto-advance control.
/// </summary>
public sealed partial class StudioPerspectives : Component
{
    private static readonly StudioTestimonial[] DefaultQuotes =
    [
        new("AwA.Arc gave our desktop platform the tactile calm of a native macOS studio app while keeping a single C# codebase.", "Claire Tan", "VP of Engineering", "Kestrel Cloud", 5),
        new("Every block—from SeatManager to GradientMesh—shipped with keyboard polish and realistic states we could wire in minutes.", "Amina Patel", "Principal Systems Designer", "Solstice Financial", 5),
        new("Moving off reflection-heavy UI cut our startup time from 900ms to 38ms and made dark mode completely effortless.", "Liam O'Connor", "Co-founder & CTO", "Veridian AI", 5),
    ];

    private readonly State<int> _index = new(0);
    private readonly State<bool> _autoPlay = new(true);
    private readonly State<string> _announcement = new("");
    private IDisposable? _timer;
    private Ref<Element>? _demoRoot;
    private DemoViewport? _viewport;

    public IReadOnlyList<StudioTestimonial>? Quotes { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    protected override Node Build()
    {
        var quotes = Quotes is { Count: > 0 } ? Quotes : DefaultQuotes;
        int idx = ((_index.Value % quotes.Count) + quotes.Count) % quotes.Count;
        var current = quotes[idx];
        bool autoPlay = _autoPlay.Value;

        if (autoPlay) EnsureTimer();
        else StopTimer();

        // Progress indicator bars
        var indicators = new NodeList();
        for (int i = 0; i < quotes.Count; i++)
        {
            bool active = i == idx;
            int captured = i;
            var barBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "h-1.5 rounded-pill transition-all cursor-pointer",
                    active ? "w-10 bg-accent" : "w-5 bg-border-strong hover:bg-secondary"),
                OnClick = _ =>
                {
                    _index.Value = captured;
                    _announcement.Value = "Showing testimonial " + (captured + 1).ToString(CultureInfo.InvariantCulture) + " of " + quotes.Count.ToString(CultureInfo.InvariantCulture);
                },
            };
            barBtn.Attributes["type"] = "button";
            barBtn.Attributes["aria-label"] = "Testimonial " + (i + 1).ToString(CultureInfo.InvariantCulture);
            indicators.Add(barBtn);
        }

        var controls = new Div
        {
            Class = "flex items-center gap-1.5",
            Children =
            [
                new Button
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _autoPlay.Value = !_autoPlay.Peek(),
                    Children =
                    [
                        BlockParts.Glyph(autoPlay ? ArcIcons.Pause : ArcIcons.Play, "size-3.5"),
                        new UIText(autoPlay ? "Pause" : "Play"),
                    ],
                },
                new Button
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => Step(quotes.Count, -1),
                    Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-4")],
                },
                new Button
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => Step(quotes.Count, 1),
                    Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-4")],
                },
            ],
        };

        var stage = new Div
        {
            Class = "p-6 sm:p-8 flex flex-col gap-6",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-4 flex-wrap",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Quote, "size-8 text-accent/60"),
                        new Rating { Value = current.RatingStars, ReadOnly = true, Size = ControlSize.Small },
                    ],
                },
                new Div
                {
                    Class = "text-xl sm:text-2xl font-semibold tracking-tight text-foreground leading-snug max-w-3xl",
                    Children = [new UIText("\u201c" + current.Quote + "\u201d")],
                },
                new Div
                {
                    Class = "pt-4 border-t border-border-subtle flex flex-wrap items-center justify-between gap-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-3",
                            Children =
                            [
                                new Avatar { Name = current.Author, Size = ControlSize.Medium },
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Children =
                                    [
                                        new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(current.Author)] },
                                        new Span { Class = "text-xs text-secondary", Children = [new UIText(current.Role + " · " + current.Company)] },
                                    ],
                                },
                            ],
                        },
                        new Div { Class = "flex items-center gap-2", Children = indicators },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        var shell = BlockParts.Shell(
            "arc-block-studio-perspectives",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Studio perspectives", "Voices from teams shipping with AwA.Arc", controls, ArcIcons.Quote),
                stage,
            ]);
        if (DemoViewport.Enabled) shell.Ref = _demoRoot ??= new();
        return shell;
    }

    private void Step(int count, int delta)
    {
        int next = ((_index.Peek() + delta) % count + count) % count;
        _index.Value = next;
        _announcement.Value = "Testimonial " + (next + 1).ToString(CultureInfo.InvariantCulture) + " of " + count.ToString(CultureInfo.InvariantCulture);
    }

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || !_autoPlay.Peek() || Root?.Clock is not { } clock) return;
        if (_viewport?.WaitIfHidden(Root) == true) return;
        void ScheduleNext() => _timer = clock.Schedule(TimeSpan.FromSeconds(5), Tick);
        void Tick()
        {
            _timer = null;
            if (!IsMounted || !_autoPlay.Peek() || Root?.Clock is null) return;
            if (_demoRoot is { } view && (_viewport ??= new(view, EnsureTimer)).WaitIfHidden(Root)) return;
            int count = Quotes is { Count: > 0 } quotes ? quotes.Count : DefaultQuotes.Length;
            _index.Value = (_index.Peek() + 1) % count;
            ScheduleNext();
        }
        ScheduleNext();
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
        _viewport = null;
        _timer?.Dispose();
        _timer = null;
    }
}
