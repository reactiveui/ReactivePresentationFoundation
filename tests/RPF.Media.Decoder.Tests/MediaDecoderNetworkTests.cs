// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media.FFmpeg;

namespace RPF.Media.Decoder.Tests;

/// <summary>Decodes real clips served over loopback http through the managed download. Skipped when ffmpeg or its libraries are missing.</summary>
public sealed class MediaDecoderNetworkTests
{
    /// <summary>The threads the decoder may use.</summary>
    private const int DecoderThreads = 1;

    /// <summary>The prefix of a file URI that names a remote host.</summary>
    private const string RemoteFileScheme = "file://remote";

    /// <summary>The byte budget for retained pictures.</summary>
    private const ulong VideoBudget = 64 * 1024 * 1024;

    /// <summary>The expected number of frames in a generated clip.</summary>
    private const int ExpectedFrames = ClipFixture.FramesPerSecond * ClipFixture.Seconds;

    /// <summary>The pause in the middle of a body that counts as buffering, in milliseconds.</summary>
    private const int StallMilliseconds = 900;

    /// <summary>How long a cancelled open may take, in seconds.</summary>
    private const int CancelSeconds = 10;

    /// <summary>The wait before the epoch is advanced, in milliseconds.</summary>
    private const int CancelDelayMilliseconds = 300;

    /// <summary>The seek target in ticks.</summary>
    private const long SeekTarget = MediaTicks.PerSecond;

    /// <summary>Half a second in ticks, the keyframe spacing of the generated clips.</summary>
    private const long HalfSecond = MediaTicks.PerSecond / 2;

    /// <summary>The most items read before a test gives up.</summary>
    private const int ReadLimit = 5000;

    /// <summary>A clip whose index sits at the end is opened and decoded completely over http, which needs range requests.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ClipDecodesOverHttpWithRangeRequests()
    {
        using var clips = await RequireClipsAsync();
        using ClipServer server = new(clips.LargePath, acceptRanges: true);
        EpochCounter epoch = new();
        List<(double? Progress, bool Buffering)> reports = [];
        using var decoder = MediaDecoder.Open(server.Address.AbsoluteUri, epoch, epoch.Value, DecoderThreads, VideoBudget, (progress, buffering) => reports.Add((progress, buffering)));
        var tally = DecodeTally.ReadToEnd(decoder);
        await Assert.That(decoder.Metadata.HasVideo).IsTrue();
        await Assert.That(decoder.Metadata.Seekable).IsTrue();
        await Assert.That(decoder.Metadata.Width).IsEqualTo(ClipFixture.LargeWidth);
        await Assert.That(tally.Ended).IsTrue();
        await Assert.That(tally.Frames).IsEqualTo(ExpectedFrames);
        await Assert.That(server.Ranges.Length).IsGreaterThan(1);
        await Assert.That(reports.Count).IsGreaterThan(0);
        await Assert.That(reports[^1].Progress).IsEqualTo(1.0);
    }

    /// <summary>A seek on a network source continues decoding from a range request at the new position.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task SeekContinuesFromARangeRequest()
    {
        using var clips = await RequireClipsAsync();
        using ClipServer server = new(clips.LargePath, acceptRanges: true);
        EpochCounter epoch = new();
        using var decoder = MediaDecoder.Open(server.Address.AbsoluteUri, epoch, epoch.Value, DecoderThreads, VideoBudget);
        var before = server.Ranges.Length;
        decoder.Seek(SeekTarget, epoch.Value);
        VideoPicture? first = null;
        for (var i = 0; i < ReadLimit && first is null; i++)
        {
            first = decoder.Next(static () => null).Video;
        }

        await Assert.That(first).IsNotNull();
        await Assert.That(first!.Pts <= SeekTarget).IsTrue();
        await Assert.That(first.Pts >= SeekTarget - HalfSecond).IsTrue();
        await Assert.That(server.Ranges.Length).IsGreaterThan(before);
    }

    /// <summary>A server without range support streams a front-loaded file, which cannot seek.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ServerWithoutRangesStreamsAndCannotSeek()
    {
        using var clips = await RequireClipsAsync();
        using ClipServer server = new(clips.WavePath, acceptRanges: false);
        EpochCounter epoch = new();
        using var decoder = MediaDecoder.Open(server.Address.AbsoluteUri, epoch, epoch.Value, DecoderThreads, VideoBudget);
        var tally = DecodeTally.ReadToEnd(decoder);
        await Assert.That(decoder.Metadata.HasAudio).IsTrue();
        await Assert.That(decoder.Metadata.Seekable).IsFalse();
        await Assert.That(tally.Ended).IsTrue();
        await Assert.That(tally.AudioFrames).IsGreaterThan(0);
    }

