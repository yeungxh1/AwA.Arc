namespace AwA.Arc.Special.Ai;

public sealed partial class ReplyDraft
{
    private bool _touched;
    private bool _tourScheduled;
    private double _tourRemaining;
    private int _tourStep;

    /// <summary>True when AutoPlay tour is enabled and the card can draft.</summary>
    internal bool EffectiveAutoPlay => CanDraft && (AutoPlay ?? PlayingSimulation is not null);

    /// <summary>Whether the reader has clicked or typed inside the card (stopping the tour permanently).</summary>
    internal bool IsTouched => _touched;

    /// <summary>The next step in the selected simulation's tour.</summary>
    internal int TourStep => _tourStep;

    /// <summary>True while the tour is waiting to take its next step.</summary>
    internal bool IsTourScheduled => _tourScheduled;

    /// <summary>Stops the tour for good when the reader interacts with the card.</summary>
    private void StopTour()
    {
        _touched = true;
        StopTourTimer();
    }

    private void StopTourTimer()
    {
        _tourScheduled = false;
        _tourRemaining = 0.0;
    }

    /// <summary>Schedules the next tour step on the single UIClock loop when idle at Ready or Inserted.</summary>
    private void ScheduleTour()
    {
        StopTourTimer();
        if (!EffectiveAutoPlay || _touched || _status is not (ReplyDraftStatus.Ready or ReplyDraftStatus.Inserted))
        {
            return;
        }
        _tourScheduled = true;
        _tourRemaining = _status == ReplyDraftStatus.Inserted
            ? ReplyDraftToken.TourInsertedPauseSeconds
            : ReplyDraftToken.TourPauseSeconds;
        UpdateClock();
    }

    private void StepTour(double dt)
    {
        if (!_tourScheduled) return;
        _tourRemaining -= dt;
        if (_tourRemaining > 0.0) return;
        _tourScheduled = false;
        _tourRemaining = 0.0;
        TourNext();
    }

    /// <summary>
    /// The renewal example tours all three suggestions. The default six-step tour follows:
    /// Concise -> Formal -> Short -> 2nd quick reply -> Insert -> reset to Friendly / Medium / 1st quick reply with fresh draft.
    /// </summary>
    internal void TourNext()
    {
        _tourScheduled = false;
        if (!EffectiveAutoPlay || _touched || _status is not (ReplyDraftStatus.Ready or ReplyDraftStatus.Inserted))
        {
            return;
        }

        int step = _tourStep;
        if (PlayingSimulation?.RenewalTour == true && DisplayedSuggestions.Count >= 3)
        {
            _tourStep = (_tourStep + 1) % 9;
            switch (step)
            {
                case 0: SetToneInternal(ReplyDraftTone.Concise, fromReader: false); break;
                case 1: SetToneInternal(ReplyDraftTone.Formal, fromReader: false); break;
                case 2: SetLengthInternal(ReplyDraftLength.Long, fromReader: false); break;
                case 3: SelectSuggestionInternal(DisplayedSuggestions[1], fromReader: false); break;
                case 4:
                    _tone = ReplyDraftTone.Friendly;
                    _length = ReplyDraftLength.Short;
                    SyncOptionGroupsImperative(animate: true);
                    Begin(ReplyDraftMode.Rewrite, hold: false);
                    break;
                case 5: _ = Insert(); break;
                case 6: SetLengthInternal(ReplyDraftLength.Medium, fromReader: false); break;
                case 7: SelectSuggestionInternal(DisplayedSuggestions[2], fromReader: false); break;
                default:
                    _length = ReplyDraftLength.Short;
                    SyncOptionGroupsImperative(animate: true);
                    SelectSuggestionInternal(DisplayedSuggestions[0], fromReader: false);
                    break;
            }
            return;
        }
        _tourStep = (_tourStep + 1) % 6;
        switch (step)
        {
            case 0:
                SetToneInternal(ReplyDraftTone.Concise, fromReader: false);
                break;
            case 1:
                SetToneInternal(ReplyDraftTone.Formal, fromReader: false);
                break;
            case 2:
                SetLengthInternal(ReplyDraftLength.Short, fromReader: false);
                break;
            case 3:
                var list = DisplayedSuggestions;
                if (list.Count > 1)
                {
                    SelectSuggestionInternal(list[1], fromReader: false);
                }
                else
                {
                    TourNext();
                }
                break;
            case 4:
                _ = Insert();
                break;
            default:
                _tone = ReplyDraftTone.Friendly;
                _length = ReplyDraftLength.Medium;
                var suggestions = DisplayedSuggestions;
                _selectedSuggestionId = suggestions.Count > 0 ? suggestions[0].Id : null;
                SyncChipsImperative();
                SyncOptionGroupsImperative(animate: true);
                Begin(ReplyDraftMode.Draft, hold: true);
                break;
        }
    }
}
