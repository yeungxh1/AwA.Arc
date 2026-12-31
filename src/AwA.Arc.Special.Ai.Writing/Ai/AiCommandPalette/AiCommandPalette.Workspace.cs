using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class AiCommandPalette
{
    private PaletteEditor? _editor;

    // Changing an input attribute does not replace the editable native value.
    // Keep updates local so the row surfaces remain mounted throughout typing.
    private sealed partial class PaletteEditor : Component
    {
        public required AiCommandPalette Owner { get; init; }
        private readonly State<bool> _focused = new(false);

        protected override void OnMount() => Owner._editor = this;
        protected override void OnUnmount() => Owner._editor = null;
        public void Refresh() => Invalidate();

        protected override Node Build()
        {
            var input = Owner.BuildInput();
            input.OnFocus = _ => { _focused.Value = true; Owner.StopWalkthroughForGood(); };
            input.OnBlur = _ => _focused.Value = false;
            var row = new Div { Class = "relative flex h-10 min-w-0 flex-1 items-center", Children = [input] };
            if (!_focused.Value && Owner._query.Length != 0)
            {
                input.Style = "opacity:0";
                var text = new UIText(Owner._query)
                {
                    Class = "pointer-events-none absolute left-0 right-0 top-2.5 h-5 truncate text-[13px] leading-5 text-foreground",
                };
                text.Attributes["aria-hidden"] = "true";
                row.Children.Add(text);
            }
            return row;
        }
    }

    private void SelectSource(AiCommandPaletteSource source, bool citation)
    {
        if (Billing)
        {
            ShowSimulatedNotice(source.Title + ", preview simulated");
            Announce((source.Description ?? source.Title) + ". Simulated, nothing was opened.");
        }
        OnSourceSelected?.Invoke(source, citation);
    }

    private void ShowSimulatedNotice(string text)
    {
        _resultsEngine.ShowNotice(text);
        _footerEngine.SetNotice(text);
        InvalidateSurface(_footerSurfaceRef);
        UpdateClock();
    }

    private void StepBillingResponse(AskSession session)
    {
        if (session.FailSimulation)
        {
            if (session.Seconds >= .83) FailAsk(session, SimulationError);
            return;
        }

        var sources = session.SimAnswer?.Sources;
        int count = sources?.Count ?? 0;
        if (session.SimPhase == SimAskPhase.Searching)
        {
            if (session.Seconds < (count > 0 ? .8 : .4)) return;
            if (sources is not null)
            {
                session.Sources.AddRange(sources);
                _resultsEngine.SetSources(sources, EffectiveMotionLevel);
            }
            session.SimPhase = SimAskPhase.SourcesHold;
        }

        double start = count > 0 ? 1.03 : .48;
        double duration = count == 4 ? 1.62 : count == 0 ? .82 : sources?[0].Id == "aging" ? 1.4 : 1.3;
        if (session.Seconds < start) return;

        session.SimPhase = SimAskPhase.StreamingChunks;
        double fraction = Math.Clamp((session.Seconds - start) / (duration - start), 0, 1);
        int end = (int)(session.SimText.Length * fraction);
        if (end > session.SimTextIndex)
        {
            session.Words.Push(session.SimText[session.SimTextIndex..end]);
            session.SimTextIndex = end;
        }
        if (fraction < 1) return;
        _resultsEngine.ResponseTime = duration.ToString("0.0", CultureInfo.InvariantCulture) + "s";
        session.SimPhase = SimAskPhase.None;
        BuildSimulatedActions(session);
        session.ResponderDone = true;
        session.Words.Complete();
        DrainWordsImmediate(session);
    }

    private IEnumerable<object> BillingWalkthrough()
    {
        yield return .96;
        foreach (char ch in Simulation?.SearchQuery ?? "inv")
        {
            Scripted(() => SetQuery(_query + ch));
            yield return .1;
        }
        yield return .5;
        Scripted(() => Move(1));
        yield return .87;
        Scripted(PressEscapeAndDiscard);
        yield return .42;
        if (EffectiveQuestions.Count == 0) yield break;
        foreach (char ch in EffectiveQuestions[0])
        {
            Scripted(() => SetQuery(_query + ch));
            yield return .049;
        }
        yield return .61;
        Scripted(PressTab);
        yield return (Func<bool>)(() => AnswerState is AiCommandPaletteAnswerState.Done or AiCommandPaletteAnswerState.Failed);
        if (AnswerState == AiCommandPaletteAnswerState.Done)
        {
            yield return 1.13;
            Scripted(PressEnter);
            yield return 1.73;
            Scripted(() => Move(1));
            yield return .57;
            Scripted(PressEnter);
            yield return 2.67;
        }
        else yield return 2.0;
        Scripted(PressEscapeAndDiscard);
        yield return .3;
        Scripted(PressEscapeAndDiscard);
        yield return .14;

        void PressEscapeAndDiscard() => PressEscape();
    }
}
