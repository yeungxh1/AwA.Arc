using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Computed Arc design tokens for a specific <see cref="ArcThemeState"/>.
/// Mirrors TKCode.Arc.Core/Theme/ArcDesignToken.cs and exports CSS custom properties (--arc-*) for AwAUI.
/// </summary>
public sealed record ArcDesignTokens
{
    public bool IsDark { get; init; }
    public ArcDensity Density { get; init; }
    public ArcMotionLevel MotionLevel { get; init; }
    /// <summary>Contrast mode used to compute this token snapshot.</summary>
    public ArcContrastMode ContrastMode { get; init; } = ArcContrastMode.Standard;
    /// <summary>True when <see cref="ContrastMode"/> is <see cref="ArcContrastMode.High"/>.</summary>
    public bool IsHighContrast => ContrastMode == ArcContrastMode.High;

    // Surfaces, text, borders
    public Color Background { get; init; }
    public Color Surface { get; init; }
    public Color SurfaceRaised { get; init; }
    public Color SurfaceMuted { get; init; }
    public Color Scrim { get; init; }
    public Color Foreground { get; init; }
    public Color TextSecondary { get; init; }
    public Color TextMuted { get; init; }
    public Color Border { get; init; }
    public Color BorderSubtle { get; init; }
    public Color BorderStrong { get; init; }

    // Accent & selection controls
    public Color Accent { get; init; }
    public Color AccentStrong { get; init; }
    public Color AccentSubtle { get; init; }
    public Color AccentForeground { get; init; }
    public string AccentPreset { get; init; } = "neutral";
    public Color ControlOn { get; init; }
    public Color ControlOnSubtle { get; init; }
    public Color ControlGlyph { get; init; }
    public Color ControlTrack { get; init; }
    public Color ControlTrackHover { get; init; }
    public Color ControlThumb { get; init; }
    public Color ControlThumbOn { get; init; }
    public Color ControlFill { get; init; }

    // Scrollbar
    public Color ScrollbarTrack { get; init; }
    public Color ScrollbarThumb { get; init; }
    public Color ScrollbarThumbHover { get; init; }
    public Color ScrollbarThumbActive { get; init; }
    public double ScrollbarSize { get; init; }
    public double ScrollbarRadius { get; init; }

    // Status & chart series
    public Color Success { get; init; }
    public Color Warning { get; init; }
    public Color Danger { get; init; }
    public Color SuccessSubtle { get; init; }
    public Color WarningSubtle { get; init; }
    public Color DangerSubtle { get; init; }
    public Color Series1 { get; init; }
    public Color Series2 { get; init; }
    public Color Series3 { get; init; }
    public Color Series4 { get; init; }
    public Color FocusRing { get; init; }
    public Color DangerDisabledForeground { get; init; }
    public Color GhostRaisedHoverBackground { get; init; }

    // Geometry
    public double RadiusControl { get; init; }
    public double RadiusPanel { get; init; }
    public double RadiusSurface { get; init; }
    public double RadiusPill { get; init; }
    public double ControlSizeSM { get; init; }
    public double ControlSizeMD { get; init; }
    public double ControlSizeLG { get; init; }
    public double GlyphSizeSM { get; init; }
    public double GlyphSizeMD { get; init; }
    public double GlyphSizeLG { get; init; }

    // Typography
    public double TypeXS { get; init; }
    public double TypeSM { get; init; }
    public double TypeBase { get; init; }
    public double TypeLG { get; init; }
    public double TypeXL { get; init; }

    // Shadows (CSS strings)
    public string ShadowResting { get; init; } = "";
    public string ShadowRaised { get; init; } = "";
    public string ShadowFloating { get; init; } = "";
    public string ControlThumbShadow { get; init; } = "";

