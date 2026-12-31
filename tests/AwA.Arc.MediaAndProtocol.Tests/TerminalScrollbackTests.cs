using System.Globalization;
using System.Text;
using AwA.Arc.Terminal;

namespace AwA.Arc.MediaAndProtocol.Tests;

/// <summary>A full scrollback reuses the rows it drops: neither the rows that stay nor frames handed out earlier may notice.</summary>
public sealed class TerminalScrollbackTests
{
    private const int Columns = 40;
    private const int Rows = 8;

    [Theory]
    [InlineData(0)]
    [InlineData(20)]
    public void WidthRoundTrip_PreservesActiveAndHistoricalRows(int extraLines)
    {
        using var vt = new ManagedVtBackend(40, 6, 1000);
        var line = new string('A', 30) + "END";
        vt.Feed(line + "\r\n" + string.Concat(Enumerable.Repeat("x\r\n", extraLines)));
        vt.Resize(20, 6);
        vt.Scroll(ViewportScroll.Top);
        var narrow = vt.CaptureFrame();
        Assert.Equal(line, narrow.Rows[0].GetPlainText() + narrow.Rows[1].GetPlainText());
        Assert.True(narrow.Rows[0].Flags.HasFlag(RowFlags.SoftWrapped));
        Assert.True(narrow.Rows[1].Flags.HasFlag(RowFlags.WrapContinuation));
        vt.Resize(40, 6);
        var restored = vt.CaptureFrame();
        Assert.Equal(line, restored.Rows[0].GetPlainText());
        Assert.Equal(extraLines == 0 ? "" : "x", restored.Rows[1].GetPlainText());
    }

    [Fact]
    public void Widen_JoinsOnlySoftWrapsAndPreservesCursor()
    {
        using var vt = new ManagedVtBackend(20, 6, 100);
        var line = new string('A', 30) + "END";
        vt.Feed("first\r\n" + line);
        vt.Resize(40, 6);
        var frame = vt.CaptureFrame();
        Assert.Equal("first", frame.Rows[0].GetPlainText());
        Assert.Equal(line, frame.Rows[1].GetPlainText());
        Assert.Equal(1, frame.Cursor.Row);
        Assert.Equal(line.Length, frame.Cursor.Column);
        vt.Feed("!");
        Assert.Equal(line + "!", vt.CaptureFrame().Rows[1].GetPlainText());
    }

    [Fact]
    public void Reflow_KeepsWideGlyphsGraphemesAndLinksTogether()
    {
        using var vt = new ManagedVtBackend(16, 6, 100);
        vt.Feed("abc\x1b[31m\x1b]8;;https://example.org\u0007中e\u0301\x1b]8;;\u0007\x1b[0m!");
        vt.Resize(4, 6);
        var narrow = vt.CaptureFrame();
        Assert.Equal("abc", narrow.Rows[0].GetPlainText());
        Assert.Equal("中e\u0301!", narrow.Rows[1].GetPlainText());
        Assert.Equal(CellWidth.SpacerTail, TCell.Width(narrow.Rows[1].Cells[1]));
        Assert.True(TCell.Hyperlink(narrow.Rows[1].Cells[0]));
        vt.Resize(16, 6);
        var restored = vt.CaptureFrame();
        Assert.Equal("abc中e\u0301!", restored.Rows[0].GetPlainText());
        Assert.Equal(7, restored.Cursor.Column);
        var style = restored.Rows[0].Styles[TCell.StyleIndex(restored.Rows[0].Cells[3])];
        Assert.Equal(TerminalColor.Palette(1), style.Foreground);
        Assert.Equal("https://example.org", restored.Links[style.HyperlinkId - 1]);
    }

