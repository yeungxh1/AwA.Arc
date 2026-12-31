using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using AwAUI.Imaging;

namespace AwA.Arc.Terminal;

/// <summary>Decoded unpremultiplied RGBA8888 terminal image produced by Sixel or Kitty Graphics Protocol.</summary>
public readonly record struct DecodedTerminalImage(int Width, int Height, byte[] RgbaPixels);

/// <summary>
/// Pure-managed, NativeAOT-safe decoders for DEC Sixel (<c>DCS ... q ... ST</c>) and Kitty Graphics Protocol
/// (<c>APC G ... ST</c>) inline terminal images with strict dimension and memory guards.
/// </summary>
public static class TerminalGraphicsDecoder
{
    public const int MaxImageDimension = 4096;
    public const int MaxImagePixelBytes = 64 * 1024 * 1024;
    private const int MaxSixelRepeat = 65536;

    /// <summary>
    /// Decodes a DEC Sixel DCS payload (either full <c>P1;P2;P3q&lt;data&gt;</c> or bare data after <c>q</c>)
    /// into an unpremultiplied RGBA8888 bitmap buffer.
    /// </summary>
    public static bool TryDecodeSixel(ReadOnlySpan<char> dcsPayload, out DecodedTerminalImage image)
    {
        image = default;
        if (dcsPayload.IsEmpty) return false;

        int qIndex = dcsPayload.IndexOf('q');
        int p2 = 0;
        ReadOnlySpan<char> data;
        if (qIndex >= 0 && IsSixelHeader(dcsPayload[..qIndex]))
        {
            ParseSixelHeader(dcsPayload[..qIndex], out _, out p2, out _);
            data = dcsPayload[(qIndex + 1)..];
        }
        else
        {
            data = dcsPayload;
        }

        if (data.IsEmpty) return false;

        bool transparentBg = p2 == 1;
        int declaredW = 0;
        int declaredH = 0;

        // First pass: measure bounds only (no palette allocation or color math).
        int x = 0;
        int y = 0;
        int maxX = 0;
        int maxY = 0;

        int i = 0;
        while (i < data.Length)
        {
            char ch = data[i];
            if (ch == '#')
            {
                i++;
                _ = ReadInt(data, ref i, 0);
                if (i < data.Length && data[i] == ';')
                {
                    i++;
                    _ = ReadInt(data, ref i, 0);
                    _ = ReadOptionalSemicolonInt(data, ref i, 0);
                    _ = ReadOptionalSemicolonInt(data, ref i, 0);
                    _ = ReadOptionalSemicolonInt(data, ref i, 0);
                }
                continue;
            }

            if (ch == '"')
            {
                i++;
                _ = ReadInt(data, ref i, 1); // Pan
                _ = ReadOptionalSemicolonInt(data, ref i, 1); // Pad
                int ph = ReadOptionalSemicolonInt(data, ref i, 0);
                int pv = ReadOptionalSemicolonInt(data, ref i, 0);
                if (ph > 0) declaredW = Math.Clamp(ph, 1, MaxImageDimension);
                if (pv > 0) declaredH = Math.Clamp(pv, 1, MaxImageDimension);
                continue;
            }

            if (ch == '!')
            {
                i++;
                int repeat = Math.Clamp(ReadInt(data, ref i, 1), 1, MaxSixelRepeat);
                if (i < data.Length && data[i] is >= '?' and <= '~')
                {
                    int bits = data[i] - 63;
                    i++;
                    if (bits != 0)
                    {
                        int highest = HighestBit(bits);
                        if (x + repeat > maxX) maxX = Math.Min(MaxImageDimension, x + repeat);
                        if (y + highest + 1 > maxY) maxY = Math.Min(MaxImageDimension, y + highest + 1);
                    }
                    x = Math.Min(MaxImageDimension, x + repeat);
                }
                continue;
            }

            if (ch == '$')
            {
                x = 0;
                i++;
                continue;
            }

            if (ch == '-')
            {
                x = 0;
                y = Math.Min(MaxImageDimension, y + 6);
                i++;
                continue;
            }

            if (ch is >= '?' and <= '~')
            {
                int bits = ch - 63;
                if (bits != 0)
                {
                    int highest = HighestBit(bits);
                    if (x + 1 > maxX) maxX = Math.Min(MaxImageDimension, x + 1);
                    if (y + highest + 1 > maxY) maxY = Math.Min(MaxImageDimension, y + highest + 1);
                }
                x = Math.Min(MaxImageDimension, x + 1);
                i++;
                continue;
            }

            i++;
        }

        int width = Math.Clamp(Math.Max(maxX, declaredW), 0, MaxImageDimension);
        int height = Math.Clamp(Math.Max(maxY, declaredH), 0, MaxImageDimension);
        if (width <= 0 || height <= 0) return false;
        long totalBytes = (long)width * height * 4L;
        if (totalBytes > MaxImagePixelBytes) return false;

        var palette = CreateDefaultSixelPalette();
        int activeColor = 0;
        var pixels = new byte[totalBytes];
        if (!transparentBg)
        {
            var bg = palette[0];
            for (int p = 0; p < pixels.Length; p += 4)
            {
                pixels[p] = bg.R;
                pixels[p + 1] = bg.G;
                pixels[p + 2] = bg.B;
                pixels[p + 3] = 255;
            }
        }

        // Second pass: rasterize pixels
        x = 0;
        y = 0;
        i = 0;
        while (i < data.Length)
        {
            char ch = data[i];
            if (ch == '#')
            {
                i++;
                int reg = Math.Clamp(ReadInt(data, ref i, 0), 0, palette.Length - 1);
                if (i < data.Length && data[i] == ';')
                {
                    i++;
                    int model = ReadInt(data, ref i, 0);
                    int c1 = ReadOptionalSemicolonInt(data, ref i, 0);
                    int c2 = ReadOptionalSemicolonInt(data, ref i, 0);
                    int c3 = ReadOptionalSemicolonInt(data, ref i, 0);
                    if (model == 2)
                    {
                        palette[reg] = new TerminalRgb(ScalePercent(c1), ScalePercent(c2), ScalePercent(c3));
                    }
                    else if (model == 1)
                    {
                        palette[reg] = HlsToRgb(c1, c2, c3);
                    }
                }
                activeColor = reg;
                continue;
            }

            if (ch == '"')
            {
                i++;
                _ = ReadInt(data, ref i, 1);
                _ = ReadOptionalSemicolonInt(data, ref i, 1);
                _ = ReadOptionalSemicolonInt(data, ref i, 0);
                _ = ReadOptionalSemicolonInt(data, ref i, 0);
                continue;
            }

            if (ch == '!')
            {
                i++;
                int repeat = Math.Clamp(ReadInt(data, ref i, 1), 1, MaxSixelRepeat);
                if (i < data.Length && data[i] is >= '?' and <= '~')
                {
                    int bits = data[i] - 63;
                    i++;
                    if (bits != 0)
                    {
                        PlotSixelRun(pixels, width, height, x, y, repeat, bits, palette[activeColor]);
                    }
                    x = Math.Min(MaxImageDimension, x + repeat);
                }
                continue;
            }

            if (ch == '$')
            {
                x = 0;
                i++;
                continue;
            }

            if (ch == '-')
            {
                x = 0;
                y = Math.Min(MaxImageDimension, y + 6);
                i++;
                continue;
            }

            if (ch is >= '?' and <= '~')
            {
                int bits = ch - 63;
                if (bits != 0)
                {
                    PlotSixelRun(pixels, width, height, x, y, 1, bits, palette[activeColor]);
                }
                x = Math.Min(MaxImageDimension, x + 1);
                i++;
                continue;
            }

            i++;
        }

        image = new DecodedTerminalImage(width, height, pixels);
        return true;
    }

