using System;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class TicketRouter
{
    private InboxView? _inbox;

    // The router owns the queue and its clock. The inbox updates only at phase boundaries.
    private sealed partial class InboxView : Component
    {
        public required TicketRouter Owner { get; init; }
        private TicketRouterLabels Labels => Owner.EffectiveLabels;
        private bool Animate => Owner.EffectiveMotionLevel == ArcMotionLevel.Full;
        private bool Wide => Owner.EffectiveLayoutMode == TicketRouterLayoutMode.Wide;
        private bool Compact => Owner.EffectiveLayoutMode == TicketRouterLayoutMode.Compact;
        private static string Percent(double ratio) => FormattableString.Invariant($"{Math.Clamp(ratio, 0, 1) * 100:0.#}%");

        protected override void OnMount() => Owner._inbox = this;
        protected override void OnUnmount() => Owner._inbox = null;
        internal void Refresh()
        {
            if (IsMounted) Invalidate();
        }

        private static SvgDocument Channel(TicketChannel channel) => channel switch
        {
            TicketChannel.Chat => AiMarks.Intercom,
            TicketChannel.Messages => AiMarks.Slack,
            TicketChannel.HelpDesk => AiMarks.Zendesk,
            _ => AiMarks.Gmail,
        };

        private static DrawingSurface Avatar(string name) => (name switch
        {
            "Andre Williams" => AiAvatar.Cyan,
            "Sofia Ramirez" => AiAvatar.Blue,
            "Olivia Bennett" => AiAvatar.Iris,
            "Jordan Reyes" => AiAvatar.Violet,
            "Daniel Kim" => AiAvatar.Teal,
            _ => AiAvatar.Rose,
        }).Surface("size-4");

        protected override Node Build()
        {
            var grid = new Div { Class = Wide ? "grid grid-cols-4 gap-2" : "grid grid-cols-2 gap-2" };
            grid.Attributes["data-slot"] = "arc-ticket-router-lanes";
            foreach (var lane in Owner.EffectiveLanes) grid.Children.Add(Lane(lane));

            var live = new Span { Ref = Owner._announcerRef, Class = "sr-only" };
            live.Attributes["data-slot"] = "arc-ticket-router-announcer";
            live.Attributes["aria-live"] = "polite";
            live.Attributes["aria-atomic"] = "true";
            if (Owner.LastAnnouncement is { } label) live.Attributes["aria-label"] = label;

            var root = ArcSpecialAiParts.Style(new Div
            {
                Ref = Owner._rootRef,
                Children = [Owner.LayoutProbe(), Header(), Incoming(), Wide ? Connections() : null, grid, live],
            }, "arc-ticket-router",
                "relative flex w-full max-w-[744px] flex-col rounded-[24px] border border-border bg-surface p-2 text-[13px] leading-5 text-foreground",
                Owner.Class, Owner.Rest);
            root.Attributes["data-layout"] = Owner.EffectiveLayoutMode.ToString().ToLowerInvariant();
            return root;
        }

        private Div Header()
        {
            bool paused = Owner.IsPaused;
            string label = paused ? Labels.Resume : Labels.Pause;
            var toggle = new UIButton
            {
                Class = "inline-flex min-w-[92px] h-8 shrink-0 items-center justify-center gap-2 border border-border-subtle bg-surface rounded-[13px] px-3.5 text-[13px] font-medium hover:bg-surface-muted cursor-pointer",
                OnClick = _ => Owner.TogglePause(),
                AriaLabel = label,
                Children =
                [
                    ArcSpecialAiParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-3.5"),
                    new UIText(label),
                ],
            };
            toggle.Attributes["data-slot"] = "arc-ticket-router-toggle";
            return new Div
            {
                Class = "flex h-12 shrink-0 min-w-0 items-center gap-2 pl-3",
                Children =
                [
                    ArcSpecialAiParts.Glyph(Owner.ModelMark ?? AiMarks.Claude),
                    new UIText(Owner.Title) { Class = "shrink-0 text-[13px] font-medium" },
                    new UIText(Compact ? "" : Owner.ModelName) { Class = "min-w-0 flex-1 truncate text-xs text-muted" },
                    Wide ? RoutedToday() : null,
                    toggle,
                ],
            };
        }

        private Div RoutedToday()
        {
            int total = 0;
            foreach (var lane in Owner.EffectiveLanes) total += Owner.LaneDisplayedCount(lane.Id);
            var summary = new Div
            {
                Class = "flex shrink-0 items-center gap-1 text-xs text-muted",
                Children =
                [
                    new AnimatedCounter { Value = total, Format = "N0", IsInstant = !Animate, Class = "text-xs font-normal" },
                    new UIText(Labels.RoutedToday),
                ],
            };
            summary.Attributes["data-slot"] = "arc-ticket-router-total";
            return summary;
        }

        private DrawingSurface Connections()
        {
            var surface = new DrawingSurface(ctx =>
                Owner._connectorEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
                    Owner.EffectiveLanes.Count, ArcSpecialAiParts.ExampleTokens))
            {
                Ref = Owner._connectorSurfaceRef,
                Class = "block w-full h-4 pointer-events-none",
            };
            surface.Attributes["data-slot"] = "arc-ticket-router-connectors";
            surface.Attributes["aria-hidden"] = "true";
            return surface;
        }

        private Div Incoming()
        {
            var message = Owner._current;
            var frame = new Div
            {
                Class = "flex flex-col gap-3 overflow-hidden rounded-[16px] border border-border p-3" + (Wide ? "" : " mb-3"),
            };
            frame.Attributes["data-slot"] = "arc-ticket-router-incoming";
            if (message is null)
            {
                frame.Class += " h-[171px] items-center justify-center text-muted";
                frame.Children.Add(new UIText(Owner._phase == TicketRouterPhase.CaughtUp ? Labels.CaughtUp : Labels.Empty));
                return frame;
            }
            frame.Attributes["aria-label"] = message.Subject;
            frame.Children.Add(new Div
            {
                Key = message.Id,
                Class = (Compact ? "flex h-[108px] " : "flex h-[88px] ") + "flex-col min-w-0 " + (Animate ? "arc-ticket-enter" : ""),
                Children =
                [
                    new Div
                    {
                        Class = "mb-2 flex h-[18px] min-w-0 items-center gap-1.5 text-xs",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(Channel(message.Channel), "size-4 shrink-0 mr-0.5"),
                            new UIText(message.Customer) { Class = "font-medium shrink-0" },
                            new UIText(Owner._hideCompany ? "" : message.Company) { Class = "min-w-0 flex-1 truncate text-muted" },
                            new UIText(Owner._repeated ? Labels.Now : message.ReceivedAt ?? "") { Class = "text-muted tabular-nums" },
                        ],
                    },
                    new UIText(message.Subject) { Class = "text-[13px] font-medium leading-5 truncate" },
                    new UIText(message.Preview) { Class = "mt-0.5 text-[13px] text-secondary leading-5" },
                ],
            });
            var strip = new Div
            {
                Class = (Compact || Owner._wrapRoute ? "h-[69px]" : "h-[45px]") + " flex flex-col gap-1.5 border-t border-border-subtle pt-[13px]",
                Children = [Classification()],
            };
            strip.Attributes["data-slot"] = "arc-ticket-router-strip";
            frame.Children.Add(strip);
            return frame;
        }

        private Node Classification()
        {
            if (Owner._phase == TicketRouterPhase.Failed)
            {
                return new Div
                {
                    Class = "flex flex-wrap items-center gap-2 text-xs",
                    Children =
                    [
                        new UIText(Labels.Failed) { Class = "min-w-0 flex-1 truncate text-danger" },
                        new UIButton { Class = "cursor-pointer text-accent", OnClick = _ => Owner.Retry(), Children = [new UIText(Labels.Retry)] },
                        new UIButton { Class = "cursor-pointer", OnClick = _ => Owner.SendToReview(), Children = [new UIText(Labels.SendToReview)] },
                    ],
                };
            }
            if (Owner._classification is not { } c)
                return new UIText(Owner.IsPaused ? Labels.AnnouncePaused : Labels.ReadingTicket)
                {
                    Class = "text-xs leading-6 text-muted" + (Animate && !Owner.IsPaused ? " arc-ai-pulse" : ""),
                };

            bool low = Owner._target?.IsReview == true;
            string tone = c.Sentiment switch
            {
                TicketSentiment.Positive => "border-success/15 bg-success/[0.06] text-success",
                TicketSentiment.Negative => "border-warning/15 bg-warning/[0.07] text-warning",
                _ => "border-border bg-surface-muted text-secondary",
            };
            string intent = c.Intent == TicketIntent.Bug ? Labels.Bug : Labels.Intent(c.Intent);
            string mood = c.Sentiment == TicketSentiment.Negative ? Labels.Frustrated : Labels.Sentiment(c.Sentiment);
            string confidence = Labels.Percent(c.Confidence);
            var bar = new Div
            {
                Class = "h-1 w-6 shrink-0 overflow-hidden rounded-full bg-surface-strong",
                Children =
                [
                    new Div
                    {
                        Class = "h-1 rounded-full " + (low ? "bg-warning" : "bg-accent") + (Animate ? " arc-ticket-meter" : ""),
                        Style = "width:" + Percent(c.Confidence),
                    },
                ],
            };
            var meter = Chip(bar, confidence, low ? "border-warning/15 bg-warning/[0.06] text-warning" : "border-accent/15 bg-accent/[0.06] text-accent", 2);
            meter.Attributes["aria-label"] = Labels.Confident(confidence);
            var group = new Div
            {
                Key = "result-" + Owner._current!.Id,
                Class = "flex min-w-0 flex-wrap items-center gap-1.5",
                Children =
                [
                    Chip(ArcSpecialAiParts.Glyph(TicketRouterGlyphs.Intent(c.Intent), "size-3 shrink-0"), intent,
                        "bg-surface-muted border-border text-secondary", 0),
                    Chip(ArcSpecialAiParts.Glyph(TicketRouterGlyphs.Sentiment(c.Sentiment), "size-3 shrink-0"), mood, tone, 1),
                    meter,
                ],
            };
            if (Owner._target is { } destination && Owner._phase is TicketRouterPhase.Routing or TicketRouterPhase.Landing)
            {
                var people = destination.EffectiveAssignees;
                int turn = Owner._turns.TryGetValue(destination.Id, out int pos) ? pos : 0;
                string? name = Owner._phase == TicketRouterPhase.Landing && Owner._history.Count > 0
                    ? Owner._history[0].Assignee : people.Count == 0 ? null : people[turn % people.Count];
                group.Children.Add(new Div
                {
                    Class = (Compact || Owner._wrapRoute ? "flex w-full " : "ml-auto flex ") + "min-w-0 items-center gap-1.5 text-xs " + (Animate ? "arc-ticket-enter" : ""),
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.ArrowRight, "size-3.5 shrink-0 text-muted"),
                        new UIText(destination.Label) { Class = "font-medium" },
                        name is null ? null : Avatar(name),
                        name is null ? null : new UIText(name) { Class = "text-secondary truncate" },
                    ],
                });
            }
            return group;
        }

        private Div Chip(Node icon, string label, string tone, int index) => new()
        {
            Class = "inline-flex h-6 shrink-0 items-center gap-1.5 rounded-full border px-2 text-xs " + tone +
                (Animate ? " arc-ticket-chip-" + index : ""),
            Children = [icon, new UIText(label)],
        };

        private Div Lane(TicketLane lane)
        {
            int count = Owner.LaneDisplayedCount(lane.Id);
            var result = new Div
            {
                Key = lane.Id,
                Class = "flex flex-col min-w-0 overflow-hidden rounded-[16px] bg-surface-muted/70 p-1 "
                    + (Wide ? "h-[208px]" : "h-[152px]"),
                Children =
                [
                    new Div
                    {
                        Class = "flex h-8 shrink-0 min-w-0 items-center justify-between gap-1 px-2",
                        Children =
                        [
                            new UIText(lane.Label) { Class = "text-[13px] font-medium truncate" },
                            new AnimatedCounter { Value = count, Format = "N0", IsInstant = !Animate, Class = "text-xs text-secondary font-normal" },
                        ],
                    },
                ],
            };
            result.Attributes["data-slot"] = "arc-ticket-router-lane";
            result.Attributes["aria-label"] = Labels.LaneName(lane.Label, count);
            int shown = 0;
            foreach (var routed in Owner._history)
            {
                if (routed.LaneId != lane.Id) continue;
                result.Children.Add(Row(routed));
                if (++shown >= Owner.VisibleRowsPerLane) break;
            }
            if (shown == 0) result.Children.Add(new UIText(Labels.NoTickets) { Class = "mt-2 px-2 text-xs text-muted" });
            return result;
        }

        private Node Row(RoutedTicket routed)
        {
            string who = routed.Assignee ?? "";
            string percent = routed.Classification is { } c ? Labels.Percent(c.Confidence) : Labels.Unclassified;
            string suggested = (FindTeamLane(Owner.EffectiveLanes, routed.SuggestedLaneId ?? "") ?? FirstTeamLane(Owner.EffectiveLanes))?.Label ?? "";
            var body = new Div
            {
                Class = "flex h-14 min-w-0 w-full flex-col justify-center gap-0.5 rounded-[11px] px-2 " +
                    (Animate && Owner._history.Count > (Owner.EffectiveInitialRouted?.Count ?? 0) && ReferenceEquals(routed, Owner._history[0]) ? "arc-ticket-land" : ""),
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 items-center gap-2.5",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(Channel(routed.Ticket.Channel), "size-3.5 shrink-0"),
                            new UIText(routed.Ticket.Subject) { Class = "min-w-0 flex-1 truncate text-[13px] leading-5" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex min-w-0 items-center gap-2.5 text-xs text-secondary",
                        Children =
                        [
                            routed.NeedsReview ? ArcSpecialAiParts.Glyph(ArcIcons.CircleHelp, "size-3.5 text-warning") : Avatar(who),
                            new UIText(routed.NeedsReview ? suggested + "?" : who.Split(' ')[0]) { Class = "min-w-0 flex-1 truncate leading-[18px]" },
                            new UIText(percent) { Class = "shrink-0 text-muted tabular-nums" },
                        ],
                    },
                ],
            };
            if (!routed.NeedsReview)
            {
                body.Key = routed.Ticket.Id;
                return body;
            }
            var approve = new UIButton
            {
                Key = routed.Ticket.Id,
                Class = "flex w-full h-14 min-w-0 shrink-0 rounded-[11px] cursor-pointer hover:bg-surface focus-visible:ring-2 focus-visible:ring-accent",
                AriaLabel = Labels.ReviewButton(routed.Ticket.Subject, percent, suggested),
                OnClick = _ => Owner.ConfirmReview(routed),
                Children = [body],
            };
            approve.Attributes["data-slot"] = "arc-ticket-router-approve";
            return approve;
        }
    }
}
