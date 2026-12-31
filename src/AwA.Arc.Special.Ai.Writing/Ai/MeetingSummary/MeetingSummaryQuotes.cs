using System;
using System.Globalization;
using System.Threading;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class MeetingSummary
{
    private const double QuoteEnterDuration = .16;
    private static long s_nextQuoteGroup;
    private readonly long _quoteGroup = Interlocked.Increment(ref s_nextQuoteGroup);
    private IDisposable? _quoteIntent;
    private string? _hoveredQuote;
    private string? _focusedQuote;
    private bool _quotePinned;
    private double _quoteEnter = QuoteEnterDuration;
    private UIRoot? _quoteRoot;

    private void ListenForDismissal()
    {
        if (!Compact || _quoteRoot is not null || Root is not { } root) return;
        _quoteRoot = root;
        root.Input.PreviewPointerDown += OnOutsideQuote;
        root.Input.PreviewKeyDown += OnQuoteKey;
    }

    private void StopListeningForDismissal()
    {
        if (_quoteRoot is not { } root) return;
        root.Input.PreviewPointerDown -= OnOutsideQuote;
        root.Input.PreviewKeyDown -= OnQuoteKey;
        _quoteRoot = null;
    }

    private void OnOutsideQuote(PointerEvent e)
    {
        if (e.Target is { } target)
        {
            foreach (var row in _rows)
            {
                if (row.QuoteBtnRef?.Current?.IsInclusiveAncestorOf(target) == true ||
                    row.QuoteCardRef?.Current?.IsInclusiveAncestorOf(target) == true) return;
            }
        }
        CloseQuote();
    }

    private void OnQuoteKey(KeyEvent e)
    {
        if (e.Key != "Escape" || _expandedQuoteId is null) return;
        e.PreventDefault();
        e.StopPropagation();
        CloseQuote();
    }

    private void CancelQuoteIntent()
    {
        _quoteIntent?.Dispose();
        _quoteIntent = null;
    }

    private void TrackQuote(Div target, LineRowController row)
    {
        if (!Compact || row.Quote is null) return;
        target.OnPointerEnter = e =>
        {
            if (e.PointerType == PointerType.Touch || row.IsStreaming) return;
            CancelQuoteIntent();
            _hoveredQuote = row.Id;
            if (_quotePinned) return;
            if (_expandedQuoteId is not null)
            {
                OpenQuote(row.Id);
                return;
            }
            _quoteIntent = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(200), () =>
            {
                _quoteIntent = null;
                if (IsMounted && !_quotePinned && _hoveredQuote == row.Id && !row.IsStreaming) OpenQuote(row.Id);
            });
        };
        target.OnPointerLeave = _ =>
        {
            if (_hoveredQuote != row.Id) return;
            _hoveredQuote = null;
            CancelQuoteIntent();
            if (_quotePinned || _expandedQuoteId is null || _focusedQuote == row.Id) return;
            _quoteIntent = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(90), () =>
            {
                _quoteIntent = null;
                if (IsMounted && !_quotePinned && _hoveredQuote is null) CloseQuote();
            });
        };
    }

    private void FocusQuote(string pointId)
    {
        if (!Compact) return;
        CancelQuoteIntent();
        _focusedQuote = pointId;
        if (_expandedQuoteId != pointId)
        {
            _quotePinned = false;
            OpenQuote(pointId);
        }
    }

    private void BlurQuote(string pointId)
    {
        if (!Compact || _focusedQuote != pointId) return;
        _focusedQuote = null;
        if (_expandedQuoteId == pointId && (_hoveredQuote != pointId || _quotePinned)) CloseQuote();
    }

    private void AnimateQuote(double dt, ArcMotionLevel level)
    {
        if (_expandedQuoteId is null || _quoteEnter >= QuoteEnterDuration) return;
        _quoteEnter = level == ArcMotionLevel.Full ? Math.Min(_quoteEnter + dt, QuoteEnterDuration) : QuoteEnterDuration;
        foreach (var row in _rows)
        {
            if (row.Id == _expandedQuoteId && row.QuoteCardRef?.Current is { } box)
            {
                ApplyQuoteFrame(box);
                break;
            }
        }
    }

    private void ApplyQuoteFrame(Element box)
    {
        double t = MeetingSummaryEasing.Standard(_quoteEnter / QuoteEnterDuration);
        box.SetStyleOverride("opacity", t.ToString("0.###", CultureInfo.InvariantCulture));
        box.SetStyleOverride("transform", FormattableString.Invariant($"translateY({3 * (1 - t):0.##}px)"));
    }

    private void PlaceQuote(LineRowController row, float height)
    {
        if (!Compact || row.QuoteCardRef?.Current is not { } box || row.RowRef.Current is not { } anchor
            || _rootRef.Current is not { } card || row.Id != _expandedQuoteId) return;
        var line = anchor.GetBoundingClientRect();
        var region = card.GetBoundingClientRect();
        float bottom = MathF.Min(Root?.ViewportSize.Height ?? region.Bottom, region.Bottom);
        float below = bottom - line.Bottom;
        float above = line.Top - MathF.Max(0, region.Top);
        bool flip = below < height + 8 && above > below;
        box.SetStyleOverride("top", flip ? "auto" : "100%");
        box.SetStyleOverride("bottom", flip ? "100%" : "auto");
        box.SetAttributeOverride("data-side", flip ? "top" : "bottom");
    }

    private Div QuoteOverlay(LineRowController row, string speaker, MeetingSummaryQuote quote, Ref<Element> cardRef)
    {
        var person = EffectiveMeeting.Attendee(quote.SpeakerId);
        var card = new Div
        {
            Ref = cardRef,
            Role = Role.Tooltip,
            Id = FormattableString.Invariant($"meeting-quote-{_quoteGroup}-{_rows.Count}"),
            Class = "absolute z-30 flex max-w-[440px] flex-col gap-1 my-1 rounded-[16px] border border-border bg-surface px-3 py-2.5 shadow-lg pointer-events-none",
            Style = "display:none;top:100%;box-shadow:0 12px 28px rgba(0,0,0,.10),0 2px 6px rgba(0,0,0,.05);left:" + (row.IsActionItem ? "26px;right:0;" : "34px;right:8px;"),
            Children =
            [
                new Div
                {
                    Class = "flex h-[22px] min-w-0 items-center gap-2",
                    Children =
                    [
                        new Span
                        {
                            Class = "inline-flex size-[18px] shrink-0 items-center justify-center rounded-pill bg-accent-subtle text-[9px] text-accent",
                            Children = person?.AvatarIndex is { } shade
                                ? [AiAvatar.At(shade).Surface()]
                                : [new UIText(MeetingSummaryFormat.Initials(speaker))],
                        },
                        new UIText(speaker) { Class = "min-w-0 flex-1 truncate text-xs font-medium text-foreground" },
                        new UIText(quote.EffectiveTimestamp) { Class = "text-xs text-muted tabular-nums" },
                    ],
                },
                new UIText("“" + quote.Text + "”") { Class = "text-xs leading-5 text-secondary" },
                new DrawingSurface
                {
                    Class = "absolute inset-0 h-full w-full pointer-events-none",
                    OnContentBoxChanged = (box, _) => { if (box.Height > 0) PlaceQuote(row, box.Height + 2); },
                },
            ],
        };
        card.Attributes["data-slot"] = "arc-meeting-summary-quote-card";
        return card;
    }
}