    private static void PlotSixelRun(byte[] pixels, int width, int height, int startX, int startY, int repeat, int bits, TerminalRgb color)
    {
        int endX = Math.Min(width, startX + repeat);
        if (startX >= endX) return;
        for (int b = 0; b < 6; b++)
        {
            if (((bits >> b) & 1) == 0) continue;
            int py = startY + b;
            if ((uint)py >= (uint)height) continue;
            int rowOffset = py * width * 4;
            for (int px = startX; px < endX; px++)
            {
                int idx = rowOffset + px * 4;
                pixels[idx] = color.R;
                pixels[idx + 1] = color.G;
                pixels[idx + 2] = color.B;
                pixels[idx + 3] = 255;
            }
        }
    }

    private static bool IsSixelHeader(ReadOnlySpan<char> header)
    {
        for (int i = 0; i < header.Length; i++)
        {
            char c = header[i];
            if (!((c is >= '0' and <= '9') || c == ';')) return false;
        }
        return true;
    }

    private static void ParseSixelHeader(ReadOnlySpan<char> header, out int p1, out int p2, out int p3)
    {
        int idx = 0;
        p1 = ReadInt(header, ref idx, 0);
        p2 = ReadOptionalSemicolonInt(header, ref idx, 0);
        p3 = ReadOptionalSemicolonInt(header, ref idx, 0);
    }

