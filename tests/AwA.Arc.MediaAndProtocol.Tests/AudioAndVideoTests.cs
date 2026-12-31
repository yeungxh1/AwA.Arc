using System.Buffers.Binary;
using System.Text;
using AwA.Arc.Audio;
using AwA.Arc.Video;
using AwAUI;

namespace AwA.Arc.MediaAndProtocol.Tests;

[Collection("MediaAndProtocolTheme")]
public sealed class AudioAndVideoTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ClearingCaptionText_ClearsCuesAndNotifiesOnce(string? empty)
    {
        var track = VideoTextTrack.FromText("WEBVTT\n\n00:00:01.000 --> 00:00:02.000\nhello\n");
        Assert.Single(track.Cues);
        int changes = 0;
        track.CuesChanged += (_, _) => changes++;
        track.Text = empty;
        track.Text = empty;
        Assert.Empty(track.Cues);
        Assert.Empty(track.Warnings);
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task LoadingEmptyCaptionFile_ReplacesPreviousCues()
    {
        var path = Path.GetTempFileName();
        try
        {
            var track = VideoTextTrack.FromText("WEBVTT\n\n00:00:01.000 --> 00:00:02.000\nhello\n");
            Assert.Single(track.Cues);
            await track.LoadFromFileAsync(path);
            Assert.Empty(track.Cues);
            Assert.Empty(track.Warnings);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void WavReaders_RejectIncompleteChunksAndNonPcmAudio()
    {
        static void Reject(byte[] data)
        {
            Assert.Null(WavFile.TryGetDuration(data));
            Assert.Null(WavFile.ComputePeaks(data));
        }
        var wav = WavFile.Encode(new float[4], 8000);
        Reject(wav[..^1]);
        foreach (uint size in new uint[] { 15, 100, int.MaxValue, 0x80000000u, uint.MaxValue })
        {
            BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(16), size);
            Reject(wav);
        }
        BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(16), 16);
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(20), 3);
        Reject(wav);
    }

    [Fact]
    public async Task WavFileAndSimulatedAudioPlayer_RoundTripDurationAndPlayback()
    {
        const int sampleRate = 16000;
        var samples = new float[sampleRate * 2]; // 2 seconds mono
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = MathF.Sin(2f * MathF.PI * 440f * i / sampleRate) * 0.5f;
        }

        byte[] wav = WavFile.Encode(samples, sampleRate, channels: 1);
        var duration = WavFile.TryGetDuration(wav);
        Assert.NotNull(duration);
        Assert.InRange(duration!.Value.TotalSeconds, 1.99, 2.01);

        using var player = ArcAudio.CreatePlayer();
        Assert.Equal(AudioPlaybackState.Idle, player.State);

        await player.LoadAsync(AudioSource.FromBytes(wav));
        Assert.Equal(AudioPlaybackState.Paused, player.State);
        Assert.InRange(player.Duration.TotalSeconds, 1.99, 2.01);

        player.Volume = 0.75;
        player.IsMuted = true;
        player.Seek(TimeSpan.FromSeconds(1.25));
        Assert.InRange(player.Position.TotalSeconds, 1.24, 1.26);

        player.Play();
        Assert.Equal(AudioPlaybackState.Playing, player.State);
        player.Pause();
        Assert.Equal(AudioPlaybackState.Paused, player.State);
    }

    [Fact]
    public void AudioPlayerControl_HeadlessRenderAndToggleControls()
    {
        byte[] wav = WavFile.Encode(new float[8000], 8000);
        using var host = new MediaProtocolHost(640f, 300f);
        var playerControl = new AudioPlayer
        {
            Source = AudioSource.FromBytes(wav),
            Title = "Demo Tone",
            Subtitle = "440 Hz PCM",
            Width = 460f,
        };
        host.Mount(playerControl);

        Assert.NotNull(host.FindBySlot("arc-audio-player"));
        var playBtn = host.FindBySlot("arc-audio-play");
        Assert.NotNull(playBtn);
        host.Click(playBtn!);
        Assert.Equal(AudioPlaybackState.Playing, playerControl.ActivePlayer.State);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.White) > 5000);
    }

    [Fact]
    public void VideoCaptionParserAndChapters_ParseWebVttSrtAndNavigate()
    {
        const string vtt = """
        WEBVTT

        00:00:01.000 --> 00:00:04.500 align:start
        <b>Hello</b> <i>World</i>

        00:00:05.000 --> 00:00:09.000
        <v Narrator>Second cue
        """;

        var vttResult = VideoCaptionParser.Parse(vtt);
        Assert.Equal(2, vttResult.Cues.Count);
        Assert.Equal("Hello World", vttResult.Cues[0].Text);
        Assert.Equal(VideoCueAlign.Start, vttResult.Cues[0].Align);
        Assert.Contains(vttResult.Cues[0].Runs, r => r.IsBold && r.Text == "Hello");
        Assert.Contains(vttResult.Cues[1].Runs, r => r.Voice == "Narrator");

        const string srt = """
        1
        00:00:00,000 --> 00:00:15,000
        Intro

        2
        00:00:15,000 --> 00:00:40,000
        Architecture

        3
        00:00:40,000 --> 00:01:00,000
        Summary
        """;

        var srtResult = VideoCaptionParser.Parse(srt);
        Assert.Equal(3, srtResult.Cues.Count);
        Assert.Equal("Architecture", VideoChapters.At(srtResult.Cues, TimeSpan.FromSeconds(20))?.Text);
        Assert.Equal(TimeSpan.FromSeconds(40), VideoChapters.NextStart(srtResult.Cues, TimeSpan.FromSeconds(20)));
        Assert.Equal(TimeSpan.FromSeconds(15), VideoChapters.PreviousStart(srtResult.Cues, TimeSpan.FromSeconds(20)));
        Assert.Equal(TimeSpan.FromSeconds(0), VideoChapters.PreviousStart(srtResult.Cues, TimeSpan.FromSeconds(15.5)));

        // UTF-8 BOM decoding
        byte[] bomBytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("WEBVTT\n\n00:00:00.000 --> 00:00:02.000\nOK")];
        Assert.Single(VideoCaptionParser.Parse(VideoCaptionParser.Decode(bomBytes)).Cues);
    }

    [Fact]
    public async Task VideoPlayerAndSurface_HeadlessSoftwareRenderWithCaptionsAndChapters()
    {
        var captionTrack = VideoTextTrack.FromText(
            "WEBVTT\n\n00:00:00.000 --> 00:00:10.000\n<b>Welcome</b> to AwA.Arc.Video",
            VideoTextTrackKind.Captions,
            label: "English",
            language: "en",
            isDefault: true);

        var chapterTrack = VideoTextTrack.FromText(
            "1\n00:00:00,000 --> 00:00:25,000\nOpening\n\n2\n00:00:25,000 --> 00:01:00,000\nDeep Dive",
            VideoTextTrackKind.Chapters,
            label: "Chapters");

        using var simPlayer = ArcVideo.CreatePlayer();
        await simPlayer.LoadAsync(VideoSource.FromBytes(new byte[] { 0, 1, 2, 3 }, "video/mp4", "demo.mp4"));
        simPlayer.Seek(TimeSpan.FromSeconds(5));

        var control = new VideoPlayer
        {
            Player = simPlayer,
            TextTracks = [captionTrack, chapterTrack],
            Width = 640f,
            Height = 360f,
        };

        using var host = new MediaProtocolHost(800f, 520f);
        host.Mount(control);

        Assert.NotNull(host.FindBySlot("arc-video-player"));
        Assert.NotNull(host.FindBySlot("arc-video-surface"));
        Assert.NotNull(host.FindBySlot("arc-video-captions"));
        Assert.Equal("Opening", control.CurrentChapter?.Text);

        control.NextChapter();
        host.Frame();
        Assert.Equal("Deep Dive", control.CurrentChapter?.Text);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.White) > 100000);
    }

    private static string ResolveVideoAssetPath(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "samples", "AwA.Arc.Gallery", "Assets", "Video", fileName);
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException($"Could not locate video asset {fileName}");
    }

    [Fact]
    public void WavFileComputePeaks_ExtractsEnvelopeFromPcmWave()
    {
        const int sr = 16000;
        var samples = new float[sr * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float env = i < sr ? 0.15f : 0.9f;
            samples[i] = env * MathF.Sin(2f * MathF.PI * 330f * i / sr);
        }
        byte[] wav = WavFile.Encode(samples, sr);
        float[]? peaks = WavFile.ComputePeaks(wav, 32);
        Assert.NotNull(peaks);
        Assert.Equal(32, peaks!.Length);
        Assert.True(peaks[24] > peaks[4] * 2f, $"Expected louder second half ({peaks[24]}) vs first half ({peaks[4]})");
    }

    [Fact]
    public void Issue75_IsSimulated_ReportsSimulatedVsRealBackends()
    {
        var prevAudio = ArcAudio.Backend;
        var prevVideo = ArcVideo.Backend;
        try
        {
            ArcAudio.Backend = SimulatedAudioBackend.Instance;
            ArcVideo.Backend = SimulatedVideoBackend.Instance;

            Assert.True(ArcAudio.IsSimulated);
            Assert.True(ArcVideo.IsSimulated);

            var audio = new AudioPlayer();
            var video = new VideoPlayer();
            Assert.True(audio.IsSimulated);
            Assert.True(video.IsSimulated);

            if (OperatingSystem.IsMacOS())
            {
                if (MacAvAudioBackend.TryCreate() is { } macAudio)
                {
                    ArcAudio.Backend = macAudio;
                    Assert.False(ArcAudio.IsSimulated);
                }
                if (MacAvVideoBackend.TryCreate() is { } macVideo)
                {
                    ArcVideo.Backend = macVideo;
                    Assert.False(ArcVideo.IsSimulated);
                }
            }
        }
        finally
        {
            ArcAudio.Backend = prevAudio;
            ArcVideo.Backend = prevVideo;
        }
    }

    [Fact]
    public async Task MacAvAudioBackend_LoadsRealWavAndReportsDuration()
    {
        if (!OperatingSystem.IsMacOS()) return;

        var backend = MacAvAudioBackend.TryCreate();
        Assert.NotNull(backend);
        Assert.True(backend!.IsAudible);

        const int sr = 22050;
        var samples = new float[sr * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = 0.25f * MathF.Sin(2f * MathF.PI * 440f * i / sr);
        }
        byte[] wav = WavFile.Encode(samples, sr);

        using var player = backend.CreatePlayer();
        await player.LoadAsync(AudioSource.FromBytes(wav));
        Assert.Equal(AudioPlaybackState.Paused, player.State);
        Assert.InRange(player.Duration.TotalSeconds, 1.95, 2.05);

        player.IsMuted = true;
        player.Seek(TimeSpan.FromSeconds(1.0));
        Assert.InRange(player.Position.TotalSeconds, 0.9, 1.1);
    }

    [Fact]
    public async Task MacAvVideoBackend_DecodesRealAuroraAndSintelMp4FramesAndRendersWithCaptions()
    {
        if (!OperatingSystem.IsMacOS()) return;

        var backend = MacAvVideoBackend.TryCreate();
        Assert.NotNull(backend);
        Assert.True(backend!.IsReal);
        Assert.Equal(VideoSupport.Probably, backend.CanPlayType("video/mp4"));

        string auroraPath = ResolveVideoAssetPath("aurora.mp4");
        string auroraVttEn = File.ReadAllText(ResolveVideoAssetPath("aurora.en-US.vtt"));
        string auroraChaptersVtt = File.ReadAllText(ResolveVideoAssetPath("aurora.chapters.vtt"));
        var captionEn = VideoTextTrack.FromText(auroraVttEn, VideoTextTrackKind.Captions, "English", "en-US", isDefault: true);
        var chapters = VideoTextTrack.FromText(auroraChaptersVtt, VideoTextTrackKind.Chapters, "Chapters", "en-US");

        using var player = backend.CreatePlayer();
        string? failReason = null;
        player.Failed += (_, e) => failReason = $"{e.Kind}: {e.Message}";
        player.FrameTarget = new VideoFrameTarget(new PixelSize(640, 360), VideoFrameKinds.CpuBgra);
        await player.LoadAsync(VideoSource.FromFile(auroraPath, "Aurora"));

        Assert.True(player.State == VideoPlaybackState.Paused, $"Expected Paused, got {player.State}; error={failReason}");
        Assert.InRange(player.Duration.TotalSeconds, 11.5, 12.5);
        Assert.Equal(1280, player.NaturalSize.Width);
        Assert.Equal(720, player.NaturalSize.Height);

        // Seek to 2.5s (chapter Dawn, caption active) and wait briefly for decoded frame
        player.Seek(TimeSpan.FromSeconds(2.5), VideoSeekMode.Accurate);
        VideoFrameLease? lease = null;
        for (int i = 0; i < 40; i++)
        {
            if (player.TryAcquireFrame(new VideoFrameRequest(TimeSpan.Zero, 0), out lease) && lease?.CpuBitmap is not null)
            {
                break;
            }
            lease?.Dispose();
            lease = null;
            await Task.Delay(30);
        }
        Assert.NotNull(lease);
        using (lease)
        {
            Assert.NotNull(lease!.CpuBitmap);
            Assert.Equal(1280, lease.CpuBitmap!.Width);
            Assert.Equal(720, lease.CpuBitmap.Height);
            Assert.True(MediaProtocolHost.CountNonColorPixels(lease.CpuBitmap, Color.Black) > 100000);
        }

        // Verify GPU/CPU frame acquisition works on macOS (returns IOSurface when RunLoop is active, or AVAssetImageGenerator still frame in headless console tests).
        player.FrameTarget = new VideoFrameTarget(new PixelSize(640, 360), VideoFrameKinds.Gpu | VideoFrameKinds.CpuBgra);
        Assert.True(player.TryAcquireFrame(new VideoFrameRequest(TimeSpan.Zero, 0), out var secondLease));
        using (secondLease)
        {
            Assert.NotNull(secondLease);
            Assert.True(secondLease!.IsGpu || secondLease.CpuBitmap is not null);
        }

        // Switch back to CPU for headless SoftwareRenderBackend UI snapshot
        player.FrameTarget = new VideoFrameTarget(new PixelSize(640, 360), VideoFrameKinds.CpuBgra);
        var control = new VideoPlayer
        {
            Player = player,
            Title = "Aurora",
            TextTracks = [captionEn, chapters],
            Width = 680f,
            Height = 382f,
        };
        using var host = new MediaProtocolHost(760f, 500f);
        host.Mount(control);
        Assert.Equal("Dawn", control.CurrentChapter?.Text);

        string? shotsDir = Environment.GetEnvironmentVariable("AWA_MEDIA_SHOTS_DIR");
        if (!string.IsNullOrWhiteSpace(shotsDir))
        {
            Directory.CreateDirectory(shotsDir);
            using var videoShot = host.RenderBitmap(Color.White);
            File.WriteAllBytes(Path.Combine(shotsDir, "aurora_video_player.png"), AwAUI.Imaging.PngCodec.Encode(videoShot));

            // Also snapshot Sintel trailer frame at 8s
            using var sintelPlayer = backend.CreatePlayer();
            sintelPlayer.FrameTarget = new VideoFrameTarget(new PixelSize(640, 360), VideoFrameKinds.CpuBgra);
            await sintelPlayer.LoadAsync(VideoSource.FromFile(ResolveVideoAssetPath("sintel.mp4"), "Sintel"));
            sintelPlayer.Seek(TimeSpan.FromSeconds(8.0), VideoSeekMode.Accurate);
            for (int i = 0; i < 40; i++)
            {
                if (sintelPlayer.TryAcquireFrame(new VideoFrameRequest(TimeSpan.Zero, 0), out var sl) && sl?.CpuBitmap is not null)
                {
                    sl.Dispose();
                    break;
                }
                await Task.Delay(30);
            }
            var sintelControl = new VideoPlayer
            {
                Player = sintelPlayer,
                Title = "Sintel",
                Width = 680f,
                Height = 382f,
            };
            using var sintelHost = new MediaProtocolHost(760f, 500f);
            sintelHost.Mount(sintelControl);
            using var sintelShot = sintelHost.RenderBitmap(Color.White);
            File.WriteAllBytes(Path.Combine(shotsDir, "sintel_video_player.png"), AwAUI.Imaging.PngCodec.Encode(sintelShot));
        }
    }

    [Fact]
    public void AudioAndVideoPlayers_DoNotTriggerAW1005CircularRebuildAcross60Frames()
    {
        byte[] wav = WavFile.Encode(new float[8000], 8000);
        using (var host = new MediaProtocolHost(640f, 300f))
        {
            host.Mount(new AudioStateParentHarness(wav));
            for (int i = 0; i < 65; i++)
            {
                host.Frame();
            }
            Assert.NotNull(host.FindBySlot("arc-audio-player"));
        }

        var defaultCaption = VideoTextTrack.FromText(
            "WEBVTT\n\n00:00:00.000 --> 00:00:05.000\nHello",
            VideoTextTrackKind.Captions,
            label: "English",
            language: "en",
            isDefault: true);

        using (var host = new MediaProtocolHost(760f, 500f))
        {
            host.Mount(new VideoStateParentHarness([0, 1, 2, 3], defaultCaption));
            for (int i = 0; i < 65; i++)
            {
                host.Frame();
            }
            Assert.NotNull(host.FindBySlot("arc-video-player"));
        }
    }

    [Fact]
    public void AudioPlayer_SubSecondTicksAndVolumeDrag_ZeroRebuilds()
    {
        byte[] wav = WavFile.Encode(new float[16000 * 5], 16000);
        using var host = new MediaProtocolHost(640f, 300f);
        var playerControl = new AudioPlayer
        {
            Source = AudioSource.FromBytes(wav),
            Title = "Zero-Rebuild Audio",
            Width = 480f,
        };
        host.Mount(playerControl);

        // Settle at 1.0s then step sub-second positions inside second 1 -> 0 VDOM rebuilds
        playerControl.ActivePlayer.Seek(TimeSpan.FromSeconds(1.0));
        host.Frame();
        int buildsAtSecond1 = playerControl.BuildCount;

        for (int i = 1; i <= 10; i++)
        {
            playerControl.ActivePlayer.Seek(TimeSpan.FromSeconds(1.0 + i * 0.08));
            host.Frame();
        }
        Assert.Equal(buildsAtSecond1, playerControl.BuildCount);

        // Drag volume surface 15 steps -> 0 VDOM rebuilds during drag
        var volEl = host.FindBySlot("arc-audio-volume");
        Assert.NotNull(volEl);
        var rect = volEl!.GetBoundingClientRect();
        host.PointerDown(new Point(rect.Left + rect.Width * 0.25f, rect.Center.Y));
        int buildsDuringDrag = playerControl.BuildCount;
        for (int i = 1; i <= 15; i++)
        {
            float frac = 0.25f + i * 0.04f;
            host.PointerMove(new Point(rect.Left + rect.Width * frac, rect.Center.Y));
        }
        Assert.Equal(buildsDuringDrag, playerControl.BuildCount);
        Assert.True(playerControl.ActivePlayer.Volume > 0.7);
        host.PointerUp(new Point(rect.Left + rect.Width * 0.85f, rect.Center.Y));
    }

    [Fact]
    public async Task VideoPlayer_SubSecondTicksAndVolumeDrag_ZeroRebuilds()
    {
        using var simPlayer = ArcVideo.CreatePlayer();
        await simPlayer.LoadAsync(VideoSource.FromBytes(new byte[] { 0, 1, 2, 3 }, "video/mp4", "perf.mp4"));
        simPlayer.Seek(TimeSpan.FromSeconds(5.0));

        var control = new VideoPlayer
        {
            Player = simPlayer,
            Width = 640f,
            Height = 360f,
        };
        using var host = new MediaProtocolHost(800f, 520f);
        host.Mount(control);

        int buildsAtSecond5 = control.BuildCount;
        for (int i = 1; i <= 10; i++)
        {
            simPlayer.Seek(TimeSpan.FromSeconds(5.0 + i * 0.08));
            host.Frame();
        }
        Assert.Equal(buildsAtSecond5, control.BuildCount);

        var volEl = host.FindBySlot("arc-video-volume");
        Assert.NotNull(volEl);
        var rect = volEl!.GetBoundingClientRect();
        host.PointerDown(new Point(rect.Left + rect.Width * 0.2f, rect.Center.Y));
        int buildsDuringDrag = control.BuildCount;
        for (int i = 1; i <= 15; i++)
        {
            float frac = 0.2f + i * 0.04f;
            host.PointerMove(new Point(rect.Left + rect.Width * frac, rect.Center.Y));
        }
        Assert.Equal(buildsDuringDrag, control.BuildCount);
        Assert.True(simPlayer.Volume > 0.7);
        host.PointerUp(new Point(rect.Left + rect.Width * 0.8f, rect.Center.Y));
    }
}

