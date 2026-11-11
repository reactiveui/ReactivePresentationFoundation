// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Media.Native.Tests;

/// <summary>Requires real native libraries and an independently generated finite video-only fixture.</summary>
public sealed class MediaBackpressureTests
{
    /// <summary>The finite timeout for real decode and acknowledged controls.</summary>
    private const int TimeoutSeconds = 15;

    /// <summary>The diagnostic query retry delay while the decoder applies asynchronous commands.</summary>
    private const int RetryMilliseconds = 10;

    /// <summary>The second control serial.</summary>
    private const ulong PlaySerial = 2;

    /// <summary>The third control serial.</summary>
    private const ulong PauseSerial = 3;

    /// <summary>Seek and pause reach native acknowledgement while a full lifecycle channel remains unconsumed.</summary>
    /// <returns>Completion of native acknowledged-state assertions.</returns>
    [Test]
    public async Task StalledLifecycleDoesNotStarveSeekAndPause()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        await using var provider = new FFmpegMediaProvider();
        var request = CreateRequest(1, MediaTransport.Play);
        await using var session = await provider.OpenAsync(request, deadline.Token);
        var diagnostics = RequireDiagnostics(session);
        RequireFiniteVideo(session);

        // Read no lifecycle events: the one-slot channel fills with a replaceable marker before Ended.
        _ = await WaitForSnapshot(diagnostics, static snapshot => snapshot.State == MediaPlaybackState.Ended, "initial native Ended", deadline.Token);
        RequireAccepted(session.TryCommand(new(
            request.SourceGeneration,
            1,
            MediaCommandKind.Seek,
            MediaTransport.Pause,
            TimeSpan.Zero,
            MediaMix.Default,
            1,
            true)));
        RequireAccepted(session.TryCommand(new(
            request.SourceGeneration,
            PlaySerial,
            MediaCommandKind.Transport,
            MediaTransport.Play,
            TimeSpan.Zero,
            MediaMix.Default,
            1,
            true)));
        var replay = await WaitForSnapshot(
            diagnostics,
            static snapshot => snapshot.AcknowledgedSerial >= PlaySerial && snapshot.State == MediaPlaybackState.Playing && snapshot.Position > TimeSpan.Zero,
            "acknowledged replay with actual presentation-time progress",
            deadline.Token);
        RequireAccepted(session.TryCommand(new(
            request.SourceGeneration,
            PauseSerial,
            MediaCommandKind.Transport,
            MediaTransport.Pause,
            TimeSpan.Zero,
            MediaMix.Default,
            1,
            true)));
        var paused = await WaitForSnapshot(
            diagnostics,
            static snapshot => snapshot.AcknowledgedSerial >= PauseSerial && snapshot.State == MediaPlaybackState.Paused,
            "acknowledged native pause",
            deadline.Token);
        await Assert.That(replay.SourceGeneration).IsEqualTo(request.SourceGeneration);
        await Assert.That(paused.AcknowledgedSerial >= PauseSerial).IsTrue();
        await Assert.That(provider.ActiveNativeClientThreads).IsEqualTo(1);
    }

    /// <summary>A saturated ended session cannot prevent a second session from opening and acknowledging a seek.</summary>
    /// <returns>Completion of real shared-actor fairness assertions.</returns>
    [Test]
    public async Task SaturatedSessionDoesNotStarveSecondSession()
    {
        const ulong SecondGeneration = 2;
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        await using var provider = new FFmpegMediaProvider();
        var firstRequest = CreateRequest(1, MediaTransport.Play);
        await using var first = await provider.OpenAsync(firstRequest, deadline.Token);
        RequireFiniteVideo(first);
        var firstDiagnostics = RequireDiagnostics(first);
        _ = await WaitForSnapshot(firstDiagnostics, static snapshot => snapshot.State == MediaPlaybackState.Ended, "first saturated native Ended", deadline.Token);
        var secondRequest = CreateRequest(SecondGeneration, MediaTransport.Pause);
        await using var second = await provider.OpenAsync(secondRequest, deadline.Token);
        RequireFiniteVideo(second);
        RequireAccepted(second.TryCommand(new(
            secondRequest.SourceGeneration,
            1,
            MediaCommandKind.Seek,
            MediaTransport.Pause,
            TimeSpan.Zero,
            MediaMix.Default,
            1,
            true)));
        var acknowledged = await WaitForSnapshot(
            RequireDiagnostics(second),
            static snapshot => snapshot.AcknowledgedSerial >= 1 && snapshot.State == MediaPlaybackState.Paused,
            "second-session native seek acknowledgement",
            deadline.Token);
        await Assert.That(acknowledged.SourceGeneration).IsEqualTo(SecondGeneration);
        await Assert.That(provider.ActiveNativeClientThreads).IsEqualTo(1);
    }

    /// <summary>Builds a bounded request for the explicit native fixture path supplied by the gate.</summary>
    /// <param name="generation">The source-local test identity.</param>
    /// <param name="transport">The initial real native transport.</param>
    /// <returns>A source with one managed lifecycle slot that can exercise event backpressure.</returns>
    private static MediaOpenRequest CreateRequest(ulong generation, MediaTransport transport)
    {
        var path = Environment.GetEnvironmentVariable("RPF_MEDIA_VIDEO_FIXTURE");
        if (string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path) || !File.Exists(path))
        {
            Skip.Test("Set RPF_MEDIA_VIDEO_FIXTURE to an existing independently generated finite video-only file.");
            throw new UnreachableException();
        }

        return new(
            new Uri(path),
            generation,
            transport,
            MediaMix.Default,
            1,
            true,
            MediaResourceBudget.Default with { EventCapacity = 1 });
    }

    /// <summary>Requires the actual optional provider diagnostic interface.</summary>
    /// <param name="session">The genuinely opened native session.</param>
    /// <returns>The actor-marshaled diagnostic seam.</returns>
    private static IFFmpegMediaDiagnostics RequireDiagnostics(IMediaSession session) =>
        session as IFFmpegMediaDiagnostics ?? throw new InvalidOperationException("The native session has no actor diagnostic seam.");

    /// <summary>Rejects fixtures that do not exercise finite real video or that require an unavailable audio device.</summary>
    /// <param name="session">The real native session metadata.</param>
    private static void RequireFiniteVideo(IMediaSession session)
    {
        if (session.Metadata.HasVideo && !session.Metadata.HasAudio && session.Metadata.Duration.HasTimeSpan &&
            session.Metadata.Duration.TimeSpan > TimeSpan.Zero)
        {
            return;
        }

        throw new InvalidOperationException("The backpressure gate requires finite, nonempty video-only media.");
    }

    /// <summary>Rejects nonaccepted bounded control submission without manufacturing acknowledgement.</summary>
    /// <param name="result">The actual provider mailbox result.</param>
    private static void RequireAccepted(MediaCommandResult result)
    {
        if (result == MediaCommandResult.Accepted)
        {
            return;
        }

        throw new InvalidOperationException($"The native fixture control was rejected: {result}.");
    }

    /// <summary>Queries the actual native owner until the asynchronous decoder acknowledges an expected state.</summary>
    /// <param name="diagnostics">The explicit actor query seam.</param>
    /// <param name="condition">The actual acknowledgement condition.</param>
    /// <param name="phase">The native acknowledgement whose last actual state must be diagnosed.</param>
    /// <param name="cancellationToken">The finite gate deadline.</param>
    /// <returns>The consistent acknowledged native snapshot.</returns>
    private static async ValueTask<MediaSnapshot> WaitForSnapshot(
        IFFmpegMediaDiagnostics diagnostics,
        Func<MediaSnapshot, bool> condition,
        string phase,
        CancellationToken cancellationToken)
    {
        MediaSnapshot? last = null;
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(RetryMilliseconds));
        try
        {
            while (true)
            {
                last = await diagnostics.GetSnapshotAsync(cancellationToken);
                if (last.State == MediaPlaybackState.Failed)
                {
                    throw new InvalidOperationException($"Native failure while waiting for {phase}. Last acknowledged snapshot: {last}.");
                }

                if (condition(last))
                {
                    return last;
                }

                if (!await timer.WaitForNextTickAsync(cancellationToken))
                {
                    throw new InvalidOperationException("The owned diagnostic polling timer stopped before native acknowledgement.");
                }
            }
        }
        catch (OperationCanceledException error) when (cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"Native deadline while waiting for {phase}. Last acknowledged snapshot: {last}.", error);
        }
    }
}