    private static int ReadInt(ReadOnlySpan<char> span, ref int idx, int fallback)
    {
        int start = idx;
        int val = 0;
        while (idx < span.Length && span[idx] is >= '0' and <= '9')
        {
            if (val < 1_000_000) val = val * 10 + (span[idx] - '0');
            idx++;
        }
        return idx > start ? val : fallback;
    }

    private static int ReadOptionalSemicolonInt(ReadOnlySpan<char> span, ref int idx, int fallback)
    {
        if (idx < span.Length && span[idx] == ';')
        {
            idx++;
            return ReadInt(span, ref idx, fallback);
        }
        return fallback;
    }

    private static int HighestBit(int bits)
    {
        for (int b = 5; b >= 0; b--)
        {
            if (((bits >> b) & 1) != 0) return b;
        }
        return 0;
    }

    private static byte ScalePercent(int pct)
        => (byte)Math.Clamp((int)Math.Round(Math.Clamp(pct, 0, 100) * 2.55), 0, 255);

    private static TerminalRgb HlsToRgb(int hDeg, int lPct, int sPct)
    {
        // VT340 HLS: H=0 is blue, H=120 is red, H=240 is green -> shift -120 deg to standard HSL.
        double h = (((hDeg - 120) % 360) + 360) % 360 / 360.0;
        double l = Math.Clamp(lPct, 0, 100) / 100.0;
        double s = Math.Clamp(sPct, 0, 100) / 100.0;
        if (s <= 1e-6)
        {
            byte g = (byte)Math.Clamp((int)Math.Round(l * 255.0), 0, 255);
            return new TerminalRgb(g, g, g);
        }

        double q = l < 0.5 ? l * (1.0 + s) : l + s - l * s;
        double p = 2.0 * l - q;
        return new TerminalRgb(
            (byte)Math.Clamp((int)Math.Round(HueToChannel(p, q, h + 1.0 / 3.0) * 255.0), 0, 255),
            (byte)Math.Clamp((int)Math.Round(HueToChannel(p, q, h) * 255.0), 0, 255),
            (byte)Math.Clamp((int)Math.Round(HueToChannel(p, q, h - 1.0 / 3.0) * 255.0), 0, 255));
    }

    private static double HueToChannel(double p, double q, double t)
    {
        if (t < 0.0) t += 1.0;
        if (t > 1.0) t -= 1.0;
        if (t < 1.0 / 6.0) return p + (q - p) * 6.0 * t;
        if (t < 0.5) return q;
        if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6.0;
        return p;
    }

    private static TerminalRgb[] CreateDefaultSixelPalette()
    {
        var base256 = TerminalPalette.CreateDefault256();
        // VT340 standard 16 registers
        base256[0] = new(0, 0, 0);
        base256[1] = new(51, 51, 204);
        base256[2] = new(204, 33, 33);
        base256[3] = new(51, 204, 51);
        base256[4] = new(204, 51, 204);
        base256[5] = new(51, 204, 204);
        base256[6] = new(204, 204, 51);
        base256[7] = new(135, 135, 135);
        base256[8] = new(66, 66, 66);
        base256[9] = new(84, 84, 153);
        base256[10] = new(153, 66, 66);
        base256[11] = new(84, 153, 84);
        base256[12] = new(153, 84, 153);
        base256[13] = new(84, 153, 153);
        base256[14] = new(153, 153, 84);
        base256[15] = new(204, 204, 204);
        return base256;
    }
}

/// <summary>
/// Per-screen Kitty Graphics Protocol and Sixel image store with bounded memory, chunked transfer assembly,
/// placement tracking, scrollback trimming, and viewport projection.
/// </summary>
internal sealed class KittyGraphicsState
{
    private const int MaxStoredImages = 64;
    private const int MaxPlacements = 256;
    private const int MaxChunkPayloadBytes = 16 * 1024 * 1024;

    private sealed class StoredImage
    {
        public uint Id;
        public int Revision;
        public int Width;
        public int Height;
        public byte[] RgbaPixels = [];
    }

    private sealed class ActivePlacement
    {
        public uint ImageId;
        public uint PlacementId;
        public long AbsRow;
        public int Column;
        public int Columns;
        public int Rows;
        public int ZIndex;
        public int EstimatedRows;
    }

