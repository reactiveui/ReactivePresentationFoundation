// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks deferred acceptance while a tree navigation is outstanding.</summary>
[NotInParallel]
public sealed partial class GtkFolderAcceptanceTreeNavigationTests
{
    /// <summary>The maximum number of validation polls.</summary>
    private const int MaximumPolls = 500;

    /// <summary>The delay between validation polls in milliseconds.</summary>
    private const int PollInterval = 10;

    /// <summary>The native cancel response.</summary>
    private const int Cancel = -6;

    /// <summary>A confirmed navigation retries the affirmative response against its new folder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommittedNavigationRetriesAcceptance()
    {
        var folder = Directory.CreateTempSubdirectory("rpf-tree-accept-");
        try
        {
            var entry = new GtkFolderNameEntry { Folder = folder.FullName, TreeNavigation = (folder.FullName, 0, 0, 0) };
            using var session = new GtkFolderAcceptanceSession(0, entry, () => [folder.FullName], false);
            await Assert.That(session.FilterResponse(1)).IsFalse();
            await Assert.That(session.CompleteResponse()).IsNull();
            entry.TreeCommitted = true;
            await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
            await Assert.That(session.AcceptedSelection!.SequenceEqual([folder.FullName], StringComparer.Ordinal)).IsTrue();
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>A response started during tree replay owns the result instead of the earlier response.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantResponseDuringTreeReplayPublishesOnlyReplacement()
    {
        var root = Directory.CreateTempSubdirectory("rpf-tree-reentrant-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var replacement = Directory.CreateDirectory(Path.Combine(root.FullName, "replacement")).FullName;
            var selected = first;
            var entry = new GtkFolderNameEntry { Folder = first, TreeNavigation = (first, 1, 0, 0) };
            using var session = new GtkFolderAcceptanceSession(0, entry, () => [selected], false);
            await Assert.That(session.FilterResponse(1)).IsFalse();
            var invoked = false;
            entry.OnCapture = () =>
            {
                entry.OnCapture = null;
                invoked = true;
                entry.TreeNavigation = null;
                entry.TreeCommitted = false;
                entry.Folder = replacement;
                entry.Revision++;
                selected = replacement;
                _ = session.FilterResponse(1);
            };
            entry.TreeCommitted = true;
            await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
            await Assert.That(invoked).IsTrue();
            await Assert.That(session.AcceptedSelection!.SequenceEqual([replacement], StringComparer.Ordinal)).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Cancellation or disposal during tree replay prevents the old response from completing.</summary>
    /// <param name="dispose">Whether to dispose instead of cancelling the session.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantCancellationDuringTreeReplayDiscardsOldResponse(bool dispose)
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { Folder = path, TreeNavigation = (path, 1, 0, 0) };
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        var invoked = false;
        entry.OnCapture = () =>
        {
            entry.OnCapture = null;
            invoked = true;
            if (dispose)
            {
                session.Dispose();
            }
            else
            {
                _ = session.FilterResponse(Cancel);
            }
        };
        entry.TreeCommitted = true;
        for (var attempt = 0; attempt < MaximumPolls && !invoked; attempt++)
        {
            await Assert.That(session.CompleteResponse()).IsNull();
            await Task.Delay(PollInterval);
        }

        await Assert.That(invoked).IsTrue();
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(session.AcceptedSelection).IsNull();
    }

    /// <summary>A missing tree target completes as invalid without accepting the old folder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingNavigationTargetDoesNotAcceptPreviousFolder()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var entry = new GtkFolderNameEntry { TreeNavigation = (path, 0, 0, 0) };
        using var session = new GtkFolderAcceptanceSession(0, entry, static () => [Path.GetTempPath()], false);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
        await Assert.That(session.AcceptedSelection).IsNull();
    }

    /// <summary>Retiring an invalid tree request preserves a response started by the tree callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantResponseSurvivesInvalidTreeRetirement()
    {
        var oldFolder = Path.GetTempPath();
        var missing = Path.Combine(oldFolder, Guid.NewGuid().ToString("N"));
        var entry = new GtkFolderNameEntry { Folder = oldFolder, TreeNavigation = (missing, 0, 0, 0) };
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [oldFolder], false);
        entry.OnTreeCancel = () => _ = session.FilterResponse(1);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
        await Assert.That(session.AcceptedSelection!.SequenceEqual([oldFolder], StringComparer.Ordinal)).IsTrue();
    }

    /// <summary>A later tree request or edit discards the earlier affirmative response.</summary>
    /// <param name="edit">Whether the later input is an edit rather than another tree request.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SupersedingInputCancelsDeferredResponse(bool edit)
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { TreeNavigation = (path, 0, 0, 0) };
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        entry.TreeNavigation = edit ? (path, 0, 1, 0) : (path, 1, 0, 0);
        entry.TreeCommitted = true;
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(session.AcceptedSelection).IsNull();
    }

