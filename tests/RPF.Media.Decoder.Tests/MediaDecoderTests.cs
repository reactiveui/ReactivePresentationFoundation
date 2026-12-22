// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Threading;
using RPF.Media.FFmpeg;

namespace RPF.Media.Decoder.Tests;

/// <summary>Decodes real clips through the managed FFmpeg binding. Skipped when ffmpeg or its libraries are missing.</summary>
public sealed class MediaDecoderTests
{
    /// <summary>The threads the decoder may use.</summary>
    private const int DecoderThreads = 1;

    /// <summary>The byte budget for retained pictures.</summary>
    private const ulong VideoBudget = 64 * 1024 * 1024;

    /// <summary>The most items read before a test gives up.</summary>
    private const int ReadLimit = 5000;

    /// <summary>The expected number of frames in a generated clip.</summary>
    private const int ExpectedFrames = ClipFixture.FramesPerSecond * ClipFixture.Seconds;

    /// <summary>The expected number of output audio frames, which is the clip length at 48 kHz.</summary>
    private const int ExpectedAudioFrames = 48_000 * ClipFixture.Seconds;

    /// <summary>The audio frames the encoder may add or remove at the edges.</summary>
    private const int AudioTolerance = 4_096;

    /// <summary>The bytes of one RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bytes of one picture.</summary>
    private const ulong OnePicture = ClipFixture.Width * ClipFixture.Height * BytesPerPixel;

    /// <summary>The longest gap between the container duration and the requested clip length.</summary>
    private const long DurationTolerance = MediaTicks.PerSecond / 4;

    /// <summary>Half a second in ticks, the keyframe spacing of the generated clips.</summary>
    private const long HalfSecond = MediaTicks.PerSecond / 2;

    /// <summary>Metadata describes the picture size, duration, streams and seekability.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task MetadataDescribesTheClip()
    {
        using var clips = await RequireClipsAsync();
        EpochCounter epoch = new();
        using var decoder = MediaDecoder.Open(clips.AudioVideoPath, epoch, epoch.Value, DecoderThreads, VideoBudget);
        var metadata = decoder.Metadata;
        await Assert.That(metadata.HasVideo).IsTrue();
        await Assert.That(metadata.HasAudio).IsTrue();
        await Assert.That(metadata.Seekable).IsTrue();
        await Assert.That(metadata.Width).IsEqualTo(ClipFixture.Width);
        await Assert.That(metadata.Height).IsEqualTo(ClipFixture.Height);
        await Assert.That(metadata.Duration).IsNotNull();
        await Assert.That(Math.Abs(metadata.Duration!.Value - (ClipFixture.Seconds * MediaTicks.PerSecond)) < DurationTolerance).IsTrue();
    }

    /// <summary>Every frame and the expected amount of audio arrive before the end marker.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task DecodesAllFramesAndAudioThenEnds()
    {
        using var clips = await RequireClipsAsync();
        EpochCounter epoch = new();
        using var decoder = MediaDecoder.Open(clips.AudioVideoPath, epoch, epoch.Value, DecoderThreads, VideoBudget);
        var tally = DecodeTally.ReadToEnd(decoder);
        await Assert.That(tally.Ended).IsTrue();
        await Assert.That(tally.Frames).IsEqualTo(ExpectedFrames);
        await Assert.That(tally.Ordered).IsTrue();
        await Assert.That(tally.Painted).IsTrue();
        await Assert.That(Math.Abs(tally.AudioFrames - ExpectedAudioFrames) < AudioTolerance).IsTrue();
    }

    /// <summary>A seek lands on a keyframe at or before the target and decoding continues from there.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task SeekRestartsDecodingNearTheTarget()
    {
        using var clips = await RequireClipsAsync();
        EpochCounter epoch = new();
        using var decoder = MediaDecoder.Open(clips.VideoOnlyPath, epoch, epoch.Value, DecoderThreads, VideoBudget);
        const long Target = MediaTicks.PerSecond;
        decoder.Seek(Target, epoch.Value);
        VideoPicture? first = null;
        for (var i = 0; i < ReadLimit && first is null; i++)
        {
            first = decoder.Next(static () => null).Video;
        }

        await Assert.That(first).IsNotNull();
        await Assert.That(first!.Pts <= Target).IsTrue();
        await Assert.That(first.Pts >= Target - HalfSecond).IsTrue();
    }

    /// <summary>Advancing the epoch makes blocking work report an interruption.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task AdvancingTheEpochInterruptsDecoding()
    {
        using var clips = await RequireClipsAsync();
        EpochCounter epoch = new();
        using var decoder = MediaDecoder.Open(clips.VideoOnlyPath, epoch, epoch.Value, DecoderThreads, VideoBudget);
        _ = epoch.Advance();
        var item = decoder.Next(static () => null);
        await Assert.That(item.Kind).IsEqualTo(DecodedKind.Interrupted);
    }