    private sealed class PendingChunkTransfer
    {
        public char Action;
        public int Format;
        public char Medium;
        public char Compression;
        public int PixelWidth;
        public int PixelHeight;
        public uint ImageId;
        public uint PlacementId;
        public int Columns;
        public int Rows;
        public int ZIndex;
        public int Quiet;
        public bool SuppressCursorMove;
        public readonly MemoryStream Buffer = new();
    }

    private readonly Dictionary<uint, StoredImage> _images = new();
    private readonly LinkedList<uint> _imageOrder = new();
    private readonly List<ActivePlacement> _placements = new();
    private PendingChunkTransfer? _pendingChunk;
    private uint _nextAutoImageId = 0x8000_0001u;

    public void Reset()
    {
        _images.Clear();
        _imageOrder.Clear();
        _placements.Clear();
        _pendingChunk?.Buffer.Dispose();
        _pendingChunk = null;
    }

    public void AddSixelImage(
        DecodedTerminalImage decoded,
        int cursorRowAbs,
        int cursorCol,
        int cellWidthPx,
        int cellHeightPx,
        out int advanceRows)
    {
        uint id = _nextAutoImageId++;
        StoreImage(id, decoded.Width, decoded.Height, decoded.RgbaPixels);
        int estRows = Math.Max(1, (int)Math.Ceiling((double)decoded.Height / Math.Max(1, cellHeightPx)));
        int estCols = Math.Max(1, (int)Math.Ceiling((double)decoded.Width / Math.Max(1, cellWidthPx)));
        AddPlacement(new ActivePlacement
        {
            ImageId = id,
            PlacementId = 0,
            AbsRow = cursorRowAbs,
            Column = cursorCol,
            Columns = 0,
            Rows = 0,
            ZIndex = 0,
            EstimatedRows = Math.Max(1, estRows),
        });
        _ = estCols;
        advanceRows = estRows;
    }

    public byte[]? ProcessApcPayload(
        string apcPayload,
        int cursorRowAbs,
        int cursorCol,
        int cellWidthPx,
        int cellHeightPx,
        out bool mutated,
        out int advanceRows)
    {
        mutated = false;
        advanceRows = 0;
        if (string.IsNullOrEmpty(apcPayload) || apcPayload[0] != 'G')
        {
            return null;
        }

        int semi = apcPayload.IndexOf(';', 1);
        ReadOnlySpan<char> control = semi >= 0 ? apcPayload.AsSpan(1, semi - 1) : apcPayload.AsSpan(1);
        ReadOnlySpan<char> payloadBase64 = semi >= 0 ? apcPayload.AsSpan(semi + 1) : ReadOnlySpan<char>.Empty;

        ParseControlData(
            control,
            out char action,
            out int format,
            out char medium,
            out char compression,
            out int pixelWidth,
            out int pixelHeight,
            out uint imageId,
            out uint placementId,
            out int cols,
            out int rows,
            out int zIndex,
            out int moreChunks,
            out int quiet,
            out bool noCursorMove,
            out char deleteTarget,
            out int xParam,
            out int yParam,
            out bool hasAction,
            out bool hasFormat);

        // Continuation of an active chunked transfer
        if (_pendingChunk is not null)
        {
            var chunk = _pendingChunk;
            if (!AppendBase64Chunk(chunk.Buffer, payloadBase64))
            {
                _pendingChunk.Buffer.Dispose();
                _pendingChunk = null;
                return BuildReply(chunk.ImageId, chunk.PlacementId, "EINVAL:invalid base64 or size exceeded", chunk.Quiet, isError: true);
            }

            if (moreChunks == 1)
            {
                return null;
            }

            _pendingChunk = null;
            byte[] fullPayload = chunk.Buffer.ToArray();
            chunk.Buffer.Dispose();
            return FinalizeTransmit(
                chunk.Action, chunk.Format, chunk.Medium, chunk.Compression,
                chunk.PixelWidth, chunk.PixelHeight, chunk.ImageId, chunk.PlacementId,
                chunk.Columns, chunk.Rows, chunk.ZIndex, chunk.Quiet, chunk.SuppressCursorMove,
                fullPayload, cursorRowAbs, cursorCol, cellHeightPx, out mutated, out advanceRows);
        }

        if (!hasAction)
        {
            action = 'T';
        }
        if (!hasFormat)
        {
            format = 32;
        }

        if (action == 'd')
        {
            mutated = ExecuteDelete(deleteTarget, imageId, placementId, cursorRowAbs, cursorCol, xParam, yParam);
            return null;
        }

        if (action == 'p')
        {
            if (imageId == 0 || !_images.TryGetValue(imageId, out var existing))
            {
                return BuildReply(imageId, placementId, "ENOENT:image not found", quiet, isError: true);
            }
            int estRows = rows > 0
                ? rows
                : Math.Max(1, (int)Math.Ceiling((double)existing.Height / Math.Max(1, cellHeightPx)));
            AddPlacement(new ActivePlacement
            {
                ImageId = imageId,
                PlacementId = placementId,
                AbsRow = cursorRowAbs,
                Column = cursorCol,
                Columns = cols,
                Rows = rows,
                ZIndex = zIndex,
                EstimatedRows = estRows,
            });
            mutated = true;
            advanceRows = noCursorMove ? 0 : estRows;
            return BuildReply(imageId, placementId, "OK", quiet, isError: false);
        }

        if (action is 't' or 'T' or 'q')
        {
            if (moreChunks == 1 && action != 'q')
            {
                var transfer = new PendingChunkTransfer
                {
                    Action = action,
                    Format = format,
                    Medium = medium,
                    Compression = compression,
                    PixelWidth = pixelWidth,
                    PixelHeight = pixelHeight,
                    ImageId = imageId,
                    PlacementId = placementId,
                    Columns = cols,
                    Rows = rows,
                    ZIndex = zIndex,
                    Quiet = quiet,
                    SuppressCursorMove = noCursorMove,
                };
                if (!AppendBase64Chunk(transfer.Buffer, payloadBase64))
                {
                    transfer.Buffer.Dispose();
                    return BuildReply(imageId, placementId, "EINVAL:invalid base64 or size exceeded", quiet, isError: true);
                }
                _pendingChunk = transfer;
                return null;
            }

            if (!TryDecodeBase64(payloadBase64, out byte[] rawPayload))
            {
                return BuildReply(imageId, placementId, "EINVAL:invalid base64", quiet, isError: true);
            }

            return FinalizeTransmit(
                action, format, medium, compression,
                pixelWidth, pixelHeight, imageId, placementId,
                cols, rows, zIndex, quiet, noCursorMove,
                rawPayload, cursorRowAbs, cursorCol, cellHeightPx, out mutated, out advanceRows);
        }

        return BuildReply(imageId, placementId, "ENOTSUP:unsupported action", quiet, isError: true);
    }