    /// <summary>A newer native selection invalidates a deferred tree response.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewSelectionCancelsDeferredResponse()
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { TreeNavigation = (path, 0, 0, 0) };
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        entry.TreeNavigation = (path, 0, 0, 1);
        entry.TreeCommitted = true;
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(session.AcceptedSelection).IsNull();
    }

    /// <summary>A negative response cancels deferred tree validation immediately.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancelEndsDeferredResponse()
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { TreeNavigation = (path, 0, 0, 0) };
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        await Assert.That(session.FilterResponse(Cancel)).IsTrue();
        entry.TreeCommitted = true;
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(session.AcceptedSelection).IsNull();
    }

    /// <summary>A tree request starting during entry capture defers the same response.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TreeRequestDuringCaptureDefersAcceptance()
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { Folder = path };
        entry.OnCapture = () =>
        {
            entry.OnCapture = null;
            entry.Revision++;
            entry.TreeNavigation = (path, 1, 0, 0);
        };
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        await Assert.That(session.CompleteResponse()).IsNull();
        entry.TreeCommitted = true;
        await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
        await Assert.That(session.AcceptedSelection!.SequenceEqual([path], StringComparer.Ordinal)).IsTrue();
    }

    /// <summary>A tree request invalidates an ordinary worker captured before the click.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TreeRequestInvalidatesEarlierWorker()
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { Folder = path };
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        entry.Revision++;
        entry.TreeNavigation = (path, 1, 0, 0);
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(session.AcceptedSelection).IsNull();
    }

    /// <summary>A harmless GTK model notification does not discard a confirmed tree replay.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HarmlessNotificationDoesNotCancelConfirmedTreeReplay()
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { Folder = path, Text = string.Empty, ResolvedName = path, TreeNavigation = (path, 1, 0, 0) };
        var names = new List<string>();
        using var session = new GtkFolderAcceptanceSession(0, entry, () => new(names), false);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        entry.TreeCommitted = true;
        await Assert.That(await WaitForReplayAsync(session)).IsTrue();
        entry.Revision++;
        names.Add(path);
        await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
        await Assert.That(session.AcceptedSelection!.SequenceEqual([path], StringComparer.Ordinal)).IsTrue();
    }

    /// <summary>A stale old-folder selection and an empty selection are equivalent during replay.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StaleSelectionCanClearDuringConfirmedTreeReplay()
    {
        var path = Path.GetTempPath();
        var oldChild = Path.Combine(path, "previous-child");
        var entry = new GtkFolderNameEntry
        {
            Folder = path,
            Text = string.Empty,
            ResolvedName = path,
            TreeNavigation = (path, 1, 0, 0),
            StaleTreeSelection = { oldChild },
        };
        var names = new List<string> { oldChild };
        using var session = new GtkFolderAcceptanceSession(0, entry, () => new(names), false);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        entry.TreeCommitted = true;
        await Assert.That(await WaitForReplayAsync(session)).IsTrue();
        names.Clear();
        entry.Revision++;
        await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
        await Assert.That(session.AcceptedSelection!.SequenceEqual([path], StringComparer.Ordinal)).IsTrue();
    }

    /// <summary>A stale selection cleared during replay capture does not lose the response.</summary>
    /// <param name="alreadyCommitted">Whether the tree request committed before the response.</param>
    /// <param name="reverse">Whether the stale selection appears instead of clearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task StaleSelectionCanClearDuringTreeCapture(bool alreadyCommitted, bool reverse)
    {
        var path = Path.GetTempPath();
        var oldChild = Path.Combine(path, "previous-child");
        var names = reverse ? new List<string>() : [oldChild];
        var entry = new GtkFolderNameEntry
        {
            Folder = path,
            Text = string.Empty,
            ResolvedName = path,
            TreeNavigation = (path, 1, 0, 0),
            StaleTreeSelection = { oldChild },
            TreeCommitted = alreadyCommitted,
        };
        entry.OnCapture = () =>
        {
            entry.OnCapture = null;
            if (reverse)
            {
                names.Add(oldChild);
            }
            else
            {
                names.Clear();
            }

            entry.Revision++;
        };
        using var session = new GtkFolderAcceptanceSession(0, entry, () => new(names), false);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        entry.TreeCommitted = true;
        await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
        await Assert.That(session.AcceptedSelection!.SequenceEqual([path], StringComparer.Ordinal)).IsTrue();
    }

    /// <summary>A navigation that never signals is retired, allowing a fresh submission.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnreportedNavigationExpires()
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { Folder = path, TreeNavigation = (path, 1, 0, 0) };
        var validation = new DeferredTreeValidation();
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false, validation.GetTimestamp, validation.CreateProbe);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        validation.Advance(ExpiredNavigationDelay);
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(entry.TreeNavigation).IsNotNull();
        validation.Complete();
        await Assert.That(session.CompleteResponse()).IsNull();
        validation.Advance(UnexpiredNavigationDelay);
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(entry.TreeNavigation).IsNotNull();
        validation.Advance(TimeSpan.FromSeconds(1));
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(entry.TreeNavigation).IsNull();
        await Assert.That(session.FilterResponse(1)).IsFalse();
        await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
    }

    /// <summary>Polls a session until validation completes or the test deadline expires.</summary>
    /// <param name="session">The active acceptance session.</param>
    /// <returns>The completed response, if any.</returns>
    private static async Task<int?> CompleteAsync(GtkFolderAcceptanceSession session)
    {
        for (var attempt = 0; attempt < MaximumPolls; attempt++)
        {
            if (session.CompleteResponse() is int result)
            {
                return result;
            }

            await Task.Delay(PollInterval);
        }

        return null;
    }

    /// <summary>Checks whether the ordinary acceptance worker has been started.</summary>
    /// <param name="session">The acceptance session.</param>
    /// <returns>Whether the worker exists.</returns>
    private static async Task<bool> WaitForReplayAsync(GtkFolderAcceptanceSession session)
    {
        var field = typeof(GtkFolderAcceptanceSession).GetField("_pending", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        for (var attempt = 0; attempt < MaximumPolls; attempt++)
        {
            _ = session.CompleteResponse();
            if (field.GetValue(session) is not null)
            {
                return true;
            }

            await Task.Delay(PollInterval);
        }

        return false;
    }
}