    [Fact]
    public void Reflow_RespectsHistoryCapAndKeepsRightMarginPending()
    {
        using var vt = new ManagedVtBackend(12, 2, 2);
        vt.Feed("abcdefghijkl\r\nmnopqrstuvwx");
        vt.Resize(4, 2);
        Assert.Equal(4, vt.CaptureFrame().Scrollbar.TotalRows);
        vt.Feed("y");
        Assert.Equal("y", vt.CaptureFrame().Rows[1].GetPlainText());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(97)]
    public void FullScrollback_KeepsTheSameRowsAsAnUnlimitedOne(int limit)
    {
        var random = new Random(limit);
        using var limited = new ManagedVtBackend(Columns, Rows, limit);
        using var unlimited = new ManagedVtBackend(Columns, Rows, 100_000);

        for (var step = 0; step < 60; step++)
        {
            var output = RandomOutput(random);
            limited.Feed(output);
            unlimited.Feed(output);

            var kept = AllRows(limited);
            var expected = AllRows(unlimited);
            Assert.True(kept.Count <= limit + Rows);
            Assert.Equal(expected.Skip(expected.Count - kept.Count), kept);
        }
    }

    [Fact]
    public void EarlierFrame_IsNotChangedByRowsThatAreReused()
    {
        using var vt = new ManagedVtBackend(Columns, Rows, 10);
        for (var i = 0; i < 40; i++) vt.Feed($"\x1b[3{i % 8}mold {i} e\u0301\x1b[0m\r\n");
        var frame = vt.CaptureFrame();
        var before = frame.Rows.Select(Describe).ToArray();

        for (var i = 0; i < 200; i++) vt.Feed($"new {i}\r\n");

        Assert.Equal(before, frame.Rows.Select(Describe));
    }

    [Fact]
    public void ReusedRows_GetIdsOfTheirOwn()
    {
        using var vt = new ManagedVtBackend(Columns, Rows, 5);
        for (var i = 0; i < Rows; i++) vt.Feed("\r\n"); // from here on every line scrolls
        var seen = new HashSet<ulong>();
        for (var i = 0; i < 100; i++)
        {
            vt.Feed($"line {i}\r\n");
            seen.Add(vt.CaptureFrame().Rows[^2].RowId);
        }

        Assert.Equal(100, seen.Count);
    }

    private static string RandomOutput(Random random)
    {
        var sb = new StringBuilder();
        for (var n = random.Next(1, 30); n > 0; n--)
        {
            switch (random.Next(12))
            {
                case 0: sb.Append("宽字符 e\u0301 👍🏽\r\n"); break;
                case 1: sb.Append(CultureInfo.InvariantCulture, $"\x1b[2;{random.Next(4, Rows)}r\x1b[{random.Next(1, Rows + 1)};1H\r\n\n\x1b[r\x1b[{Rows};1H"); break;
                case 2: sb.Append(CultureInfo.InvariantCulture, $"\x1b[{random.Next(1, 4)}S"); break;
                case 3: sb.Append(CultureInfo.InvariantCulture, $"\x1b[H\x1b[{random.Next(1, 3)}L\x1b[{Rows};1H"); break;
                case 4: sb.Append("\x1b[?1049h full screen\r\n\n\n\n\n\n\n\n\n\n\x1b[?1049l"); break;
                case 5: sb.Append('w', random.Next(30, 130)).Append("\r\n"); break;
                default:
                    for (var s = random.Next(0, 7); s > 0; s--) sb.Append(CultureInfo.InvariantCulture, $"\x1b[38;5;{random.Next(256)}m{s}");
                    sb.Append(CultureInfo.InvariantCulture, $"\x1b[0m line {random.Next(10_000)}\r\n");
                    break;
            }
        }

        return sb.ToString();
    }

    private static List<string> AllRows(ManagedVtBackend vt)
    {
        vt.Scroll(ViewportScroll.Top);
        var frame = vt.CaptureFrame();
        var total = frame.Scrollbar.TotalRows;
        var rows = new List<string>();
        for (long top = 0; top < total; top += Rows)
        {
            vt.Scroll(ViewportScroll.ToRow(top));
            frame = vt.CaptureFrame();
            foreach (var (row, i) in frame.Rows.Select((r, i) => (r, i)))
            {
                if (frame.Scrollbar.Offset + i == rows.Count) rows.Add(Describe(row));
            }
        }

        vt.Scroll(ViewportScroll.Bottom);
        return rows;
    }

    private static string Describe(RowSnapshot row) => $"{row.ContentHash:x} {row.Flags} {row.GetPlainText()}";
}
