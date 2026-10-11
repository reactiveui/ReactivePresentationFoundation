// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Decoder.Tests;

/// <summary>Checks managed retirement-error handoff with genuine cancelled sessions, without injecting native release results.</summary>
public sealed class MediaActorRetirementErrorTests
{
    /// <summary>The bounded actual actor/session handoff deadline.</summary>
    private const int TimeoutSeconds = 5;

    /// <summary>The actual cancelled sessions whose completion must precede actor shutdown completion.</summary>
    private const int SessionCount = 2;

    /// <summary>An error reported before shutdown remains the exact result after all real managed sessions retire, including repeated disposal.</summary>
    /// <returns>The completed reporting-boundary and session-ownership assertions.</returns>
    [Test]
    public async Task FirstReportedRetirementErrorSurvivesOwnedSessionDrain()
    {
        var actor = new FFmpegMediaActor();
        var firstError = new InvalidOperationException("injected first managed retirement report");
        var laterError = new InvalidOperationException("injected later managed retirement report");
        actor.ReportRetirementFailure(firstError);
        var sessions = new FFmpegMediaSession[SessionCount];
        var openings = new Task<IMediaSession>[SessionCount];
        var path = Path.GetFullPath("unused-retirement-error-fixture.mp4");
        for (var index = 0; index < SessionCount; index++)
        {
            var request = new MediaOpenRequest(new Uri(path), (ulong)index + 1, MediaTransport.Pause, MediaMix.Default, 1, false, MediaResourceBudget.Default);
            sessions[index] = new(actor, request, path, new CancellationToken(true));
            openings[index] = sessions[index].Start().AsTask();
        }

        await Task.Run(() => actor.ReportRetirementFailure(laterError));
        var retirementError = await CaptureFailure(actor.DisposeAsync().AsTask());
        var actorRetired = actor.ActiveThreads == 0;
        var completedBeforeResult = true;
        var openingCancelled = true;
        foreach (var session in sessions)
        {
            var retirement = session.DisposeAsync();
            completedBeforeResult &= retirement.IsCompletedSuccessfully;
            await retirement.AsTask().WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }

        foreach (var opening in openings)
        {
            openingCancelled &= await CaptureFailure(opening) is OperationCanceledException;
        }

        var repeatedError = await CaptureFailure(actor.DisposeAsync().AsTask());
        actor.Wake();
        await Assert.That(ReferenceEquals(retirementError, firstError)).IsTrue();
        await Assert.That(ReferenceEquals(repeatedError, firstError)).IsTrue();
        await Assert.That(actorRetired && completedBeforeResult && openingCancelled).IsTrue();
        await Assert.That(actor.ActiveThreads).IsEqualTo(0);
    }

    /// <summary>Returns an actual asynchronous failure without replacing its object or allowing an unbounded wait.</summary>
    /// <param name="operation">The genuine actor/session operation.</param>
    /// <returns>The same thrown exception or null.</returns>
    private static async Task<Exception?> CaptureFailure(Task operation)
    {
        try
        {
            await operation.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }
}
