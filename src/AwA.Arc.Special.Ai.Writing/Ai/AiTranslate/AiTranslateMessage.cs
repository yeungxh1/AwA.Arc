using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class AiTranslate
{
    private bool MessageMenu => PlayingSimulation?.MessageMenu == true;
    private MessageActions? _messageActions;

    private Node BuildMessage()
    {
        var byline = EffectiveAuthor;
        var chip = new Div
        {
            Class = "flex shrink-0 items-center gap-1 rounded-full bg-surface-muted px-3 py-1 text-xs",
            Children =
            [
                new UIText("Detected") { Class = "text-secondary" },
                new UIText(EffectiveLabels.LanguageName(_source)) { Class = "font-medium" },
            ],
        };
        var heading = new Div
        {
            Class = "flex w-full items-center gap-3",
            Children =
            [
                AiAvatar.Rose.Surface("size-9"),
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col",
                    Children =
                    [
                        new UIText(byline?.Name ?? "") { Class = "text-[13px] leading-[18px] font-medium" },
                        new UIText(BuildMeta(byline?.Role, _timestamp ?? PlayingSimulation?.Timestamp)) { Class = "text-xs leading-4 text-muted" },
                    ],
                },
                chip,
            ],
        };
        var paragraph = new DrawingSurface(_paintParagraph)
        {
            Ref = _paragraphSurfaceRef,
            Class = "block w-full min-h-[19px] overflow-hidden",
            Role = Role.Image,
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 0) ApplyBreakpoints(box.Width + (_narrow ? 34 : 42));
            },
        };
        paragraph.Attributes["data-slot"] = "arc-ai-translate-paragraph";
        paragraph.Attributes["aria-label"] = _shownText;
        var announcement = new Div { Class = "sr-only", Ref = _announcerRef };
        announcement.Attributes["aria-live"] = "polite";
        var root = new Div
        {
            Ref = _rootRef,
            OnPointerDown = _ => StopAutoPlay(),
            OnKeyDown = _ => StopAutoPlay(),
            Children = [heading, paragraph, new MessageActions { Owner = this }, announcement],
        };
        root.Attributes["role"] = "region";
        return ArcSpecialAiParts.Style(root, "arc-ai-translate",
            "flex w-full max-w-[620px] flex-col gap-[15px] rounded-[20px] border border-border bg-surface p-5 text-foreground",
            Class, Rest);
    }

    // Observe changes to the selected target and status without rebuilding the streaming paragraph.
    private sealed partial class MessageActions : Component
    {
        public required AiTranslate Owner { get; init; }
        private readonly State<int> _revision = new(0);
        private (AiTranslateLanguage, AiTranslateState, bool, bool) _previous;
        private const string ButtonClass =
            "inline-flex h-8 shrink-0 items-center gap-2 rounded-[12px] border border-border-subtle px-3 text-[13px] font-medium hover:bg-surface-muted cursor-pointer";

        private (AiTranslateLanguage Target, AiTranslateState Phase, bool Narrow, bool HasTranslation) Current =>
            (Owner._run?.To ?? Owner._failure?.Language ?? Owner._shown, Owner._state, Owner._narrow, Owner._hasTranslated);

        protected override void OnMount()
        {
            Owner._messageActions = this;
            Sync();
        }

        protected override void OnUnmount()
        {
            if (ReferenceEquals(Owner._messageActions, this)) Owner._messageActions = null;
        }

        internal void Sync()
        {
            if (Current != _previous) _revision.Value = _revision.Peek() + 1;
        }

        protected override Node Build()
        {
            _ = _revision.Value;
            var state = Current;
            _previous = state;
            var labels = Owner.EffectiveLabels;
            var choices = new List<ArcMenuItem>();
            foreach (var language in Owner.EffectiveLanguages)
            {
                choices.Add(new(AiTranslateText.Code(language), labels.NativeName(language),
                    language == Owner._source ? labels.Original : labels.LanguageName(language),
                    language == state.Target ? ArcIcons.Check : null,
                    OnClick: () => Owner.SelectLanguage(language)));
            }
            string targetLabel = state.Target == Owner._source ? "Translate" : labels.NativeName(state.Target);
            var picker = new DropdownMenu
            {
                Items = choices,
                Trigger = new UIButton
                {
                    Class = ButtonClass + " w-[136px]",
                    AriaLabel = "Translate to, " + (state.Target == Owner._source ? "original" : targetLabel),
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Languages, "size-4 shrink-0 text-secondary"),
                        new UIText(targetLabel) { Class = "min-w-0 flex-1" },
                        ArcSpecialAiParts.Glyph(ArcIcons.ChevronDown, "size-3 shrink-0 text-secondary"),
                    ],
                },
            };
            bool original = state.Phase == AiTranslateState.Original;
            string toggleLabel = original ? "Translation" : labels.Original;
            var toggle = new UIButton
            {
                Class = ButtonClass + " w-[95px] justify-center",
                OnClick = _ => Owner.ToggleOriginal(),
                AriaLabel = toggleLabel,
                Children = [new UIText(toggleLabel)],
            };
            toggle.Attributes["data-slot"] = "arc-ai-translate-toggle";
            var buttons = new Div { Class = "flex items-center gap-2", Children = [picker] };
            if (state.HasTranslation && (!original || Owner._lastTranslated is not null)) buttons.Children.Add(toggle);
            bool failed = state.Phase == AiTranslateState.Failed;
            var status = new Div
            {
                Class = "flex min-w-0 items-center gap-2 text-xs text-secondary",
                Children =
                [
                    failed ? ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-4 shrink-0 text-danger")
                        : ArcSpecialAiParts.Glyph(AiMarks.Claude, "size-4 shrink-0"),
                    new UIText(Owner.StatusText) { Class = failed ? "text-foreground" : "text-secondary" },
                ],
            };
            if (failed)
            {
                var retry = new UIButton
                {
                    Class = "inline-flex h-8 shrink-0 items-center gap-2 rounded-[12px] px-2 text-xs font-medium hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => Owner.Retry(),
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText(labels.Retry)],
                };
                retry.Attributes["data-slot"] = "arc-ai-translate-retry";
                status.Children.Add(retry);
            }
            return new Div
            {
                Class = state.Narrow ? "flex w-full flex-col items-start gap-2" : "flex w-full items-center justify-between gap-2",
                Children = [buttons, status],
            };
        }
    }
}
