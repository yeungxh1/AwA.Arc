using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

internal static class GrowthMarks
{
    internal static SvgDocument Supabase => field ??= Mark("M13 1 1 15h10v8l12-14H13Z", "#3ecf8e");

    internal static SvgDocument Raycast => field ??= Mark(
        "M7 6l11 11-2 2L5 8zm2-2 2-2 11 11-2 2zm-6 6 11 11H8l-6-6zM14 1h4l5 5v4zm-3 8h4v4h-4z");

    internal static SvgDocument Resend => field ??= Mark(
        "M3 3h11C22 3 22 13 13 13l8 8h-6l-8-8v-2h6a2 2 0 1 0 0-4H3z");

    internal static SvgDocument Verified => field ??= SvgDocument.Parse(
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='currentColor' " +
        "stroke-width='1.35' stroke-linecap='round' stroke-linejoin='round'>" +
        "<path d='M8 4q4-4.8 8 0 5 0 4.5 4.5 4 3.5 0 7 0 5-4.5 4.5-4 4.5-8 0-5 0-4.5-4.5-4-3.5 0-7Q3 4 8 4Z'/>" +
        "<path d='m9 12 2 2 4-4'/></svg>");

    private static SvgDocument Mark(string path, string fill = "currentColor") => SvgDocument.Parse(
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24'><path fill='{fill}' d='{path}'/></svg>");

    private static readonly AiAvatar s_blue = new(0x455af0, 0xb1efff, 0x8ce2ff, 0x30c1ef, 0x2c309e);
    private static readonly AiAvatar s_violet = new(0x758add, 0xe4cee4, 0x80d4ed, 0x33afe4, 0x302d90);
    private static readonly AiAvatar s_peach = new(0xffa685, 0xffdfbe, 0xb4ffed, 0xbceae0, 0xa55755);
    private static readonly AiAvatar s_lime = new(0x53d3a5, 0xd8faa2, 0x78eee3, 0x1a9eb7, 0x127085);
    private static readonly AiAvatar s_cyan = new(0x51b2db, 0x8bdef6, 0x85caf3, 0x3baecb, 0x2250b0);
    private static readonly AiAvatar s_rose = new(0xe76488, 0xffb1c7, 0xbccaff, 0x9396ea, 0x82245c);
    private static readonly AiAvatar s_pink = new(0x83cbd9, 0xe4e6ff, 0x86d3ed, 0xeb79cd, 0x263576);
    private static readonly AiAvatar s_gold = new(0xf9a485, 0xffffbb, 0xffcb9d, 0xea87a9, 0x963875);
    internal static void PaintAvatar(DrawingContext dc, string id, Rect bounds, float alpha)
    {
        var avatar = id switch
        {
            "daniel" => s_violet,
            "ryan" => s_pink,
            "chloe" => s_peach,
            "hannah" => s_lime,
            "priya" => s_rose,
            "mateo" or "marcus" => s_cyan,
            "jasmine" => s_gold,
            _ => s_blue,
        };
        avatar.Draw(dc, bounds, alpha);
    }
}