    public IReadOnlyList<TerminalImagePlacement> CaptureViewportPlacements(long viewportOffset, int viewportRows, int columns)
    {
        if (_placements.Count == 0) return [];
        List<TerminalImagePlacement>? visible = null;
        long viewportEnd = viewportOffset + viewportRows;
        for (int i = 0; i < _placements.Count; i++)
        {
            var p = _placements[i];
            if (!_images.TryGetValue(p.ImageId, out var img)) continue;
            long top = p.AbsRow;
            long bottom = top + Math.Max(1, p.EstimatedRows);
            if (bottom <= viewportOffset || top >= viewportEnd) continue;
            if (p.Column >= columns) continue;

            visible ??= new List<TerminalImagePlacement>(4);
            visible.Add(new TerminalImagePlacement
            {
                ImageId = img.Id,
                Revision = img.Revision,
                PlacementId = p.PlacementId,
                Row = (int)(top - viewportOffset),
                Column = p.Column,
                Columns = p.Columns,
                Rows = p.Rows,
                PixelWidth = img.Width,
                PixelHeight = img.Height,
                RgbaPixels = img.RgbaPixels,
                ZIndex = p.ZIndex,
            });
        }
        return visible is null ? [] : visible;
    }

    public IEnumerable<long> PlacementRows()
    {
        foreach (var placement in _placements) yield return placement.AbsRow;
    }

    public void RemapPlacements(Func<long, int, (long Row, int Col)> map)
    {
        foreach (var placement in _placements)
            (placement.AbsRow, placement.Column) = map(placement.AbsRow, placement.Column);
    }

    public void TrimScrollback(int removedTopRows)
    {
        if (removedTopRows <= 0 || _placements.Count == 0) return;
        for (int i = _placements.Count - 1; i >= 0; i--)
        {
            var p = _placements[i];
            p.AbsRow -= removedTopRows;
            if (p.AbsRow + Math.Max(1, p.EstimatedRows) <= 0)
            {
                _placements.RemoveAt(i);
            }
        }
    }

