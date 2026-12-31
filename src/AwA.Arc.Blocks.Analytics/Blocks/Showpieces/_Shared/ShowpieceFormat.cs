using System;
using System.Globalization;

namespace AwA.Arc.Blocks;

internal readonly record struct ShowpieceCompactParts(double Scaled, int Decimals, string Unit);

internal static class ShowpieceFormat
{
    public static readonly CultureInfo DefaultCulture = ArcCulture.EnUs;
    public const string Missing = "—";

    private static readonly string[] s_fixedFormats = ["F0", "F1", "F2", "F3", "F4"];
    private static readonly string[] s_numberFormats = ["N0", "N1", "N2", "N3", "N4"];

    private static string FixedFormat(int decimals) =>
        (uint)decimals < (uint)s_fixedFormats.Length ? s_fixedFormats[decimals] : "F" + decimals;

    private static string NumberFormat(int decimals) =>
        (uint)decimals < (uint)s_numberFormats.Length ? s_numberFormats[decimals] : "N" + decimals;

    public static ShowpieceCompactParts CompactParts(double value)
    {
        var abs = Math.Abs(value);
        if (abs >= 999_995_000) return new ShowpieceCompactParts(value / 1_000_000_000, 2, "B");
        if (abs >= 999_500) return new ShowpieceCompactParts(value / 1_000_000, 2, "M");
        if (abs >= 999.5) return new ShowpieceCompactParts(value / 1_000, 0, "K");
        return new ShowpieceCompactParts(value, 0, string.Empty);
    }

    public static string CompactCurrency(double value, string symbol = "$", CultureInfo? culture = null)
    {
        if (!double.IsFinite(value)) return Missing;
        culture ??= DefaultCulture;
        var parts = CompactParts(value);
        var number = Math.Abs(parts.Scaled).ToString(FixedFormat(parts.Decimals), culture);
        var negative = value < 0 && Math.Round(Math.Abs(parts.Scaled), parts.Decimals) > 0;
        return (negative ? culture.NumberFormat.NegativeSign : string.Empty) + symbol + number + parts.Unit;
    }

    public static string Grouped(double value, int decimals = 0, CultureInfo? culture = null)
        => double.IsFinite(value) ? value.ToString(NumberFormat(Math.Max(0, decimals)), culture ?? DefaultCulture) : Missing;

    public static string Currency(double value, int decimals = 0, string symbol = "$", CultureInfo? culture = null)
    {
        if (!double.IsFinite(value)) return Missing;
        culture ??= DefaultCulture;
        int d = Math.Max(0, decimals);
        var number = Math.Abs(value).ToString(NumberFormat(d), culture);
        var negative = value < 0 && Math.Round(Math.Abs(value), d) > 0;
        return (negative ? culture.NumberFormat.NegativeSign : string.Empty) + symbol + number;
    }

    public static string Percent(double fraction, int decimals = 0, bool signed = false, CultureInfo? culture = null)
    {
        if (!double.IsFinite(fraction)) return Missing;
        culture ??= DefaultCulture;
        decimals = Math.Max(0, decimals);
        var percent = fraction * 100;
        var rounded = Math.Round(Math.Abs(percent), decimals, MidpointRounding.AwayFromZero);
        var text = rounded.ToString(NumberFormat(decimals), culture);
        if (rounded == 0) return text + "%";
        var sign = percent < 0 ? culture.NumberFormat.NegativeSign : signed ? culture.NumberFormat.PositiveSign : string.Empty;
        return sign + text + "%";
    }

    public static string ZoomReadout(double zoom, CultureInfo? culture = null)
    {
        if (!double.IsFinite(zoom)) return Missing;
        culture ??= DefaultCulture;
        return (zoom < 10 ? zoom.ToString("F1", culture) : Math.Round(zoom).ToString("F0", culture)) + "×";
    }
}