internal sealed partial class AudioStateParentHarness : AwAUI.UI.Component
{
    private readonly byte[] _wav;
    private readonly AwAUI.UI.State<string> _label = new("Paused");

    public AudioStateParentHarness(byte[] wav) => _wav = wav;

    protected override AwAUI.UI.Node Build()
    {
        return new AwAUI.UI.Div
        {
            Children =
            [
                new AwAUI.UI.Text(_label.Value),
                new AudioPlayer
                {
                    Source = AudioSource.FromBytes(_wav),
                    Title = "Loop Guard Test",
                    OnStateChanged = s => _label.Value = s.ToString(),
                },
            ],
        };
    }
}

internal sealed partial class VideoStateParentHarness : AwAUI.UI.Component
{
    private readonly byte[] _videoBytes;
    private readonly VideoTextTrack _defaultCaption;
    private readonly AwAUI.UI.State<string> _label = new("Paused");

    public VideoStateParentHarness(byte[] videoBytes, VideoTextTrack defaultCaption)
    {
        _videoBytes = videoBytes;
        _defaultCaption = defaultCaption;
    }

    protected override AwAUI.UI.Node Build()
    {
        return new AwAUI.UI.Div
        {
            Children =
            [
                new AwAUI.UI.Text(_label.Value),
                new VideoPlayer
                {
                    Source = VideoSource.FromBytes(_videoBytes, "video/mp4", "guard.mp4"),
                    TextTracks = [_defaultCaption],
                    OnStateChanged = s => _label.Value = s.ToString(),
                },
            ],
        };
    }
}
