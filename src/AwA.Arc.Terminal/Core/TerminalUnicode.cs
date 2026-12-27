using System.Globalization;
using System.Text;

namespace AwA.Arc.Terminal;

/// <summary>Unicode cell width, combining mark, and box-drawing classification helpers.</summary>
public static class TerminalUnicode
{
    public static bool IsCombining(int codepoint)
    {
        if (codepoint < 0x0300) return false;
        if (codepoint is >= 0x0300 and <= 0x036F) return true;
        if (codepoint is >= 0x1AB0 and <= 0x1AFF) return true;
        if (codepoint is >= 0x1DC0 and <= 0x1DFF) return true;
        if (codepoint is >= 0x20D0 and <= 0x20FF) return true;
        if (codepoint is >= 0xFE00 and <= 0xFE0F) return true;
        if (codepoint is >= 0xFE20 and <= 0xFE2F) return true;
        if (codepoint is >= 0xE0100 and <= 0xE01EF) return true;
        if (!Rune.IsValid(codepoint)) return false;
        var cat = Rune.GetUnicodeCategory(new Rune(codepoint));
        return cat is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark;
    }

    public static bool IsZeroWidth(int codepoint)
    {
        if (codepoint is 0x200B or 0x200C or 0x200D or 0x2060 or 0xFEFF) return true;
        if (IsCombining(codepoint)) return true;
        if (codepoint < 0x0300 || !Rune.IsValid(codepoint)) return false;
        return Rune.GetUnicodeCategory(new Rune(codepoint)) == UnicodeCategory.Format;
    }

    public static bool IsWide(int codepoint)
    {
        if (codepoint < 0x1100) return false;
        return codepoint is
            (>= 0x1100 and <= 0x115F) or
            (>= 0x231A and <= 0x231B) or
            0x2329 or 0x232A or
            (>= 0x23E9 and <= 0x23EC) or
            0x23F0 or 0x23F3 or
            (>= 0x25FD and <= 0x25FE) or
            (>= 0x2614 and <= 0x2615) or
            (>= 0x2648 and <= 0x2653) or
            0x267F or 0x2693 or 0x26A1 or
            (>= 0x26AA and <= 0x26AB) or
            (>= 0x26BD and <= 0x26BE) or
            (>= 0x26C4 and <= 0x26C5) or
            0x26CE or 0x26D4 or 0x26EA or
            (>= 0x26F2 and <= 0x26F3) or
            0x26F5 or 0x26FA or 0x26FD or
            0x2705 or
            (>= 0x270A and <= 0x270B) or
            0x2728 or 0x274C or 0x274E or
            (>= 0x2753 and <= 0x2755) or
            0x2757 or
            (>= 0x2795 and <= 0x2797) or
            0x27B0 or 0x27BF or
            (>= 0x2B1B and <= 0x2B1C) or
            0x2B50 or 0x2B55 or
            (>= 0x2E80 and <= 0x303E) or
            (>= 0x3040 and <= 0xA4CF) or
            (>= 0xAC00 and <= 0xD7A3) or
            (>= 0xF900 and <= 0xFAFF) or
            (>= 0xFE10 and <= 0xFE19) or
            (>= 0xFE30 and <= 0xFE6F) or
            (>= 0xFF00 and <= 0xFF60) or
            (>= 0xFFE0 and <= 0xFFE6) or
            0x1F004 or 0x1F0CF or 0x1F18E or
            (>= 0x1F191 and <= 0x1F19A) or
            (>= 0x1F200 and <= 0x1F2FF) or
            (>= 0x1F300 and <= 0x1FAFF) or
            (>= 0x20000 and <= 0x2FFFD) or
            (>= 0x30000 and <= 0x3FFFD);
    }

    public static bool IsBoxOrBlockGlyph(uint codepoint)
        => codepoint is (>= 0x2500 and <= 0x259F) or (>= 0xE0B0 and <= 0xE0B4);

    public static bool IsWordChar(uint codepoint)
    {
        if (codepoint == 0) return false;
        if (codepoint <= 0x7F)
        {
            char c = (char)codepoint;
            return char.IsLetterOrDigit(c) || c is '_' or '-' or '.' or '/';
        }

        return true;
    }
}
