using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Cadence options for <see cref="DesignToCodeWordPacer"/> (1:1 port of <c>TKCode.Arc.Primitives.WordPacerOptions</c>).</summary>
internal sealed record DesignToCodeWordPacerOptions
{
    public static DesignToCodeWordPacerOptions Default { get; } = new();

    public TimeSpan MinInterval { get; init; } = TimeSpan.FromMilliseconds(34);
    public double WordsPerSecond { get; init; } = 95.0;
    public int MaxWordsPerBatch { get; init; } = 8;
    public TimeSpan CatchUpWindow { get; init; } = TimeSpan.FromSeconds(1);
    public TimeSpan CompletionDrain { get; init; } = TimeSpan.FromMilliseconds(600);
}

/// <summary>
/// Arc's measured word-level streaming cadence (1:1 port of official <c>TKCode.Arc.Primitives.WordPacer</c>):
/// streamed text of any chunk size goes in with <see cref="Push"/>, and every frame <see cref="Tick"/> hands out
/// whole words on a 34 ms clock at ~95 words/s (up to 8 words per batch at reading speed), catching up backlogs
/// within 1 s and draining remaining words within 600 ms after <see cref="Complete"/>.
/// A tick that releases nothing allocates nothing.
/// </summary>
internal sealed class DesignToCodeWordPacer
{
    private readonly DesignToCodeWordPacerOptions _options;
    private char[] _chars = [];
    private int _start;
    private int _end;
    private readonly List<int> _ends = new();
    private int _endHead;
    private int _wordStart;
    private int _cursor;
    private ScanPhase _phase;
    private bool _completed;
    private bool _hasReleased;
    private TimeSpan _lastRelease;
    private double _carry;
    private double _catchUpRate;
    private double _drainRate;

    public DesignToCodeWordPacer(DesignToCodeWordPacerOptions? options = null)
    {
        _options = options ?? DesignToCodeWordPacerOptions.Default;
    }

    public int PendingWords => _ends.Count - _endHead;
    public bool HasPending => _end > _start;
    public bool IsCompleted => _completed;
    public bool IsFinished => _completed && _end == _start;

    public void Push(string text)
    {
        if (string.IsNullOrEmpty(text) || _completed)
        {
            return;
        }
        Append(text);
        Scan();
    }

    public void Complete()
    {
        if (_completed)
        {
            return;
        }
        _completed = true;
        if (_end > _wordStart)
        {
            _ends.Add(_end);
            _wordStart = _end;
            _cursor = _end;
            _phase = ScanPhase.Lead;
        }
    }

    /// <summary>Returns the number of characters released in this batch, or 0 if no batch is ready (0 allocations!).</summary>
    public int TickLength(TimeSpan now)
    {
        int backlog = PendingWords;
        if (backlog == 0)
        {
            return 0;
        }
        TimeSpan elapsed = _options.MinInterval;
        if (_hasReleased)
        {
            elapsed = now - _lastRelease;
            if (elapsed < _options.MinInterval)
            {
                return 0;
            }
        }
        int count = BatchSize(backlog, elapsed.TotalSeconds);
        _hasReleased = true;
        _lastRelease = now;
        int length = ReleaseLength(count);
        if (PendingWords == 0)
        {
            _catchUpRate = 0;
        }
        return length;
    }

    /// <summary>Returns the next batch string, or null if not ready.</summary>
    public string? Tick(TimeSpan now)
    {
        int backlog = PendingWords;
        if (backlog == 0)
        {
            return null;
        }
        TimeSpan elapsed = _options.MinInterval;
        if (_hasReleased)
        {
            elapsed = now - _lastRelease;
            if (elapsed < _options.MinInterval)
            {
                return null;
            }
        }
        int count = BatchSize(backlog, elapsed.TotalSeconds);
        _hasReleased = true;
        _lastRelease = now;
        string text = ReleaseString(count);
        if (PendingWords == 0)
        {
            _catchUpRate = 0;
        }
        return text;
    }

    public void Reset()
    {
        _start = 0;
        _end = 0;
        _ends.Clear();
        _endHead = 0;
        _wordStart = 0;
        _cursor = 0;
        _phase = ScanPhase.Lead;
        _completed = false;
        _hasReleased = false;
        _lastRelease = default;
        _carry = 0;
        _catchUpRate = 0;
        _drainRate = 0;
    }

    private int BatchSize(int backlog, double elapsed)
    {
        double speed = _options.WordsPerSecond;
        double window = _options.CatchUpWindow.TotalSeconds;
        if (backlog > speed * window)
        {
            _catchUpRate = Math.Max(_catchUpRate, backlog / window);
        }
        if (_completed)
        {
            _drainRate = Math.Max(_drainRate, backlog / _options.CompletionDrain.TotalSeconds);
        }
        double rate = Math.Max(speed, Math.Max(_catchUpRate, _drainRate));
        double exact = _carry + elapsed * rate;
        double whole = Math.Floor(exact + 1e-9);
        _carry = Math.Clamp(exact - whole, 0, 0.999999);
        int words = whole >= backlog ? backlog : (int)whole;
        return rate > speed
            ? Math.Clamp(words, 1, backlog)
            : Math.Clamp(words, 1, Math.Min(_options.MaxWordsPerBatch, backlog));
    }

