// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises reentrant acceptance completion without native GTK objects.</summary>
[NotInParallel]
public sealed class GtkFolderAcceptanceSessionTests
{
    /// <summary>The affirmative response.</summary>
    private const int Accept = 1;

    /// <summary>The session's pending-worker field.</summary>
    private const string PendingField = "_pending";

    /// <summary>Maximum time to wait for a validation worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A silent selection change cannot pair an old resolver with a newer guard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SilentSelectionChangeDoesNotValidateOlderSelection()
    {
        var root = Directory.CreateTempSubdirectory("rpf-acceptance-silent-");
        try
        {
            var oldFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "old")).FullName;
            var newFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "new")).FullName;
            var current = oldFolder;
            var entry = new GtkFolderNameEntry();
            entry.OnCapture = () =>
            {
                entry.OnCapture = null;
                current = newFolder;
            };

            using var session = new GtkFolderAcceptanceSession(0, entry, () => [current], false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(typeof(GtkFolderAcceptanceSession).GetField(PendingField, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)).IsNull();
            await Assert.That(session.CompleteResponse()).IsNull();
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
            await Assert.That(session.AcceptedSelection![0]).IsEqualTo(newFolder);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A silent entry change cannot be adopted as the resolver's original state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SilentEntryChangeDoesNotQueueOlderCapture()
    {
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-silent-entry-");
        try
        {
            var entry = new GtkFolderNameEntry { Text = "old" };
            entry.OnState = () =>
            {
                entry.OnState = null;
                entry.Text = "new";
            };

            using var session = new GtkFolderAcceptanceSession(0, entry, () => [folder.FullName], false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(typeof(GtkFolderAcceptanceSession).GetField(PendingField, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)).IsNull();
            await Assert.That(session.CompleteResponse()).IsNull();
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>A silent entry change during the selection read invalidates the observation.</summary>
    /// <param name="duringCompletion">Whether to change state during completion rather than capture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SelectionReadCannotHideSilentEntryChange(bool duringCompletion)
    {
        const int FinalCaptureRead = 2;
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-silent-read-");
        try
        {
            var entry = new GtkFolderNameEntry { Text = "old" };
            var reads = 0;
            var armed = false;
            List<string> Names()
            {
                reads++;
                if ((duringCompletion && armed) || (!duringCompletion && reads == FinalCaptureRead))
                {
                    armed = false;
                    entry.Text = "new";
                }

                return [folder.FullName];
            }

            using var session = new GtkFolderAcceptanceSession(0, entry, Names, false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            if (duringCompletion)
            {
                await Assert.That(WaitUntilReady(session)).IsTrue();
                armed = true;
            }

            await Assert.That(session.CompleteResponse()).IsNull();
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Navigation reconciliation may clear or replace the stale native selection with the current folder.</summary>
    /// <param name="reportFolder">Whether GTK reports the folder itself after clearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReconciledNavigationAcceptsClearedSelection(bool reportFolder)
    {
        var root = Directory.CreateTempSubdirectory("rpf-acceptance-navigation-");
        try
        {
            var oldFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "old")).FullName;
            var newFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "new")).FullName;
            var names = new List<string> { oldFolder };
            var entry = new GtkFolderNameEntry();
            entry.OnCapture = () =>
            {
                entry.Folder = newFolder;
                entry.Reconciled = true;
                entry.ResolvedName = newFolder;
                entry.Revision++;
                names = reportFolder ? [newFolder] : [];
            };

            using var session = new GtkFolderAcceptanceSession(0, entry, () => new(names), false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
            await Assert.That(session.AcceptedSelection![0]).IsEqualTo(newFolder);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A callback changing the revision during selection lookup invalidates completion.</summary>
    /// <param name="changeRevision">Whether the selection getter fires a callback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompletionRechecksRevisionAfterNativeReads(bool changeRevision)
    {
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-revision-");
        try
        {
            var entry = new GtkFolderNameEntry();
            var armed = false;
            List<string> Names()
            {
                if (armed && changeRevision)
                {
                    entry.Revision++;
                }

                return [folder.FullName];
            }

            using var session = new GtkFolderAcceptanceSession(0, entry, Names, false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            armed = true;
            var response = session.CompleteResponse();
            await Assert.That(response).IsEqualTo(changeRevision ? null : Accept);
            await Assert.That(session.AcceptedSelection is not null).IsEqualTo(!changeRevision);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>An older completion must not consume a probe installed by a nested response.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletionLeavesReentrantReplacementPending()
    {
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-nested-");
        try
        {
            var entry = new GtkFolderNameEntry();
            GtkFolderAcceptanceSession? session = null;
            var armed = false;
            var nested = false;
            List<string> Names()
            {
                if (armed && !nested)
                {
                    nested = true;
                    _ = session!.FilterResponse(Accept);
                    if (!WaitUntilReady(session))
                    {
                        throw new TimeoutException("The nested acceptance did not complete.");
                    }
                }

                return [folder.FullName];
            }

            using (session = new(0, entry, Names, false))
            {
                await Assert.That(session.FilterResponse(Accept)).IsFalse();
                await Assert.That(WaitUntilReady(session)).IsTrue();
                armed = true;
                await Assert.That(session.CompleteResponse()).IsNull();
                await Assert.That(nested).IsTrue();
                await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
                await Assert.That(session.AcceptedSelection![0]).IsEqualTo(folder.FullName);
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>A nested response during capture supersedes the older affirmative response.</summary>
    /// <param name="triggerRead">Which selection read triggers the nested response.</param>
    /// <param name="nestedAccept">Whether the nested response accepts rather than cancels.</param>
    /// <param name="captureFails">Whether the superseded capture subsequently fails.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, true, false)]
    [Arguments(1, false, false)]
    [Arguments(1, true, true)]
    [Arguments(1, false, true)]
    [Arguments(2, true, false)]
    [Arguments(2, false, false)]
    public async Task NestedResponseSupersedesInitialCapture(int triggerRead, bool nestedAccept, bool captureFails)
    {
        const int Cancel = -6;
        var root = Directory.CreateTempSubdirectory("rpf-acceptance-capture-");
        try
        {
            var outer = Directory.CreateDirectory(Path.Combine(root.FullName, "outer")).FullName;
            var inner = Directory.CreateDirectory(Path.Combine(root.FullName, "inner")).FullName;
            var entry = new GtkFolderNameEntry();
            GtkFolderAcceptanceSession? session = null;
            var nested = false;
            var nestedResult = false;
            var reads = 0;
            List<string> Names()
            {
                reads++;
                if (!nested && reads == triggerRead)
                {
                    nested = true;
                    nestedResult = session!.FilterResponse(nestedAccept ? Accept : Cancel);
                    if (captureFails)
                    {
                        entry.Failure = new ArgumentException("Superseded capture failed.");
                    }

                    return [outer];
                }

                return [nested ? inner : outer];
            }

            using (session = new(0, entry, Names, false))
            {
                await Assert.That(session.FilterResponse(Accept)).IsFalse();
                await Assert.That(nestedResult).IsEqualTo(!nestedAccept);
                if (!nestedAccept)
                {
                    await Assert.That(typeof(GtkFolderAcceptanceSession).GetField(PendingField, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)).IsNull();
                    await Assert.That(session.CompleteResponse()).IsNull();
                    return;
                }

                await Assert.That(WaitUntilReady(session)).IsTrue();
                await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
                await Assert.That(session.AcceptedSelection![0]).IsEqualTo(inner);
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A superseded capture failure cannot replace the result of a nested response.</summary>
    /// <param name="nestedAccept">Whether the nested response accepts rather than cancels.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SupersededCaptureFailureKeepsNestedResponse(bool nestedAccept)
    {
        const int Cancel = -6;
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-failure-");
        try
        {
            var entry = new GtkFolderNameEntry();
            using var session = new GtkFolderAcceptanceSession(0, entry, () => [folder.FullName], false);
            entry.OnCapture = () =>
            {
                entry.OnCapture = null;
                _ = session.FilterResponse(nestedAccept ? Accept : Cancel);
                throw new ArgumentException("Superseded capture failed.");
            };
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            if (!nestedAccept)
            {
                await Assert.That(session.CompleteResponse()).IsNull();
                return;
            }

            await Assert.That(WaitUntilReady(session)).IsTrue();
            await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
            await Assert.That(session.AcceptedSelection![0]).IsEqualTo(folder.FullName);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Cancellation or disposal invalidates an already completed worker.</summary>
    /// <param name="dispose">Whether to dispose instead of sending a cancel response.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancellationStopsPendingCompletion(bool dispose)
    {
        const int Cancel = -6;
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-cancel-");
        try
        {
            using var session = new GtkFolderAcceptanceSession(0, new GtkFolderNameEntry(), () => [folder.FullName], false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            if (dispose)
            {
                session.Dispose();
            }
            else
            {
                await Assert.That(session.FilterResponse(Cancel)).IsTrue();
            }

            await Assert.That(session.CompleteResponse()).IsNull();
            await Assert.That(session.AcceptedSelection).IsNull();
            if (!dispose)
            {
                await Assert.That(session.FilterResponse(Accept)).IsFalse();
                await Assert.That(WaitUntilReady(session)).IsTrue();
                await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Disposal during either chooser read prevents an older capture from queuing work.</summary>
    /// <param name="triggerRead">The read on which disposal occurs.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    public async Task DisposalDuringCapturePreventsNewWorker(int triggerRead)
    {
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-dispose-");
        try
        {
            GtkFolderAcceptanceSession? session = null;
            var reads = 0;
            List<string> Names()
            {
                reads++;
                if (reads == triggerRead)
                {
                    session!.Dispose();
                }

                return [folder.FullName];
            }

            using (session = new(0, new GtkFolderNameEntry(), Names, false))
            {
                await Assert.That(session.FilterResponse(Accept)).IsFalse();
                await Assert.That(reads).IsEqualTo(triggerRead);
                await Assert.That(typeof(GtkFolderAcceptanceSession).GetField(PendingField, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)).IsNull();
                await Assert.That(session.CompleteResponse()).IsNull();
                await Assert.That(session.FilterResponse(Accept)).IsFalse();
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Disposal within entry capture prevents subsequent chooser reads and worker creation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposalDuringEntryCaptureStopsTheResponse()
    {
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-dispose-entry-");
        try
        {
            var entry = new GtkFolderNameEntry();
            var reads = 0;
            List<string> Names()
            {
                reads++;
                return [folder.FullName];
            }

            using var session = new GtkFolderAcceptanceSession(0, entry, Names, false);
            entry.OnCapture = session.Dispose;
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(reads).IsEqualTo(1);
            await Assert.That(session.CompleteResponse()).IsNull();
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>A nested cancellation while checking completion cannot publish an accepted response.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancellationDuringCompletionStopsTheWorker()
    {
        const int Cancel = -6;
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-cancel-read-");
        try
        {
            GtkFolderAcceptanceSession? session = null;
            var armed = false;
            List<string> Names()
            {
                if (armed)
                {
                    armed = false;
                    _ = session!.FilterResponse(Cancel);
                }

                return [folder.FullName];
            }

            using (session = new(0, new GtkFolderNameEntry(), Names, false))
            {
                await Assert.That(session.FilterResponse(Accept)).IsFalse();
                await Assert.That(WaitUntilReady(session)).IsTrue();
                armed = true;
                await Assert.That(session.CompleteResponse()).IsNull();
                await Assert.That(session.AcceptedSelection).IsNull();
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>A changed selection during the initial read must be recaptured before validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialSelectionReadRecapturesAfterRevisionChange()
    {
        var root = Directory.CreateTempSubdirectory("rpf-acceptance-initial-read-");
        try
        {
            var oldPath = Directory.CreateDirectory(Path.Combine(root.FullName, "old")).FullName;
            var newPath = Directory.CreateDirectory(Path.Combine(root.FullName, "new")).FullName;
            var entry = new GtkFolderNameEntry();
            var reads = 0;
            List<string> Names()
            {
                reads++;
                if (reads == 1)
                {
                    entry.Revision++;
                    return [oldPath];
                }

                return [newPath];
            }

            using var session = new GtkFolderAcceptanceSession(0, entry, Names, false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
            await Assert.That(session.AcceptedSelection![0]).IsEqualTo(newPath);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Repeated revision changes do not start a worker and a later stable response can succeed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnstableInitialReadsAreBoundedAndRetryable()
    {
        const int MaxReads = 3;
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-unstable-");
        try
        {
            var entry = new GtkFolderNameEntry();
            var unstable = true;
            var reads = 0;
            List<string> Names()
            {
                reads++;
                if (unstable)
                {
                    entry.Revision++;
                }

                return [folder.FullName];
            }

            using var session = new GtkFolderAcceptanceSession(0, entry, Names, false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(reads).IsLessThanOrEqualTo(MaxReads);
            await Assert.That(typeof(GtkFolderAcceptanceSession).GetField(PendingField, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)).IsNull();
            unstable = false;
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
            await Assert.That(session.AcceptedSelection![0]).IsEqualTo(folder.FullName);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>A nested response while retrying an unstable read remains authoritative.</summary>
    /// <param name="nestedAccept">Whether the nested response accepts rather than cancels.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedResponseDuringSelectionRetrySupersedesOuter(bool nestedAccept)
    {
        const int Cancel = -6;
        const int RetryRead = 2;
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-retry-nested-");
        try
        {
            var entry = new GtkFolderNameEntry();
            GtkFolderAcceptanceSession? session = null;
            var reads = 0;
            List<string> Names()
            {
                reads++;
                if (reads == 1)
                {
                    entry.Revision++;
                }
                else if (reads == RetryRead)
                {
                    _ = session!.FilterResponse(nestedAccept ? Accept : Cancel);
                }

                return [folder.FullName];
            }

            using (session = new(0, entry, Names, false))
            {
                await Assert.That(session.FilterResponse(Accept)).IsFalse();
                if (!nestedAccept)
                {
                    await Assert.That(session.CompleteResponse()).IsNull();
                    return;
                }

                await Assert.That(WaitUntilReady(session)).IsTrue();
                await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
                await Assert.That(session.AcceptedSelection![0]).IsEqualTo(folder.FullName);
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>A callback during final state capture must not queue an already stale worker.</summary>
    /// <param name="changeDuringState">Whether to change during state instead of selection capture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FinalCaptureRevisionChangeDoesNotQueueWorker(bool changeDuringState)
    {
        const int FinalRead = 2;
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-final-read-");
        try
        {
            var entry = new GtkFolderNameEntry();
            var reads = 0;
            if (changeDuringState)
            {
                entry.OnState = () =>
                {
                    entry.OnState = null;
                    entry.Revision++;
                };
            }

            List<string> Names()
            {
                reads++;
                if (!changeDuringState && reads == FinalRead)
                {
                    entry.Revision++;
                }

                return [folder.FullName];
            }

            using var session = new GtkFolderAcceptanceSession(0, entry, Names, false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(typeof(GtkFolderAcceptanceSession).GetField(PendingField, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)).IsNull();
            await Assert.That(session.CompleteResponse()).IsNull();
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>A failure from a superseded entry revision must not dismiss the chooser.</summary>
    /// <param name="changeRevision">Whether the failure follows a revision change.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CaptureFailureHonorsRevisionChanges(bool changeRevision)
    {
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-stale-failure-");
        try
        {
            var entry = new GtkFolderNameEntry();
            using var session = new GtkFolderAcceptanceSession(0, entry, () => [folder.FullName], false);
            entry.OnCapture = () =>
            {
                entry.OnCapture = null;
                if (changeRevision)
                {
                    entry.Revision++;
                }

                throw new ArgumentException("Invalid captured path.");
            };
            await Assert.That(session.FilterResponse(Accept)).IsEqualTo(!changeRevision);
            await Assert.That(session.CompleteResponse()).IsNull();
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>A failure after a retry is compared with the revision of that individual read.</summary>
    /// <param name="changeBeforeFailure">Whether the failing read also changes the revision.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetryFailureUsesItsOwnObservedRevision(bool changeBeforeFailure)
    {
        const int FailingRead = 2;
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-retry-failure-");
        try
        {
            var entry = new GtkFolderNameEntry();
            var reads = 0;
            List<string> Names()
            {
                reads++;
                if (reads == 1 || (reads == FailingRead && changeBeforeFailure))
                {
                    entry.Revision++;
                }

                if (reads == FailingRead)
                {
                    throw new ArgumentException("Invalid current selection.");
                }

                return [folder.FullName];
            }

            using var session = new GtkFolderAcceptanceSession(0, entry, Names, false);
            await Assert.That(session.FilterResponse(Accept)).IsEqualTo(!changeBeforeFailure);
            await Assert.That(session.CompleteResponse()).IsNull();
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Harmless startup notifications retain an affirmative response for an unchanged typed name.</summary>
    /// <param name="reportFolder">Whether a late notification reports the current folder instead of an empty selection.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnchangedTypedIntentRetainsResponseAcrossStartupNotification(bool reportFolder)
    {
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-startup-");
        try
        {
            var entry = new GtkFolderNameEntry { Folder = folder.FullName, Text = "hint", ResolvedName = folder.FullName, EntryIntent = (0, 0, 0) };
            List<string> selected = [];
            using var session = new GtkFolderAcceptanceSession(0, entry, () => selected, false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            entry.Revision++;
            selected = reportFolder ? [folder.FullName] : [];
            await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
            await Assert.That(session.AcceptedSelection).IsNotNull();
            await Assert.That(session.AcceptedSelection!.Length).IsEqualTo(1);
            await Assert.That(session.AcceptedSelection[0]).IsEqualTo(folder.FullName);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Edits, meaningful selection, tree navigation and changed raw state still discard older acceptance.</summary>
    /// <param name="change">The independently changed intent or native observation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("edit")]
    [Arguments("selection")]
    [Arguments("tree")]
    [Arguments("native")]
    [Arguments("child")]
    [Arguments("text")]
    [Arguments("folder")]
    public async Task ChangedTypedIntentDiscardsResponse(string change)
    {
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-intent-");
        try
        {
            var entry = new GtkFolderNameEntry { Folder = folder.FullName, Text = "hint", ResolvedName = folder.FullName, EntryIntent = (0, 0, 0) };
            List<string> selected = [];
            using var session = new GtkFolderAcceptanceSession(0, entry, () => selected, false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            entry.Revision++;
            entry.EntryIntent = change switch
            {
                "edit" => (1, 0, 0),
                "selection" => (0, 1, 0),
                "tree" => (0, 0, 1),
                "native" => null,
                _ => (0, 0, 0),
            };
            if (change == "child")
            {
                selected = [Path.Combine(folder.FullName, "child")];
            }
            else if (change == "text")
            {
                entry.Text = "new hint";
            }
            else if (change == "folder")
            {
                entry.Folder = Path.Combine(folder.FullName, "other");
            }

            await Assert.That(session.CompleteResponse()).IsNull();
            await Assert.That(session.AcceptedSelection).IsNull();
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Waits until the session's current worker has published a result.</summary>
    /// <param name="session">The session under test.</param>
    /// <returns>Whether the worker completed in time.</returns>
    private static bool WaitUntilReady(GtkFolderAcceptanceSession session)
    {
        var pending = typeof(GtkFolderAcceptanceSession).GetField(PendingField, BindingFlags.Instance | BindingFlags.NonPublic)!;
        var gate = typeof(GtkFolderAcceptanceProbe).GetField("_gate", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var ready = typeof(GtkFolderAcceptanceProbe).GetField("_ready", BindingFlags.Instance | BindingFlags.NonPublic)!;
        return SpinWait.SpinUntil(
            () =>
            {
                var probe = pending.GetValue(session);
                if (probe is null)
                {
                    return false;
                }

                lock ((Lock)gate.GetValue(probe)!)
                {
                    return (bool)ready.GetValue(probe)!;
                }
            },
            Timeout);
    }
}