    /// <summary>Computes all semantic Arc tokens from <paramref name="state"/>.</summary>
    public static ArcDesignTokens Compute(ArcThemeState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        bool isDark = state.Appearance == ArcAppearance.Dark;
        bool compact = state.Density == ArcDensity.Compact;
        var n = ArcPalette.Neutrals(isDark);
        var accent = state.AccentSeed.HasValue
            ? ArcPalette.Resolve(state.AccentSeed.Value, isDark)
            : ArcPalette.Resolve(state.AccentPreset, isDark);

        double radiusControl = compact ? 10 : 18;
        double radiusPanel = compact ? 16 : 26;
        double radiusSurface = compact ? 20 : 34;
        double radiusPill = 9999;

        if (state.CornerFactor.HasValue)
        {
            double f = state.CornerFactor.Value;
            radiusControl = Math.Round(radiusControl * f, 2);
            radiusPanel = Math.Round(radiusPanel * f, 2);
            radiusSurface = Math.Round(radiusSurface * f, 2);
            if (f == 0)
            {
                radiusPill = 0;
            }
        }

        var tokens = new ArcDesignTokens
        {
            IsDark = isDark,
            Density = state.Density,
            MotionLevel = state.MotionLevel,
            ContrastMode = state.ContrastMode,
            Background = n.Background,
            Surface = n.Surface,
            SurfaceRaised = n.SurfaceRaised,
            SurfaceMuted = n.SurfaceMuted,
            Scrim = n.Scrim,
            Foreground = n.Foreground,
            TextSecondary = n.TextSecondary,
            TextMuted = n.TextMuted,
            Border = n.Border,
            BorderSubtle = n.BorderSubtle,
            BorderStrong = n.BorderStrong,
            Accent = accent.Accent,
            AccentStrong = accent.AccentStrong,
            AccentSubtle = accent.AccentSubtle,
            AccentForeground = accent.AccentForeground,
            AccentPreset = accent.Preset,
            ControlOn = accent.ControlOn,
            ControlOnSubtle = Oklch.WithAlpha(accent.ControlOn, 0.10),
            ControlGlyph = accent.ControlGlyph,
            ControlTrack = n.ControlTrack,
            ControlTrackHover = n.ControlTrackHover,
            ControlThumb = n.ControlThumb,
            ControlThumbOn = accent.ControlThumbOn,
            ControlFill = accent.ControlFill,
            ScrollbarTrack = Color.Transparent,
            ScrollbarThumb = Oklch.WithAlpha(n.Foreground, isDark ? 0.24 : 0.20),
            ScrollbarThumbHover = Oklch.WithAlpha(n.Foreground, isDark ? 0.42 : 0.36),
            ScrollbarThumbActive = Oklch.WithAlpha(accent.Accent, isDark ? 0.78 : 0.72),
            ScrollbarSize = compact ? 8 : 10,
            ScrollbarRadius = radiusPill,
            Success = n.Success,
            Warning = n.Warning,
            Danger = n.Danger,
            SuccessSubtle = Oklch.WithAlpha(n.Success, isDark ? 0.16 : 0.12),
            WarningSubtle = Oklch.WithAlpha(n.Warning, isDark ? 0.16 : 0.12),
            DangerSubtle = Oklch.WithAlpha(n.Danger, isDark ? 0.16 : 0.12),
            Series1 = accent.Series1,
            Series2 = accent.Series2,
            Series3 = accent.Series3,
            Series4 = accent.Series4,
            FocusRing = Oklch.WithAlpha(accent.AccentStrong, 0.72),
            DangerDisabledForeground = Oklch.MixOklab(n.SurfaceMuted, n.Danger, 0.55),
            GhostRaisedHoverBackground = Oklch.MixOklab(n.SurfaceRaised, n.Foreground, isDark ? 0.07 : 0.05),
            RadiusControl = radiusControl,
            RadiusPanel = radiusPanel,
            RadiusSurface = radiusSurface,
            RadiusPill = radiusPill,
            ControlSizeSM = compact ? 28 : 36,
            ControlSizeMD = compact ? 34 : 44,
            ControlSizeLG = compact ? 40 : 50,
            GlyphSizeSM = compact ? 14 : 16,
            GlyphSizeMD = compact ? 16 : 20,
            GlyphSizeLG = compact ? 20 : 24,
            TypeXS = 12,
            TypeSM = compact ? 13 : 14,
            TypeBase = compact ? 14 : 16,
            TypeLG = compact ? 16 : 18,
            TypeXL = compact ? 18 : 22,
            ControlThumbShadow = isDark
                ? "0 0 0 0.5px rgba(0, 0, 0, 0.30), 0 1px 2px 0 rgba(0, 0, 0, 0.35), 0 2px 6px 0 rgba(0, 0, 0, 0.20)"
                : "0 0 0 0.5px rgba(0, 0, 0, 0.07), 0 1px 2px 0 rgba(0, 0, 0, 0.14), 0 2px 6px 0 rgba(0, 0, 0, 0.06)",
            ShadowResting = isDark
                ? "0 1px 2px 0 rgba(0, 0, 0, 0.18)"
                : "0 1px 2px 0 rgba(0, 0, 0, 0.04)",
            ShadowRaised = isDark
                ? "0 8px 22px 0 rgba(0, 0, 0, 0.22)"
                : "0 6px 18px 0 rgba(0, 0, 0, 0.07), 0 1px 3px 0 rgba(0, 0, 0, 0.04)",
            ShadowFloating = isDark
                ? "0 22px 55px 0 rgba(0, 0, 0, 0.34)"
                : "0 20px 48px 0 rgba(0, 0, 0, 0.11), 0 3px 10px 0 rgba(0, 0, 0, 0.04)",
        };

        return state.ContrastMode == ArcContrastMode.High ? BoostContrast(tokens) : tokens;
    }

