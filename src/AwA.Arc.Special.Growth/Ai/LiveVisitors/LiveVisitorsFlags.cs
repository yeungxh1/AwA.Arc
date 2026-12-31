using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Small, decorative vector flags for the simulated cities. A supplied Flag always takes precedence.</summary>
internal static class LiveVisitorsFlags
{
    [ThreadStatic] private static Dictionary<string, DisplayList>? s_flags;

    internal static bool Paint(DrawingContext dc, string country, Rect rect, float opacity)
    {
        var cache = s_flags ??= new(StringComparer.Ordinal);
        var bounds = new Rect(0, 0, 16, 12);
        if (!cache.TryGetValue(country, out var flag))
        {
            if (Artwork(country) is not { } content) return false;
            var svg = SvgDocument.Parse("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 16 12'>" +
                "<rect width='16' height='12' fill='white'/>" + content + "</svg>");
            cache[country] = flag = svg.ToDisplayList(bounds, new SvgRenderOptions());
        }

        dc.Save();
        dc.Translate(rect.X, rect.Y);
        var rounded = new RoundRect(bounds, 2);
        dc.ClipRoundRect(rounded);
        if (opacity < .999f) dc.PushLayer(new LayerOptions(opacity, bounds: bounds));
        dc.DrawDisplayList(flag);
        dc.StrokeRoundRect(rounded, new Color(0, 0, 0, .15f), new Stroke(1));
        if (opacity < .999f) dc.PopLayer();
        dc.Restore();
        return true;
    }

    private const string Union =
        "<path fill='#143776' d='M0 0h16v12H0z'/><path stroke='white' stroke-width='2.4' d='M0 0l16 12M0 12 16 0'/>" +
        "<path stroke='#cc1234' d='M0 0l16 12M0 12 16 0'/><path stroke='white' stroke-width='4' d='M8 0v12M0 6h16'/>" +
        "<path stroke='#cc1234' stroke-width='2' d='M8 0v12M0 6h16'/>";

    private static string? Artwork(string code) => code switch
    {
        "US" => "<path stroke='#b22134' d='M0 .5h16M0 2.3h16M0 4.1h16M0 6h16M0 7.9h16M0 9.7h16M0 11.5h16'/>" +
            "<path fill='#353865' d='M0 0h7v6.5H0z'/><path stroke='white' stroke-width='.5' stroke-dasharray='.5 1' d='M1 1h6M1 3h6M1 5h6'/>",
        "JP" => "<circle fill='#bc002d' cx='8' cy='6' r='3.5'/>",
        "DE" => "<path d='M0 0h16v4H0z'/><path fill='#d00' d='M0 4h16v4H0z'/><path fill='#ffce00' d='M0 8h16v4H0z'/>",
        "FR" => "<path fill='#0055a4' d='M0 0h5.3v12H0z'/><path fill='#ef4135' d='M10.7 0H16v12h-5.3z'/>",
        "IE" => "<path fill='#169b62' d='M0 0h5.3v12H0z'/><path fill='#ff883e' d='M10.7 0H16v12h-5.3z'/>",
        "NL" => "<path fill='#ae1c28' d='M0 0h16v4H0z'/><path fill='#21468b' d='M0 8h16v4H0z'/>",
        "IN" => "<path fill='#ff9933' d='M0 0h16v4H0z'/><path fill='#138808' d='M0 8h16v4H0z'/>" +
            "<circle cx='8' cy='6' r='1.3' fill='none' stroke='#000080' stroke-width='.55'/><circle cx='8' cy='6' r='.48' fill='#000080'/>",
        "CH" => "<path fill='#f00' d='M0 0h16v12H0z'/><path stroke='white' stroke-width='2.4' d='M4 6h8M8 2v8'/>",
        "ES" => "<path fill='#aa151b' d='M0 0h16v12H0z'/><path fill='#f1bf00' d='M0 3h16v6H0z'/>" +
            "<path fill='#ac1831' d='M3.5 4h2v3.5h-2z'/>",
        "GB" or "UK" => Union,
        "AU" => "<path fill='#102565' d='M0 0h16v12H0z'/><g transform='scale(.5)'>" + Union +
            "</g><path stroke='white' stroke-width='1.2' d='M3 9h2M12 3h1M10 6h1M14 5h1M12 9h1'/>",
        "MX" => "<path fill='#006847' d='M0 0h5.3v12H0z'/><path fill='#ce1126' d='M10.7 0H16v12h-5.3z'/>" +
            "<circle fill='#936b35' cx='8' cy='6' r='1.5'/>",
        "SE" => "<path fill='#006aa7' d='M0 0h16v12H0z'/><path stroke='#fecc00' stroke-width='2' d='M6 0v12M0 6h16'/>",
        "CA" => "<path fill='#f00' d='M0 0h4v12H0zM12 0h4v12h-4zM8 2l1 2 1-1v2h1l-1 2v1H8.5v2h-1V8H6V7L5 5h1V3l1 1z'/>",
        "BR" => "<path fill='#009739' d='M0 0h16v12H0z'/><path fill='#ffdf00' d='M1 6l7-5 7 5-7 5z'/>" +
            "<circle cx='8' cy='6' r='2.8' fill='#002776'/><path stroke='white' stroke-width='.5' d='M5.5 5.4q3 0 5 1.6' fill='none'/>",
        "SG" => "<path fill='#e11e35' d='M0 0h16v6H0z'/><path fill='white' d='M4 1a2 2 0 1 0 0 4 2.2 2.2 0 0 1 0-4'/>" +
            "<circle cx='5.3' cy='3' r='.9' fill='white'/>",
        "NG" => "<path fill='#008751' d='M0 0h5.3v12H0zM10.7 0H16v12h-5.3z'/>",
        "KE" => "<path d='M0 0h16v3.5H0z'/><path fill='#b00' d='M0 4.2h16v3.6H0z'/><path fill='#006600' d='M0 8.5h16V12H0z'/>" +
            "<path d='M8 1q-4 5 0 10 4-5 0-10'/>",
        "KR" => "<circle fill='#c60c30' cx='8' cy='6' r='2.9'/><path fill='#003478' d='M5.1 6a2.9 2.9 0 0 0 5.8 0Q9 8 8 6T5.1 6'/>" +
            "<path stroke='black' stroke-width='1.4' d='M2 4l2-2M2 8l2 2M14 4l-2-2M14 8l-2 2'/>",
        _ => null,
    };
}
