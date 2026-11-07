// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks completion and panel hiding around a nested folder-dialog frame.</summary>
public sealed class FolderDialogCompletionTests
{
    /// <summary>Cleanup hides a synchronously completed sheet even if startup subsequently fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompletedDuringFailedStartIsHiddenWithoutCancellation()
    {
        var completion = new FolderDialogCompletion(static () => { });
        var cancels = 0;
        var hides = 0;
        completion.Complete(true);

        completion.Cleanup(true, () => cancels++, () => hides++);
        completion.Cleanup(true, () => cancels++, () => hides++);

        await Assert.That(cancels).IsEqualTo(0);
        await Assert.That(hides).IsEqualTo(1);
    }

    /// <summary>Incomplete started sheets are cancelled and hidden even when cancellation throws.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedCancellationStillHidesSheet()
    {
        var completion = new FolderDialogCompletion(static () => { });
        var expected = new InvalidOperationException("cancel failed");
        var hides = 0;

        var observed = await Assert.That(() => completion.Cleanup(true, () => throw expected, () => hides++))
            .Throws<InvalidOperationException>();

        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(hides).IsEqualTo(1);
    }

    /// <summary>A cancellation callback may synchronously complete the sheet before it is hidden.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationMayCompleteSynchronously()
    {
        var completion = new FolderDialogCompletion(static () => { });
        var cancels = 0;
        var hides = 0;
        void Cancel()
        {
            cancels++;
            completion.Complete(false);
        }

        completion.Cleanup(true, Cancel, () => hides++);
        var result = completion.Finish(() => hides++);

        await Assert.That(completion.Completed).IsTrue();
        await Assert.That(result).IsFalse();
        await Assert.That(cancels).IsEqualTo(1);
        await Assert.That(hides).IsEqualTo(1);
    }

    /// <summary>A finished or never-started sheet is not hidden or cancelled again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CleanupDoesNotRepeatOrStartNativeOperations()
    {
        var completion = new FolderDialogCompletion(static () => { });
        var hides = 0;
        var cancels = 0;
        completion.Cleanup(false, () => cancels++, () => hides++);
        completion.Complete(true);
        var result = completion.Finish(() => hides++);
        completion.Cleanup(true, () => cancels++, () => hides++);

        await Assert.That(result).IsTrue();
        await Assert.That(hides).IsEqualTo(1);
        await Assert.That(cancels).IsEqualTo(0);
    }

    /// <summary>The first result stops the frame, then finishing hides the panel and returns that result.</summary>
    /// <param name="accepted">The native completion result.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompletionStopsFrameBeforeHidingAndReturnsResult(bool accepted)
    {
        var events = new List<string>();
        var completion = new FolderDialogCompletion(() => events.Add("stop"));

        completion.Complete(accepted);
        events.Add("finish");
        var result = completion.Finish(() => events.Add("hide"));
        events.Add("returned");

        await Assert.That(completion.Completed).IsTrue();
        await Assert.That(result).IsEqualTo(accepted);
        await Assert.That(string.Join(",", events)).IsEqualTo("stop,finish,hide,returned");
    }

    /// <summary>A synchronous callback publishes its result before stopping the frame.</summary>
    /// <param name="accepted">The native completion result.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SynchronousCompletionPublishesResultBeforeStoppingFrame(bool accepted)
    {
        FolderDialogCompletion? completion = null;
        var observedCompleted = false;
        var observedResult = false;
        var hideCount = 0;
        completion = new(() =>
        {
            observedCompleted = completion!.Completed;
            observedResult = completion.Finish(() => hideCount++);
        });

        completion.Complete(accepted);

        await Assert.That(observedCompleted).IsTrue();
        await Assert.That(observedResult).IsEqualTo(accepted);
        await Assert.That(hideCount).IsEqualTo(1);
    }

    /// <summary>Subsequent native callbacks cannot change the result or stop the frame again.</summary>
    /// <param name="accepted">The first native completion result.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DuplicateCompletionKeepsFirstResult(bool accepted)
    {
        var stopCount = 0;
        var completion = new FolderDialogCompletion(() => stopCount++);

        completion.Complete(accepted);
        completion.Complete(!accepted);
        var result = completion.Finish(static () => { });

        await Assert.That(stopCount).IsEqualTo(1);
        await Assert.That(result).IsEqualTo(accepted);
    }

    /// <summary>An incomplete dialog returns false without hiding or stopping the frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IncompleteDialogDoesNotHide()
    {
        var stopCount = 0;
        var hideCount = 0;
        var completion = new FolderDialogCompletion(() => stopCount++);

        var result = completion.Finish(() => hideCount++);

        await Assert.That(completion.Completed).IsFalse();
        await Assert.That(result).IsFalse();
        await Assert.That(stopCount).IsEqualTo(0);
        await Assert.That(hideCount).IsEqualTo(0);
    }

    /// <summary>Failure to hide a completed panel propagates to the caller.</summary>
    /// <param name="accepted">The native completion result.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HideFailurePropagates(bool accepted)
    {
        var completion = new FolderDialogCompletion(static () => { });
        completion.Complete(accepted);

        await Assert.That(() => completion.Finish(static () => throw new InvalidOperationException("hide failed"))).Throws<InvalidOperationException>();
    }
}