    /// <summary>Maps a host <c>prefers-color-scheme</c> preference to an <see cref="ArcAppearance"/>.</summary>
    public static ArcAppearance ResolveAppearanceForColorScheme(bool prefersDark)
        => prefersDark ? ArcAppearance.Dark : ArcAppearance.Light;

    /// <summary>Maps a host <c>prefers-contrast: more</c> or forced-colors preference to an <see cref="ArcContrastMode"/>.</summary>
    public static ArcContrastMode ResolveContrastForPreference(bool prefersMoreContrast)
        => prefersMoreContrast ? ArcContrastMode.High : ArcContrastMode.Standard;

    /// <summary>
    /// Returns a high-contrast boosted copy of <paramref name="tokens"/> guaranteeing strong border,
    /// focus-ring, text, status, and accent separation against the surface background (targeting WCAG AAA &gt;= 7:1).
    /// </summary>
    public static ArcDesignTokens BoostContrast(ArcDesignTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        bool isDark = tokens.IsDark;

        var background = isDark ? Color.Parse("#000000") : Color.Parse("#FFFFFF");
        var surface = isDark ? Color.Parse("#0A0A0A") : Color.Parse("#FFFFFF");
        var surfaceRaised = isDark ? Color.Parse("#121212") : Color.Parse("#FFFFFF");
        var surfaceMuted = isDark ? Color.Parse("#1A1A1A") : Color.Parse("#F2F2F2");
        var foreground = isDark ? Color.Parse("#FFFFFF") : Color.Parse("#000000");
        var textSecondary = isDark ? Color.Parse("#F0F0F0") : Color.Parse("#1A1A1A");
        var textMuted = isDark ? Color.Parse("#D4D4D4") : Color.Parse("#333333");
        var border = isDark ? Color.Parse("#FFFFFF") : Color.Parse("#000000");
        var borderSubtle = isDark ? Color.Parse("#A8A8A8") : Color.Parse("#4D4D4D");
        var borderStrong = border;
        var controlTrack = isDark ? Color.Parse("#A8A8A8") : Color.Parse("#4D4D4D");
        var controlTrackHover = isDark ? Color.Parse("#D4D4D4") : Color.Parse("#262626");
        var controlThumb = background;
        var scrim = isDark ? Color.Parse("#000000CC") : Color.Parse("#000000A6");

        var accent = EnsureContrastAgainst(tokens.Accent, background, isDark, minRatio: 7.0);
        var accentStrong = EnsureContrastAgainst(tokens.AccentStrong, background, isDark, minRatio: 9.0);
        var accentForeground = PickHighContrastForeground(accent);
        var controlOn = accentStrong;
        var controlThumbOn = PickHighContrastForeground(controlOn);
        var accentSubtle = Oklch.WithAlpha(accent, isDark ? 0.30 : 0.18);

        var success = isDark ? Color.Parse("#66FF8C") : Color.Parse("#005A1B");
        var warning = isDark ? Color.Parse("#FFD644") : Color.Parse("#7A4900");
        var danger = isDark ? Color.Parse("#FF9490") : Color.Parse("#A40014");

        return tokens with
        {
            ContrastMode = ArcContrastMode.High,
            Background = background,
            Surface = surface,
            SurfaceRaised = surfaceRaised,
            SurfaceMuted = surfaceMuted,
            Scrim = scrim,
            Foreground = foreground,
            TextSecondary = textSecondary,
            TextMuted = textMuted,
            Border = border,
            BorderSubtle = borderSubtle,
            BorderStrong = borderStrong,
            Accent = accent,
            AccentStrong = accentStrong,
            AccentSubtle = accentSubtle,
            AccentForeground = accentForeground,
            ControlOn = controlOn,
            ControlOnSubtle = Oklch.WithAlpha(controlOn, isDark ? 0.24 : 0.16),
            ControlGlyph = controlThumbOn,
            ControlTrack = controlTrack,
            ControlTrackHover = controlTrackHover,
            ControlThumb = controlThumb,
            ControlThumbOn = controlThumbOn,
            ControlFill = controlOn,
            ScrollbarTrack = surfaceMuted,
            ScrollbarThumb = borderSubtle,
            ScrollbarThumbHover = foreground,
            ScrollbarThumbActive = accentStrong,
            Success = success,
            Warning = warning,
            Danger = danger,
            SuccessSubtle = Oklch.WithAlpha(success, isDark ? 0.28 : 0.16),
            WarningSubtle = Oklch.WithAlpha(warning, isDark ? 0.28 : 0.16),
            DangerSubtle = Oklch.WithAlpha(danger, isDark ? 0.28 : 0.16),
            FocusRing = foreground,
            DangerDisabledForeground = Oklch.MixOklab(surfaceMuted, danger, 0.72),
            GhostRaisedHoverBackground = Oklch.MixOklab(surfaceRaised, foreground, isDark ? 0.18 : 0.12),
        };
    }