    /// <summary>A stall in the middle of the body is reported as buffering and the end of the stall as the end of buffering.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task StalledBodyReportsBufferingThenEndsIt()
    {
        using var clips = await RequireClipsAsync();
        using ClipServer server = new(clips.WavePath, acceptRanges: false, StallMilliseconds);
        EpochCounter epoch = new();
        List<(double? Progress, bool Buffering)> reports = [];
        using var decoder = MediaDecoder.Open(server.Address.AbsoluteUri, epoch, epoch.Value, DecoderThreads, VideoBudget, (progress, buffering) => reports.Add((progress, buffering)));
        var tally = DecodeTally.ReadToEnd(decoder);
        var started = reports.FindIndex(static report => report.Buffering);
        var ended = reports.FindLastIndex(static report => !report.Buffering);
        await Assert.That(tally.Ended).IsTrue();
        await Assert.That(started).IsGreaterThanOrEqualTo(0);
        await Assert.That(ended).IsGreaterThan(started);
    }

    /// <summary>A resource the server answers with an error status fails the open.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ErrorStatusFailsTheOpen()
    {
        using var clips = await RequireClipsAsync();
        using ClipServer server = new(clips.TextPath, acceptRanges: true);
        EpochCounter epoch = new();
        var missing = new Uri(server.Address, "/missing").AbsoluteUri;
        await Assert.That(() => MediaDecoder.Open(missing, epoch, epoch.Value, DecoderThreads, VideoBudget)).Throws<InvalidOperationException>();
    }

    /// <summary>Advancing the epoch cancels an open that waits for a server which never answers.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task EpochCancelsAnOpenWaitingForTheServer()
    {
        using var clips = await RequireClipsAsync();
        using ClipServer server = new(clips.AudioVideoPath, acceptRanges: true, holdRequests: true);
        EpochCounter epoch = new();
        var expected = epoch.Value;
        var address = server.Address.AbsoluteUri;
        var open = Task.Run(() => MediaDecoder.Open(address, epoch, expected, DecoderThreads, VideoBudget));
        await Task.Delay(CancelDelayMilliseconds);
        _ = epoch.Advance();
        var failure = await Assert.ThrowsAsync<InvalidOperationException>(async () => await open.WaitAsync(TimeSpan.FromSeconds(CancelSeconds)));
        await Assert.That(failure?.Message ?? string.Empty).Contains("cancelled");
    }

    /// <summary>The provider rejects credentials, other schemes and remote file hosts.</summary>
    /// <param name="text">The source URI.</param>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    [Arguments("ftp://example.test/clip.mp4")]
    [Arguments("http://user:secret@example.test/clip.mp4")]
    [Arguments("file://remote.example.test/share/clip.mp4")]
    [Arguments("mms://example.test/clip.mp4")]
    public async Task ProviderRejectsUnsupportedSources(string text)
    {
        if (OperatingSystem.IsWindows() && text.StartsWith(RemoteFileScheme, StringComparison.Ordinal))
        {
            Skip.Test("Windows opens a file URI with a host as a UNC share.");
        }

        await using FFmpegMediaProvider provider = new();
        MediaOpenRequest request = new(new(text), 1, MediaTransport.Pause, MediaMix.Default, 1, false, MediaResourceBudget.Default);
        Exception? failure = null;
        try
        {
            await using var unexpected = await provider.OpenAsync(request, CancellationToken.None);
        }
        catch (NotSupportedException error)
        {
            failure = error;
        }

        await Assert.That(failure is NotSupportedException).IsTrue();
        await Assert.That(failure?.Message ?? string.Empty).DoesNotContain("secret");
    }

    /// <summary>Creates the clips or skips the test on machines without FFmpeg.</summary>
    /// <returns>The clips.</returns>
    private static async Task<ClipFixture> RequireClipsAsync()
    {
        var clips = await ClipFixture.TryCreateAsync();
        if (clips is not null)
        {
            return clips;
        }

        Skip.Test("FFmpeg libraries or the ffmpeg command are not available on this machine.");
        throw new InvalidOperationException("The test was skipped.");
    }
}