    private byte[]? FinalizeTransmit(
        char action,
        int format,
        char medium,
        char compression,
        int pixelWidth,
        int pixelHeight,
        uint imageId,
        uint placementId,
        int cols,
        int rows,
        int zIndex,
        int quiet,
        bool noCursorMove,
        byte[] rawPayload,
        int cursorRowAbs,
        int cursorCol,
        int cellHeightPx,
        out bool mutated,
        out int advanceRows)
    {
        mutated = false;
        advanceRows = 0;

        if (medium != 'd' && medium != '\0')
        {
            return BuildReply(imageId, placementId, "ENOTSUP:only direct transmission is supported", quiet, isError: true);
        }

        byte[] data = rawPayload;
        if (compression == 'z')
        {
            if (!TryDecompressZlib(rawPayload, out data))
            {
                return BuildReply(imageId, placementId, "EINVAL:zlib decompression failed", quiet, isError: true);
            }
        }

        if (!TryDecodeKittyPixels(format, pixelWidth, pixelHeight, data, out int w, out int h, out byte[] rgba))
        {
            return BuildReply(imageId, placementId, "EINVAL:invalid image payload or dimensions", quiet, isError: true);
        }

        if (action == 'q')
        {
            return BuildReply(imageId, placementId, "OK", quiet, isError: false);
        }

        uint resolvedId = imageId != 0 ? imageId : _nextAutoImageId++;
        StoreImage(resolvedId, w, h, rgba);
        mutated = true;

        if (action == 'T')
        {
            int estRows = rows > 0
                ? rows
                : Math.Max(1, (int)Math.Ceiling((double)h / Math.Max(1, cellHeightPx)));
            AddPlacement(new ActivePlacement
            {
                ImageId = resolvedId,
                PlacementId = placementId,
                AbsRow = cursorRowAbs,
                Column = cursorCol,
                Columns = cols,
                Rows = rows,
                ZIndex = zIndex,
                EstimatedRows = estRows,
            });
            advanceRows = noCursorMove ? 0 : estRows;
        }

        return BuildReply(resolvedId, placementId, "OK", quiet, isError: false);
    }

    private bool ExecuteDelete(char target, uint imageId, uint placementId, int cursorRowAbs, int cursorCol, int xParam, int yParam)
    {
        bool freeData = char.IsUpper(target);
        char kind = target == '\0' ? 'a' : char.ToLowerInvariant(target);
        bool changed = false;

        switch (kind)
        {
            case 'a':
                changed = _placements.Count > 0 || (freeData && _images.Count > 0);
                _placements.Clear();
                if (freeData)
                {
                    _images.Clear();
                    _imageOrder.Clear();
                }
                break;
            case 'i':
                for (int i = _placements.Count - 1; i >= 0; i--)
                {
                    var p = _placements[i];
                    if (p.ImageId == imageId && (placementId == 0 || p.PlacementId == placementId))
                    {
                        _placements.RemoveAt(i);
                        changed = true;
                    }
                }
                if (freeData && placementId == 0 && _images.Remove(imageId))
                {
                    _imageOrder.Remove(imageId);
                    changed = true;
                }
                break;
            case 'c':
                for (int i = _placements.Count - 1; i >= 0; i--)
                {
                    var p = _placements[i];
                    if (cursorRowAbs >= p.AbsRow && cursorRowAbs < p.AbsRow + Math.Max(1, p.EstimatedRows)
                        && cursorCol >= p.Column)
                    {
                        _placements.RemoveAt(i);
                        changed = true;
                    }
                }
                break;
            case 'p':
                int targetCol = Math.Max(0, xParam - 1);
                int targetRow = Math.Max(0, yParam - 1);
                for (int i = _placements.Count - 1; i >= 0; i--)
                {
                    var p = _placements[i];
                    if (p.AbsRow == targetRow && p.Column == targetCol)
                    {
                        _placements.RemoveAt(i);
                        changed = true;
                    }
                }
                break;
        }

        return changed;
    }

    private void StoreImage(uint id, int width, int height, byte[] rgba)
    {
        if (_images.TryGetValue(id, out var existing))
        {
            existing.Revision++;
            existing.Width = width;
            existing.Height = height;
            existing.RgbaPixels = rgba;
            _imageOrder.Remove(id);
            _imageOrder.AddLast(id);
            return;
        }

        while (_images.Count >= MaxStoredImages && _imageOrder.First is { } oldest)
        {
            uint evictId = oldest.Value;
            _imageOrder.RemoveFirst();
            _images.Remove(evictId);
            for (int i = _placements.Count - 1; i >= 0; i--)
            {
                if (_placements[i].ImageId == evictId) _placements.RemoveAt(i);
            }
        }

        _images[id] = new StoredImage
        {
            Id = id,
            Revision = 1,
            Width = width,
            Height = height,
            RgbaPixels = rgba,
        };
        _imageOrder.AddLast(id);
    }