    private static Color EnsureContrastAgainst(Color color, Color background, bool isDark, double minRatio)
    {
        if (Oklch.Contrast(color, background) >= minRatio)
        {
            return color;
        }
        var (l, c, h) = Oklch.FromColor(color);
        var candidate = color;
        for (int i = 0; i < 24; i++)
        {
            l = isDark ? Math.Min(1.0, l + 0.04) : Math.Max(0.0, l - 0.04);
            if (isDark && l > 0.90) c *= 0.85;
            if (!isDark && l < 0.20) c *= 0.85;
            candidate = Oklch.ToColor(l, c, h);
            if (Oklch.Contrast(candidate, background) >= minRatio)
            {
                return candidate;
            }
        }
        return isDark ? Color.Parse("#FFFFFF") : Color.Parse("#000000");
    }

    private static Color PickHighContrastForeground(Color background)
    {
        var black = Color.Parse("#000000");
        var white = Color.Parse("#FFFFFF");
        return Oklch.Contrast(black, background) >= Oklch.Contrast(white, background) ? black : white;
    }

    private KeyValuePair<string, string>[]? _cachedBaseCssVars;

    /// <summary>Returns cached base CSS custom property pairs (--arc-*) without allocating a dictionary.</summary>
    internal ReadOnlySpan<KeyValuePair<string, string>> GetBaseCssVariables()
        => _cachedBaseCssVars ??= BuildBaseCssVariables();

