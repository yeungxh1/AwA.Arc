using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Video;

public enum VideoTextTrackKind
{
    Captions,
    Subtitles,
    Chapters,
    Descriptions,
}

public enum VideoCueAlign
{
    Start,
    Center,
    End,
    Left,
    Right,
}

public sealed record VideoCueRun(string Text, bool IsBold = false, bool IsItalic = false, bool IsUnderline = false, string? Voice = null);

public sealed record VideoCue
{
    public string? Id { get; init; }
    public required TimeSpan Start { get; init; }
    public required TimeSpan End { get; init; }
    public required string Text { get; init; }
    public IReadOnlyList<VideoCueRun> Runs { get; init; } = [];
    public double? Line { get; init; }
    public bool LineIsPercent { get; init; }
    public double? Position { get; init; }
    public double Size { get; init; } = 100;
    public VideoCueAlign Align { get; init; } = VideoCueAlign.Center;

    public bool IsActiveAt(TimeSpan time) => time >= Start && time < End;
}

/// <summary>A captions, subtitles, chapters, or descriptions track for <see cref="VideoPlayer"/>.</summary>
public sealed class VideoTextTrack
{
    private string? _text;
    private IReadOnlyList<VideoCue> _cues = [];
    private IReadOnlyList<string> _warnings = [];

    public VideoTextTrack() { }

    internal VideoTextTrack(int embeddedIndex)
    {
        IsEmbedded = true;
        EmbeddedIndex = embeddedIndex;
    }

    public bool IsEmbedded { get; }
    internal int EmbeddedIndex { get; } = -1;

    public VideoTextTrackKind Kind { get; set; } = VideoTextTrackKind.Captions;
    public string? Language { get; set; }
    public string? Label { get; set; }
    public Uri? Source { get; set; }
    public bool IsDefault { get; set; }

    public string? Text
    {
        get => _text;
        set
        {
            if (string.IsNullOrEmpty(value) && _cues.Count == 0 && _warnings.Count == 0)
            {
                _text = value;
                return;
            }
            if (!string.IsNullOrEmpty(value) && value == _text) return;
            var parsed = VideoCaptionParser.Parse(value ?? string.Empty);
            _text = value;
            _cues = parsed.Cues;
            _warnings = parsed.Warnings;
            CuesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public IReadOnlyList<VideoCue> Cues => _cues;
    public IReadOnlyList<string> Warnings => _warnings;

    public string DisplayLabel
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Label)) return Label;
            if (!string.IsNullOrWhiteSpace(Language))
            {
                try { return global::AwA.Arc.ArcCulture.Get(Language).NativeName; }
                catch (CultureNotFoundException) { return Language; }
            }
            return Kind.ToString();
        }
    }

    public event EventHandler? CuesChanged;

    public void SetCues(IReadOnlyList<VideoCue> cues)
    {
        _text = null;
        _cues = cues ?? [];
        _warnings = [];
        CuesChanged?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyList<VideoCue> GetActiveCues(TimeSpan position)
    {
        if (_cues.Count == 0) return [];
        var list = new List<VideoCue>(2);
        for (int i = 0; i < _cues.Count; i++)
        {
            if (_cues[i].IsActiveAt(position))
            {
                list.Add(_cues[i]);
            }
        }
        return list;
    }

    public async Task LoadFromFileAsync(string path, CancellationToken cancellationToken = default)
    {
        byte[] bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        string decoded = VideoCaptionParser.Decode(bytes);
        Text = decoded;
    }

    public static VideoTextTrack FromText(
        string text,
        VideoTextTrackKind kind = VideoTextTrackKind.Captions,
        string? label = null,
        string? language = null,
        bool isDefault = false)
    {
        return new VideoTextTrack
        {
            Kind = kind,
            Label = label,
            Language = language,
            IsDefault = isDefault,
            Text = text,
        };
    }
}