    /// <summary>A missing file and a file that is not media are rejected.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RejectsMissingAndNonMediaFiles()
    {
        using var clips = await RequireClipsAsync();
        EpochCounter epoch = new();
        var missing = Path.Combine(Path.GetDirectoryName(clips.TextPath)!, "absent.mp4");
        await Assert.That(() => MediaDecoder.Open(missing, epoch, epoch.Value, DecoderThreads, VideoBudget)).Throws<InvalidOperationException>();
        await Assert.That(() => MediaDecoder.Open(clips.TextPath, epoch, epoch.Value, DecoderThreads, VideoBudget)).Throws<InvalidOperationException>();
    }

    /// <summary>A byte budget too small for two pictures is rejected before decoding.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RejectsBudgetBelowTwoPictures()
    {
        using var clips = await RequireClipsAsync();
        EpochCounter epoch = new();
        await Assert.That(() => MediaDecoder.Open(clips.VideoOnlyPath, epoch, epoch.Value, DecoderThreads, OnePicture)).Throws<InvalidOperationException>();
    }

    /// <summary>Checks that a clock bound to the native video provider follows decoded playback.</summary>
    /// <param name="overHttp">Whether to play the clip over loopback HTTP.</param>
    /// <returns>Completion of playback and provider shutdown.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    [NotInParallel]
    public async Task MediaClockAdvancesWithDecodedVideo(bool overHttp)
    {
        using var clips = await RequireClipsAsync();
        var path = await clips.CreateCaptionedVideoAsync();
        using var server = overHttp ? new ClipServer(path, acceptRanges: true) : null;
        await using var provider = new FFmpegMediaProvider();
        var previous = MediaServices.Provider;
        MediaServices.Provider = provider;
        try
        {
            var observation = await Task.Factory.StartNew(
                static state => ObservePlayback((string)state!),
                server?.Address.AbsoluteUri ?? path,
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
            await Assert.That(observation.Commands).IsEquivalentTo(new[] { ("TEXT", "video caption") });
            await Assert.That(observation.VideoWidth).IsEqualTo(ClipFixture.Width);
            await Assert.That(observation.Position).IsGreaterThan(TimeSpan.Zero);
            await Assert.That(observation.ClockTime).IsGreaterThan(TimeSpan.Zero);
            await Assert.That(observation.ClockTime).IsLessThanOrEqualTo(TimeSpan.FromSeconds(ClipFixture.Seconds));
        }
        finally
        {
            MediaServices.Provider = previous;
        }
    }

    /// <summary>Pumps a dedicated owner dispatcher until both playback and its bound clock have advanced.</summary>
    /// <param name="path">The generated video.</param>
    /// <returns>Owner-thread observations taken before closing the player.</returns>
    private static (int VideoWidth, TimeSpan Position, TimeSpan ClockTime, List<(string Type, string Value)> Commands) ObservePlayback(string path)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var player = new MediaPlayer();
        try
        {
            Exception? error = null;
            List<(string Type, string Value)> commands = [];
            player.ScriptCommand += (_, args) => commands.Add((args.ParameterType, args.ParameterValue));
            player.MediaFailed += (_, args) => error = args.ErrorException;
            var clock = new MediaTimeline(new Uri(path)).CreateClock();
            player.Clock = clock;
            const int TimeoutSeconds = 20;
            const int ProgressMilliseconds = 900;
            var timeout = TimeSpan.FromSeconds(TimeoutSeconds);
            var target = TimeSpan.FromMilliseconds(ProgressMilliseconds);
            if (!SpinWait.SpinUntil(
                () =>
                {
                    dispatcher.Pump();
                    return error is not null || (player.Position >= target && clock.CurrentTime >= target);
                },
                timeout))
            {
                throw new TimeoutException($"Video position {player.Position}, clock {clock.CurrentTime}.");
            }

            if (error is not null)
            {
                throw new InvalidOperationException("Video playback failed.", error);
            }

            return (player.NaturalVideoWidth, player.Position, clock.CurrentTime.GetValueOrDefault(), commands);
        }
        finally
        {
            player.Close();
            dispatcher.InvokeShutdown();
        }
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

        if (Environment.GetEnvironmentVariable("RPF_REQUIRE_FFMPEG") == "1")
        {
            throw new InvalidOperationException("The platform matrix requires shared FFmpeg libraries and the clip encoders.");
        }

        Skip.Test("FFmpeg libraries or the ffmpeg command are not available on this machine.");
        throw new InvalidOperationException("The test was skipped.");
    }
}