    private KeyValuePair<string, string>[] BuildBaseCssVariables()
    {
        static string Px(double v) => v.ToString("0.##", CultureInfo.InvariantCulture) + "px";
        static string Hex(Color c) => Oklch.ToCssHex(c);

        return
        [
            new("--arc-background", Hex(Background)),
            new("--arc-surface", Hex(Surface)),
            new("--arc-surface-raised", Hex(SurfaceRaised)),
            new("--arc-surface-muted", Hex(SurfaceMuted)),
            new("--arc-scrim", Hex(Scrim)),
            new("--arc-foreground", Hex(Foreground)),
            new("--arc-text-secondary", Hex(TextSecondary)),
            new("--arc-text-muted", Hex(TextMuted)),
            new("--arc-border", Hex(Border)),
            new("--arc-border-subtle", Hex(BorderSubtle)),
            new("--arc-border-strong", Hex(BorderStrong)),
            new("--arc-accent", Hex(Accent)),
            new("--arc-accent-strong", Hex(AccentStrong)),
            new("--arc-accent-subtle", Hex(AccentSubtle)),
            new("--arc-accent-foreground", Hex(AccentForeground)),
            new("--arc-control-on", Hex(ControlOn)),
            new("--arc-control-on-subtle", Hex(ControlOnSubtle)),
            new("--arc-control-glyph", Hex(ControlGlyph)),
            new("--arc-control-track", Hex(ControlTrack)),
            new("--arc-control-track-hover", Hex(ControlTrackHover)),
            new("--arc-control-thumb", Hex(ControlThumb)),
            new("--arc-control-thumb-on", Hex(ControlThumbOn)),
            new("--arc-control-fill", Hex(ControlFill)),
            new("--arc-scrollbar-track", Hex(ScrollbarTrack)),
            new("--arc-scrollbar-thumb", Hex(ScrollbarThumb)),
            new("--arc-scrollbar-thumb-hover", Hex(ScrollbarThumbHover)),
            new("--arc-scrollbar-thumb-active", Hex(ScrollbarThumbActive)),
            new("--arc-scrollbar-size", Px(ScrollbarSize)),
            new("--arc-scrollbar-radius", Px(ScrollbarRadius)),
            new("--arc-success", Hex(Success)),
            new("--arc-warning", Hex(Warning)),
            new("--arc-danger", Hex(Danger)),
            new("--arc-success-subtle", Hex(SuccessSubtle)),
            new("--arc-warning-subtle", Hex(WarningSubtle)),
            new("--arc-danger-subtle", Hex(DangerSubtle)),
            new("--arc-series-1", Hex(Series1)),
            new("--arc-series-2", Hex(Series2)),
            new("--arc-series-3", Hex(Series3)),
            new("--arc-series-4", Hex(Series4)),
            new("--arc-focus-ring", Hex(FocusRing)),
            new("--arc-danger-disabled", Hex(DangerDisabledForeground)),
            new("--arc-ghost-raised-hover", Hex(GhostRaisedHoverBackground)),
            new("--arc-radius-control", Px(RadiusControl)),
            new("--arc-radius-panel", Px(RadiusPanel)),
            new("--arc-radius-surface", Px(RadiusSurface)),
            new("--arc-radius-pill", Px(RadiusPill)),
            new("--arc-control-sm", Px(ControlSizeSM)),
            new("--arc-control-md", Px(ControlSizeMD)),
            new("--arc-control-lg", Px(ControlSizeLG)),
            new("--arc-btn-px-sm", Px(Density == ArcDensity.Compact ? 10 : 12)),
            new("--arc-btn-px-md", Px(Density == ArcDensity.Compact ? 12 : 16)),
            new("--arc-btn-px-lg", Px(Density == ArcDensity.Compact ? 16 : 20)),
            new("--arc-glyph-sm", Px(GlyphSizeSM)),
            new("--arc-glyph-md", Px(GlyphSizeMD)),
            new("--arc-glyph-lg", Px(GlyphSizeLG)),
            new("--arc-type-xs", Px(TypeXS)),
            new("--arc-type-sm", Px(TypeSM)),
            new("--arc-type-base", Px(TypeBase)),
            new("--arc-type-lg", Px(TypeLG)),
            new("--arc-type-xl", Px(TypeXL)),
            new("--arc-shadow-resting", ShadowResting),
            new("--arc-shadow-raised", ShadowRaised),
            new("--arc-shadow-floating", ShadowFloating),
            new("--arc-shadow-thumb", ControlThumbShadow),
        ];
    }

    /// <summary>Produces the CSS custom property map (--arc-*) for runtime application on a UIRoot or Element.</summary>
    public Dictionary<string, string> ToCssVariables(IReadOnlyDictionary<string, string>? overrides = null)
    {
        var baseVars = GetBaseCssVariables();
        var vars = new Dictionary<string, string>(baseVars.Length + (overrides?.Count ?? 0), StringComparer.Ordinal);
        for (int i = 0; i < baseVars.Length; i++)
        {
            vars[baseVars[i].Key] = baseVars[i].Value;
        }

        if (overrides is not null)
        {
            foreach (var kv in overrides)
            {
                vars[kv.Key] = kv.Value;
            }
        }

        return vars;
    }
}
