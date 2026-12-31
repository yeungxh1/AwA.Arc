using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

public sealed partial class ToneTunerSimulation
{
    /// <summary>Offline billing conversation with all four voices at each formality and detail level.</summary>
    public static ToneTunerSimulation CreateBillingReply() => new()
    {
        RecipientName = "Sofia Ramirez",
        RecipientSubject = "Re: Duplicate charge",
        Model = "Claude Sonnet 5.5",
        Text = BillingText(ToneSettings.Default),
        Latency = TimeSpan.FromMilliseconds(340),
        Versions = BillingVersions,
    };

    private static IReadOnlyList<ToneTunerVersion> BillingVersions => field ??= BuildBillingVersions();

    private static IReadOnlyList<ToneTunerVersion> BuildBillingVersions()
    {
        var versions = new List<ToneTunerVersion>(36);
        foreach (var voice in Enum.GetValues<ToneVoice>())
        for (int formality = 0; formality < 3; formality++)
        for (int detail = 0; detail < 3; detail++)
        {
            var settings = new ToneSettings(formality, detail, voice);
            versions.Add(new ToneTunerVersion(settings, BillingText(settings)));
        }
        return versions.AsReadOnly();
    }

    private static string BillingText(ToneSettings settings)
    {
        var (greeting, signature) = settings.F switch
        {
            0 => ("Hi Sofia,", "Cheers,\nJordan"),
            1 => ("Hello Sofia,", "Best,\nJordan"),
            _ => ("Dear Ms. Ramirez,", "Kind regards,\nJordan Reyes, Billing support"),
        };
        var (introduction, closing) = (settings.F, settings.Voice) switch
        {
            (0, ToneVoice.Neutral) => (
                "Thanks for spotting that second charge on your October statement.",
                "Let me know if anything else looks wrong."),
            (0, ToneVoice.Friendly) => (
                "Thanks for letting us know right away! I’m sorry about that second charge this month.",
                "Tell me if anything else looks off. Happy to help!"),
            (0, ToneVoice.Confident) => (
                "We’ve sorted out that duplicate charge for you.",
                "All taken care of."),
            (0, _) => (
                "I’m so sorry we billed you twice. I know how hard it is when a bill is due.",
                "If it affects your card again, I’ll investigate this personally."),
            (1, ToneVoice.Neutral) => (
                "Thank you for flagging the duplicate charge on your October statement.",
                "Let me know if anything else looks wrong."),
            (1, ToneVoice.Friendly) => (
                "Thanks so much for catching that double charge. I’m sorry about the trouble this has caused.",
                "Drop me a note if anything else looks off!"),
            (1, ToneVoice.Confident) => (
                "You identified the duplicate charge. We have now resolved the issue.",
                "No additional steps are needed on your part."),
            (1, _) => (
                "I’m sorry we charged twice. Shortfalls at month end can make life hard for small teams.",
                "Please tell me of any issues with your card. I will fix them right away."),
            (_, ToneVoice.Neutral) => (
                "Thank you for bringing this duplicate payment on your October statement to our attention.",
                "Please contact us if you notice any other errors."),
            (_, ToneVoice.Friendly) => (
                "Thank you very much for letting us know about this duplicate transaction on your October invoice.",
                "Please let me know of any other problems regarding this billing issue."),
            (_, ToneVoice.Confident) => (
                "We investigated that duplicate charge on your latest invoice and have now resolved it.",
                "No further action is required regarding this payment."),
            (_, _) => (
                "We sincerely apologize for this duplicate payment. We recognize the disruption this can cause at month end.",
                "If you experience any further issues, please contact me directly so I can resolve them for you."),
        };
        string payment = (settings.F, settings.D) switch
        {
            (0, 0) => "We’ve refunded the extra $1,240.",
            (0, _) => "We’ve refunded the extra $1,240, so it should land on your card in 5 to 10 business days.",
            (1, 0) => "We have refunded the extra $1,240.00.",
            (1, _) => "We have refunded the extra $1,240.00, and it should reach your card within 5 to 10 business days.",
            (_, 0) => "We have issued a $1,240.00 refund to your card ending in 4417 today.",
            (_, _) when settings.Voice == ToneVoice.Confident => "We have issued a $1,240.00 refund to your card ending in 4417. The credit should appear on your statement within 5 to 10 business days.",
            (_, _) when settings.Voice == ToneVoice.Empathetic => "We have issued a $1,240.00 refund to your card ending in 4417. It should reach your account in the next 5 to 10 business days.",
            (_, _) => "We have issued a $1,240.00 refund to your card ending in 4417. It should now appear on your statement within 5 to 10 business days.",
        };
        if (settings.D == 2)
        {
            payment += settings.F switch
            {
                0 => " A timeout caused us to retry the payment twice. We’ve fixed the issue so it won’t happen again.",
                1 => " A timeout triggered two payment retries. We have added a check to make sure the same error cannot recur.",
                _ => " After a connection timeout, the system attempted the same payment twice. We have introduced a safeguard to prevent this from happening again.",
            };
        }
        return $"{greeting}\n\n{introduction} {payment}\n\n{closing}\n\n{signature}";
    }
}
