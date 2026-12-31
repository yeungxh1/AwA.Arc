using System;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, and motion timing tokens of <see cref="MeetingSummary"/>,
/// matching official <c>TKCode.Arc.MeetingSummaryToken</c>, <c>MeetingSummary.Behavior</c>, and <c>MeetingSummaryParts</c>.
/// </summary>
internal static class MeetingSummaryTokens
{
    /// <summary>Lucide <c>video</c> glyph (24×24, stroke 1.75) used as the default platform mark.</summary>
    public static readonly SvgDocument VideoGlyph = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M16 13l5.223 3.482a.5.5 0 0 0 .777-.416V7.87a.5.5 0 0 0-.752-.432L16 10.5 " +
        "M4 6h10a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2z\"/></svg>");

    public static readonly SvgDocument MutedMic = SvgDocument.Parse(
        "<svg xmlns='http://www.w3.org/2000/svg' width='24' height='24' viewBox='0 0 24 24' " +
        "fill='none' stroke='currentColor' stroke-width='1.6' stroke-linecap='round' stroke-linejoin='round'>" +
        "<path d='M2 2l20 20M9 5a3 3 0 0 1 6 0v6m-6-2v3a3 3 0 0 0 4.5 2.6M5 10v2a7 7 0 0 0 11.5 5.4M19 10v2q0 1.7-.6 2.5M12 19v3M8 22h8'/></svg>");

    public static readonly string[] UiFonts =
        ["Inter", "-apple-system", "BlinkMacSystemFont", "SF Pro Text", "Segoe UI", "Roboto", "sans-serif"];

    public static readonly string[] MonoFonts =
        ["JetBrains Mono", "SF Mono", "Menlo", "Consolas", "monospace"];

    // ---- Card geometry (from TKCode.Arc MeetingSummaryToken) ----
    public const float CardMaxWidth = 640f;
    public const float CardMinWidth = 320f;
    public const float MarkTileSize = 36f;
    public const float MarkGlyphSize = 18f;
    public const float TitleFontSize = 15f;
    public const float TitleLineHeight = 22f;
    public const float MetaFontSize = 12f;
    public const float HeadingFontSize = 12f;
    public const float LineFontSize = 13f;
    public const float LineLineHeight = 22f;
    public const float BulletSize = 5f;
    public const float CheckHitSize = 28f;
    public const float CheckSize = 16f;
    public const float CheckRadius = 4.5f;
    public const float OwnerAvatarSize = 18f;
    public const float StampHeight = 22f;
    public const float StampFontSize = 11.5f;
    public const float SendHeight = 26f;
    public const float SendFontSize = 11.5f;
    public const float SkeletonHeight = 10f;
    public const float NarrowBreakpoint = 460f;
    public const float CompactBreakpoint = 520f;

    // ---- Motion timings (exact 1:1 with TKCode.Arc) ----
    /// <summary>Summarizing pass duration: 1000 ms.</summary>
    public static readonly TimeSpan PassDuration = TimeSpan.FromMilliseconds(1000);

    /// <summary>Simulated send duration: 900 ms.</summary>
    public static readonly TimeSpan SimulatedSend = TimeSpan.FromMilliseconds(900);

    /// <summary>Simulation auto-move delays after notes finish streaming.</summary>
    public static readonly TimeSpan SampleCheckDelay = TimeSpan.FromMilliseconds(900);
    public static readonly TimeSpan SampleSendDelay = TimeSpan.FromMilliseconds(800);

    /// <summary>One streamed word chunk's fade-in duration: 140 ms.</summary>
    public const double ChunkFadeSeconds = 0.140;

    /// <summary>Checkbox fill grow-in duration: 160 ms.</summary>
    public const double CheckFillInSeconds = 0.160;

    /// <summary>Checkbox stroke draw-in &amp; text color mute duration: 200 ms.</summary>
    public const double CheckDrawInSeconds = 0.200;

    /// <summary>Action item strikethrough left-to-right sweep duration: 240 ms.</summary>
    public const double StrikeInSeconds = 0.240;

    /// <summary>Unchecking reverses check, strike, and color mute over 120 ms.</summary>
    public const double CheckReverseSeconds = 0.120;

    /// <summary>Rolling completion counter digit transition: 180 ms.</summary>
    public const double CounterRollSeconds = 0.180;

    /// <summary>Send button state crossfade: 160 ms.</summary>
    public const double SendCrossfadeSeconds = 0.160;

    /// <summary>Copy → Check morph hold duration: 1500 ms.</summary>
    public const double CopyHoldSeconds = 1.500;

    /// <summary>Copy → Check icon morph transition: 180 ms.</summary>
    public const double CopyMorphSeconds = 0.180;

    /// <summary>Panel state fade-in duration: 150 ms.</summary>
    public const double PanelFadeSeconds = 0.150;

    /// <summary>Summarizing shimmer sweep period: 1.6 s.</summary>
    public const double ShimmerPeriodSeconds = 1.600;
}