    private void AddPlacement(ActivePlacement placement)
    {
        if (placement.PlacementId != 0)
        {
            for (int i = _placements.Count - 1; i >= 0; i--)
            {
                if (_placements[i].ImageId == placement.ImageId && _placements[i].PlacementId == placement.PlacementId)
                {
                    _placements.RemoveAt(i);
                }
            }
        }

        while (_placements.Count >= MaxPlacements)
        {
            _placements.RemoveAt(0);
        }
        _placements.Add(placement);
    }

    private static bool TryDecodeKittyPixels(
        int format,
        int pixelWidth,
        int pixelHeight,
        byte[] data,
        out int width,
        out int height,
        out byte[] rgba)
    {
        width = 0;
        height = 0;
        rgba = [];

        if (format == 100)
        {
            // PNG format: inspect IHDR dimensions before full decode to guard against decompression bombs.
            if (!TryReadPngDimensions(data, out int pngW, out int pngH))
            {
                return false;
            }
            if (pngW <= 0 || pngH <= 0
                || pngW > TerminalGraphicsDecoder.MaxImageDimension
                || pngH > TerminalGraphicsDecoder.MaxImageDimension
                || (long)pngW * pngH * 4L > TerminalGraphicsDecoder.MaxImagePixelBytes)
            {
                return false;
            }
            try
            {
                using var bmp = PngCodec.Decode(data);
                width = bmp.Width;
                height = bmp.Height;
                rgba = bmp.ToRgbaUnpremultiplied();
                return width > 0 && height > 0;
            }
            catch
            {
                return false;
            }
        }

        if (pixelWidth <= 0 || pixelHeight <= 0
            || pixelWidth > TerminalGraphicsDecoder.MaxImageDimension
            || pixelHeight > TerminalGraphicsDecoder.MaxImageDimension)
        {
            return false;
        }

        long pixelCount = (long)pixelWidth * pixelHeight;
        if (pixelCount * 4L > TerminalGraphicsDecoder.MaxImagePixelBytes)
        {
            return false;
        }

        if (format == 32)
        {
            long expected = pixelCount * 4L;
            if (data.Length < expected) return false;
            width = pixelWidth;
            height = pixelHeight;
            if (data.Length == expected)
            {
                rgba = data;
            }
            else
            {
                rgba = new byte[expected];
                Buffer.BlockCopy(data, 0, rgba, 0, (int)expected);
            }
            return true;
        }

        if (format == 24)
        {
            long expected = pixelCount * 3L;
            if (data.Length < expected) return false;
            width = pixelWidth;
            height = pixelHeight;
            rgba = new byte[pixelCount * 4L];
            int src = 0;
            int dst = 0;
            for (long p = 0; p < pixelCount; p++)
            {
                rgba[dst++] = data[src++];
                rgba[dst++] = data[src++];
                rgba[dst++] = data[src++];
                rgba[dst++] = 255;
            }
            return true;
        }

        return false;
    }

    private static bool TryReadPngDimensions(ReadOnlySpan<byte> data, out int width, out int height)
    {
        width = 0;
        height = 0;
        if (data.Length < 24) return false;
        if (data[0] != 0x89 || data[1] != 0x50 || data[2] != 0x4E || data[3] != 0x47
            || data[4] != 0x0D || data[5] != 0x0A || data[6] != 0x1A || data[7] != 0x0A)
        {
            return false;
        }
        if (data[12] != (byte)'I' || data[13] != (byte)'H' || data[14] != (byte)'D' || data[15] != (byte)'R')
        {
            return false;
        }
        width = BinaryPrimitives.ReadInt32BigEndian(data.Slice(16, 4));
        height = BinaryPrimitives.ReadInt32BigEndian(data.Slice(20, 4));
        return true;
    }

