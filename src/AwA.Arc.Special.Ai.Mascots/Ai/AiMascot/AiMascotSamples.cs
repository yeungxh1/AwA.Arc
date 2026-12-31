namespace AwA.Arc.Special.Ai;

/// <summary>
/// The self-playing tour an <see cref="AiMascot"/> plays when <see cref="AiMascot.Status"/> is not set (the docs demo):
/// every state in the order a real reply goes through them, each long enough to show its motion, then around again.
/// </summary>
public static class AiMascotSamples
{
    /// <summary>The blue Atlas assistant used in the live preview. Omit the pose to play the tour.</summary>
    public static AiMascot CreateAtlas(AiMascotStatus? status = null)
    {
        _ = ArcThemeManager.Tokens;
        var palette = ArcSpecialAiParts.ExampleTokens;
        return new AiMascot
        {
            Status = status,
            Size = 148,
            AssistantName = "Atlas",
            BodyColor = palette.Accent,
            EyeColor = palette.AccentForeground,
        };
    }

    /// <summary>The states of the tour and how long each is shown (seconds; writing shows two writing cycles).</summary>
    public static readonly (AiMascotStatus Status, double Seconds)[] Tour =
    [
        (AiMascotStatus.Idle, 3.4),
        (AiMascotStatus.Listening, 3.0),
        (AiMascotStatus.Thinking, 3.6),
        (AiMascotStatus.Writing, 5.0),
        (AiMascotStatus.Done, 2.6),
        (AiMascotStatus.Error, 2.4),
    ];
}