    private int ReleaseLength(int count)
    {
        _endHead += count;
        int end = _ends[_endHead - 1];
        int len = end - _start;
        _start = end;
        if (_start == _end)
        {
            Rebase();
        }
        return len;
    }

    private string ReleaseString(int count)
    {
        _endHead += count;
        int end = _ends[_endHead - 1];
        string text = new string(_chars, _start, end - _start);
        _start = end;
        if (_start == _end)
        {
            Rebase();
        }
        return text;
    }

    private void Append(string text)
    {
        if (_end + text.Length > _chars.Length)
        {
            int live = _end - _start;
            var target = _chars;
            if (live + text.Length > _chars.Length)
            {
                target = new char[Math.Max(Math.Max(_chars.Length * 2, 256), live + text.Length)];
            }
            if (live > 0)
            {
                Array.Copy(_chars, _start, target, 0, live);
            }
            _chars = target;
            Rebase();
        }
        text.CopyTo(0, _chars, _end, text.Length);
        _end += text.Length;
    }

    private void Rebase()
    {
        int offset = _start;
        if (_endHead > 0)
        {
            _ends.RemoveRange(0, _endHead);
            _endHead = 0;
        }
        if (offset == 0)
        {
            return;
        }
        for (int i = 0; i < _ends.Count; i++)
        {
            _ends[i] -= offset;
        }
        _start = 0;
        _end -= offset;
        _wordStart -= offset;
        _cursor -= offset;
    }

    private void Scan()
    {
        var span = _chars.AsSpan(0, _end);
        while (true)
        {
            if (_phase == ScanPhase.Lead)
            {
                SkipSpace(span);
                if (_cursor >= _end)
                {
                    return;
                }
                int length = ElementLength(span[_cursor..]);
                if (Classify(span.Slice(_cursor, length)) == ElementKind.Cjk)
                {
                    if (_cursor + length >= _end)
                    {
                        return;
                    }
                    _cursor += length;
                    _phase = ScanPhase.Trail;
                }
                else
                {
                    _phase = ScanPhase.Word;
                }
            }
            if (_phase == ScanPhase.Word)
            {
                while (_cursor < _end)
                {
                    int length = ElementLength(span[_cursor..]);
                    if (Classify(span.Slice(_cursor, length)) != ElementKind.Word)
                    {
                        break;
                    }
                    _cursor += length;
                }
                if (_cursor >= _end)
                {
                    return;
                }
                _phase = ScanPhase.Trail;
            }
            SkipSpace(span);
            _ends.Add(_cursor);
            _wordStart = _cursor;
            _phase = ScanPhase.Lead;
            if (_cursor >= _end)
            {
                return;
            }
        }
    }

    private void SkipSpace(ReadOnlySpan<char> span)
    {
        while (_cursor < _end)
        {
            int length = ElementLength(span[_cursor..]);
            if (Classify(span.Slice(_cursor, length)) != ElementKind.Space)
            {
                return;
            }
            _cursor += length;
        }
    }

    private static int ElementLength(ReadOnlySpan<char> span)
    {
        if (span.IsEmpty) return 0;
        int len = StringInfo.GetNextTextElementLength(span);
        return len > 0 ? len : 1;
    }

    private static ElementKind Classify(ReadOnlySpan<char> element)
    {
        if (element.IsEmpty) return ElementKind.Space;
        char first = element[0];
        if (char.IsWhiteSpace(first))
        {
            return ElementKind.Space;
        }
        int cp = char.IsHighSurrogate(first) && element.Length >= 2 && char.IsLowSurrogate(element[1])
            ? char.ConvertToUtf32(first, element[1])
            : first;
        if (IsCjk(cp))
        {
            return ElementKind.Cjk;
        }
        return ElementKind.Word;
    }

    private static bool IsCjk(int cp) =>
        (cp >= 0x3040 && cp <= 0x30FF)       // Hiragana & Katakana
        || (cp >= 0x3400 && cp <= 0x4DBF)    // CJK Extension A
        || (cp >= 0x4E00 && cp <= 0x9FFF)    // CJK Unified Ideographs
        || (cp >= 0xAC00 && cp <= 0xD7AF)    // Hangul Syllables
        || (cp >= 0xF900 && cp <= 0xFAFF)    // CJK Compatibility Ideographs
        || (cp >= 0x20000 && cp <= 0x2FA1F); // CJK Extensions B..F

    private enum ScanPhase : byte { Lead, Word, Trail }
    private enum ElementKind : byte { Space, Word, Cjk }
}