    private static bool TryDecompressZlib(byte[] compressed, out byte[] output)
    {
        output = [];
        try
        {
            using var input = new MemoryStream(compressed, writable: false);
            using var zlib = new ZLibStream(input, CompressionMode.Decompress);
            using var result = new MemoryStream();
            byte[] buf = new byte[8192];
            int read;
            while ((read = zlib.Read(buf, 0, buf.Length)) > 0)
            {
                if (result.Length + read > TerminalGraphicsDecoder.MaxImagePixelBytes)
                {
                    return false;
                }
                result.Write(buf, 0, read);
            }
            output = result.ToArray();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool AppendBase64Chunk(MemoryStream target, ReadOnlySpan<char> base64)
    {
        if (base64.IsEmpty) return true;
        if (!TryDecodeBase64(base64, out byte[] decoded)) return false;
        if (target.Length + decoded.Length > MaxChunkPayloadBytes) return false;
        target.Write(decoded, 0, decoded.Length);
        return true;
    }

    private static bool TryDecodeBase64(ReadOnlySpan<char> base64, out byte[] decoded)
    {
        decoded = [];
        if (base64.IsEmpty) return true;
        int maxBytes = (base64.Length / 4) * 3 + 3;
        if (maxBytes > MaxChunkPayloadBytes) return false;
        byte[] rented = ArrayPool<byte>.Shared.Rent(maxBytes);
        try
        {
            if (!Convert.TryFromBase64Chars(base64, rented, out int bytesWritten))
            {
                return false;
            }
            if (bytesWritten == 0)
            {
                return true;
            }
            decoded = new byte[bytesWritten];
            Buffer.BlockCopy(rented, 0, decoded, 0, bytesWritten);
            return true;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    private static byte[]? BuildReply(uint imageId, uint placementId, string message, int quiet, bool isError)
    {
        if (quiet >= 2) return null;
        if (quiet == 1 && !isError) return null;
        var sb = new StringBuilder(32);
        sb.Append("\x1b_G");
        bool hasKey = false;
        if (imageId != 0)
        {
            sb.Append("i=").Append(imageId.ToString(CultureInfo.InvariantCulture));
            hasKey = true;
        }
        if (placementId != 0)
        {
            if (hasKey) sb.Append(',');
            sb.Append("p=").Append(placementId.ToString(CultureInfo.InvariantCulture));
        }
        sb.Append(';').Append(message).Append("\x1b\\");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private static void ParseControlData(
        ReadOnlySpan<char> control,
        out char action,
        out int format,
        out char medium,
        out char compression,
        out int pixelWidth,
        out int pixelHeight,
        out uint imageId,
        out uint placementId,
        out int cols,
        out int rows,
        out int zIndex,
        out int moreChunks,
        out int quiet,
        out bool noCursorMove,
        out char deleteTarget,
        out int xParam,
        out int yParam,
        out bool hasAction,
        out bool hasFormat)
    {
        action = 'T';
        format = 32;
        medium = 'd';
        compression = '\0';
        pixelWidth = 0;
        pixelHeight = 0;
        imageId = 0;
        placementId = 0;
        cols = 0;
        rows = 0;
        zIndex = 0;
        moreChunks = 0;
        quiet = 0;
        noCursorMove = false;
        deleteTarget = 'a';
        xParam = 0;
        yParam = 0;
        hasAction = false;
        hasFormat = false;

        int start = 0;
        while (start < control.Length)
        {
            int comma = control[start..].IndexOf(',');
            ReadOnlySpan<char> pair = comma >= 0 ? control.Slice(start, comma) : control[start..];
            start = comma >= 0 ? start + comma + 1 : control.Length;

            int eq = pair.IndexOf('=');
            if (eq != 1 || pair.Length < 3) continue;
            char key = pair[0];
            ReadOnlySpan<char> val = pair[2..];

            switch (key)
            {
                case 'a': action = val[0]; hasAction = true; break;
                case 'f':
                    if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int fVal))
                    {
                        format = fVal;
                        hasFormat = true;
                    }
                    break;
                case 't': medium = val[0]; break;
                case 'o': compression = val[0]; break;
                case 's': int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out pixelWidth); break;
                case 'v': int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out pixelHeight); break;
                case 'i': uint.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out imageId); break;
                case 'p': uint.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out placementId); break;
                case 'c': int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out cols); break;
                case 'r': int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out rows); break;
                case 'z': int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out zIndex); break;
                case 'm': int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out moreChunks); break;
                case 'q': int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out quiet); break;
                case 'C': noCursorMove = val.Length > 0 && val[0] == '1'; break;
                case 'd': deleteTarget = val[0]; break;
                case 'x': int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out xParam); break;
                case 'y': int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out yParam); break;
            }
        }
    }
}
