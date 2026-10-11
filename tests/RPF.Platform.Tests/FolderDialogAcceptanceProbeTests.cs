// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks detached selection validation and stale-result detection.</summary>
[NotInParallel]
public sealed class FolderDialogAcceptanceProbeTests
{
    /// <summary>The original entry text.</summary>
    private const string Initial = "initial";

    /// <summary>The captured folder name.</summary>
    private const string Folder = "folder";

    /// <summary>The selected child name.</summary>
    private const string Child = "child";

    /// <summary>A later owner-thread state generation.</summary>
    private const int NextRevision = 2;

    /// <summary>The number of acceptance workers to occupy.</summary>
    private const int WorkerCount = 2;

    /// <summary>Bounds worker coordination.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Captured state and selection remain detached and every relevant change invalidates them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SnapshotRejectsChangedInputs()
    {
        var state = new FolderDialogNameState(Initial, Folder);
        string[] selection = ["one", "two"];
        var snapshot = new FolderDialogAcceptanceSnapshot(state, Folder, selection, Initial, 1);
        selection[0] = "changed";
        state.EntryChanged("later");
        await Assert.That(snapshot.State.Text).IsEqualTo(Initial);
        await Assert.That(snapshot.Matches(Folder, ["one", "two"], Initial, 1)).IsTrue();
        await Assert.That(snapshot.Matches("other", ["one", "two"], Initial, 1)).IsFalse();
        await Assert.That(snapshot.Matches(Folder, ["two", "one"], Initial, 1)).IsFalse();
        await Assert.That(snapshot.Matches(Folder, ["one", "two"], "later", 1)).IsFalse();
        await Assert.That(snapshot.Matches(Folder, ["one", "two"], Initial, NextRevision)).IsFalse();
    }

    /// <summary>A detached acceptance keeps the known previous selection from replacing the navigated folder.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DetachedAcceptanceIgnoresKnownStaleUnresolvedSelection()
    {
        var root = Directory.CreateTempSubdirectory("rpf-cocoa-stale-");
        try
        {
            var old = Directory.CreateDirectory(Path.Combine(root.FullName, Child));
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, Folder));
            var state = new FolderDialogNameState(string.Empty, root.FullName, trackStaleSelection: true);
            state.SelectionChanged(root.FullName, [old.FullName]);
            state.FolderChanged(current.FullName);
            var snapshot = new FolderDialogAcceptanceSnapshot(state, current.FullName, [old.FullName], state.Text, 1);
            using var probe = new FolderDialogAcceptanceProbe(
                cancelled =>
                {
                    var valid = snapshot.State.TryResolveCancellable(snapshot.Folder, snapshot.Selection, cancelled, out var paths);
                    return (valid, paths);
                },
                false);
            var validResult = false;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out validResult, out names), Timeout)).IsTrue();
            await Assert.That(validResult).IsTrue();
            await Assert.That(names.Length).IsEqualTo(1);
            await Assert.That(names[0]).IsEqualTo(current.FullName);
            await Assert.That(state.Text).IsEqualTo(Folder);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A detached initial acceptance can resolve a native alias target outside the displayed folder.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DetachedAcceptanceRecognizesInitialResolvedAliasTarget()
    {
        var root = Directory.CreateTempSubdirectory("rpf-cocoa-alias-");
        try
        {
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, Folder));
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, Child));
            var state = new FolderDialogNameState(string.Empty, current.FullName, allowResolvedInitialSelection: true);
            var snapshot = new FolderDialogAcceptanceSnapshot(state, current.FullName, [target.FullName], state.Text, 1);
            using var probe = new FolderDialogAcceptanceProbe(
                cancelled =>
                {
                    var valid = snapshot.State.TryResolveCancellable(snapshot.Folder, snapshot.Selection, cancelled, out var paths);
                    return (valid, paths);
                },
                false);
            var validResult = false;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out validResult, out names), Timeout)).IsTrue();
            await Assert.That(validResult).IsTrue();
            await Assert.That(names.Length).IsEqualTo(1);
            await Assert.That(names[0]).IsEqualTo(target.FullName);
            await Assert.That(state.Text).IsEqualTo(string.Empty);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Detached acceptance preserves an initial selection containing the current folder and another target.</summary>
    /// <param name="external">Whether the other target is outside the current folder.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task DetachedAcceptanceKeepsMixedInitialResolvedSelection(bool external)
    {
        const int ExpectedCount = 2;
        var root = Directory.CreateTempSubdirectory("rpf-cocoa-mixed-");
        try
        {
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, Folder));
            var target = Directory.CreateDirectory(Path.Combine(external ? root.FullName : current.FullName, Child));
            var state = new FolderDialogNameState(string.Empty, current.FullName, multiselect: true, allowResolvedInitialSelection: external);
            var snapshot = new FolderDialogAcceptanceSnapshot(state, current.FullName, [current.FullName, target.FullName], state.Text, 1);
            using var probe = new FolderDialogAcceptanceProbe(
                cancelled =>
                {
                    var valid = snapshot.State.TryResolveCancellable(snapshot.Folder, snapshot.Selection, cancelled, out var paths);
                    return (valid, paths);
                },
                false);
            var validResult = false;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out validResult, out names), Timeout)).IsTrue();
            await Assert.That(validResult).IsTrue();
            await Assert.That(names.Length).IsEqualTo(ExpectedCount);
            await Assert.That(names[0]).IsEqualTo(current.FullName);
            await Assert.That(names[1]).IsEqualTo(target.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Validation resolves a detached typed name without changing the live state.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DetachedStateResolvesExistingFolder()
    {
        var root = Directory.CreateTempSubdirectory("rpf-cocoa-accept-");
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, Child));
            var state = new FolderDialogNameState(Child, root.FullName);
            var snapshot = new FolderDialogAcceptanceSnapshot(state, root.FullName, [], Child, 0);
            using var probe = new FolderDialogAcceptanceProbe(
                cancelled =>
                {
                    var valid = snapshot.State.TryResolveCancellable(snapshot.Folder, snapshot.Selection, cancelled, out var paths);
                    return (valid, paths);
                },
                false);
            var validResult = false;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out validResult, out names), Timeout)).IsTrue();
            await Assert.That(validResult).IsTrue();
            await Assert.That(names.Length).IsEqualTo(1);
            await Assert.That(names[0]).IsEqualTo(child.FullName);
            await Assert.That(state.Text).IsEqualTo(Child);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Invalid results retain detached reconciliation without mutating live state.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InvalidSelectionRetainsDetachedReconciliation()
    {
        var root = Directory.CreateTempSubdirectory("rpf-cocoa-invalid-");
        try
        {
            var navigated = Directory.CreateDirectory(Path.Combine(root.FullName, "navigated"));
            var missing = Path.Combine(navigated.FullName, "missing");
            var state = new FolderDialogNameState(Initial, root.FullName);
            var snapshot = new FolderDialogAcceptanceSnapshot(state, navigated.FullName, [missing], Initial, 0);
            using var probe = new FolderDialogAcceptanceProbe(
                cancelled =>
                {
                    var valid = snapshot.State.TryResolveCancellable(snapshot.Folder, snapshot.Selection, cancelled, out var paths);
                    return (valid, paths);
                },
                false);
            var validResult = true;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out validResult, out names), Timeout)).IsTrue();
            await Assert.That(validResult).IsFalse();
            await Assert.That(names.Length).IsEqualTo(0);
            await Assert.That(snapshot.State.Text).IsEqualTo("missing");
            await Assert.That(state.Text).IsEqualTo(Initial);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A disposed running read drops late errors and never starts link resolution.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisposedReadDropsLateFailure()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var exited = new ManualResetEventSlim();
        var linkCalls = 0;
        using var probe = new FolderDialogAcceptanceProbe(
            cancelled =>
            {
                _ = cancelled;
                entered.Set();
                _ = release.Wait(Timeout);
                exited.Set();
                throw new IOException("late validation failure");
            },
            true,
            (_, _, _) => Interlocked.Increment(ref linkCalls));
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            probe.Dispose();
            release.Set();
            await Assert.That(exited.Wait(Timeout)).IsTrue();
            await Assert.That(probe.TryTake(out _, out _)).IsFalse();
            await Assert.That(linkCalls).IsEqualTo(0);
        }
        finally
        {
            release.Set();
        }
    }

    /// <summary>Disposal removes pending validation before a worker is available.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task QueuedValidationIsRemovedOnDispose()
    {
        using var entered = new CountdownEvent(WorkerCount);
        using var release = new ManualResetEventSlim();
        using var drained = new ManualResetEventSlim();
        var calls = 0;
        void Block()
        {
            _ = entered.Signal();
            _ = release.Wait(Timeout);
        }

        var first = GtkFolderAcceptanceExecutor.Enqueue(Block);
        var second = GtkFolderAcceptanceExecutor.Enqueue(Block);
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            using var probe = new FolderDialogAcceptanceProbe(
                cancelled =>
                {
                    _ = cancelled;
                    _ = Interlocked.Increment(ref calls);
                    return (true, []);
                },
                false);
            probe.Dispose();
            _ = GtkFolderAcceptanceExecutor.Enqueue(drained.Set);
            release.Set();
            await Assert.That(drained.Wait(Timeout)).IsTrue();
            await Assert.That(calls).IsEqualTo(0);
            await Assert.That(probe.TryTake(out _, out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = first.Cancel();
            _ = second.Cancel();
        }
    }

    /// <summary>Worker errors reach the consumer instead of terminating a worker.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WorkerFailureIsDelivered()
    {
        var expected = new IOException("validation failed");
        using var probe = new FolderDialogAcceptanceProbe(_ => throw expected, false);
        Exception? observed = null;
        var finished = SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    return probe.TryTake(out _, out _);
                }
                catch (IOException exception)
                {
                    observed = exception;
                    return true;
                }
            },
            Timeout);
        await Assert.That(finished).IsTrue();
        await Assert.That(observed).IsSameReferenceAs(expected);
    }

    /// <summary>Cancellation is observed before detached validation and link lookup.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancellationStopsStateAndLinkResolution()
    {
        var state = new FolderDialogNameState("name", Folder);
        await Assert.That(() => state.TryResolveCancellable(Folder, [], static () => true, out _)).Throws<OperationCanceledException>();
        await Assert.That(static () => FolderDialogSelection.ResolveLinksCancellable([Folder], true, static () => true)).Throws<OperationCanceledException>();
    }

    /// <summary>Cancellation after the last existence check discards found and missing selections.</summary>
    /// <param name="exists">Whether the selected directory exists.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancellationAfterFinalSelectionExistenceCheck(bool exists)
    {
        const int CancelAfterExistence = 2;
        var root = Directory.CreateTempSubdirectory("rpf-cocoa-final-cancel-");
        try
        {
            var path = exists ? root.FullName : Path.Combine(root.FullName, "absent-folder");
            var checks = 0;
            bool IsCancelled()
            {
                checks++;
                return checks == CancelAfterExistence;
            }

            await Assert.That(() => FolderDialogSelection.ResolveLinksCancellable([path], true, IsCancelled)).Throws<OperationCanceledException>();
            await Assert.That(checks).IsEqualTo(CancelAfterExistence);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Cancellation during an observed selection lookup leaves the entry unchanged.</summary>
    /// <param name="exists">Whether the selected directory exists.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CancellationAfterObservedSelectionLookupPreservesEntry(bool exists)
    {
        const int CancelAfterLookup = 3;
        var root = Directory.CreateTempSubdirectory("rpf-observed-cancel-");
        try
        {
            var selected = Path.Combine(root.FullName, Child);
            if (exists)
            {
                _ = Directory.CreateDirectory(selected);
            }

            var state = new FolderDialogNameState(Initial, root.FullName);
            var checks = 0;
            bool IsCancelled()
            {
                checks++;
                return checks == CancelAfterLookup;
            }

            await Assert.That(() => state.TryResolveCancellable(root.FullName, [selected], IsCancelled, out _))
                .Throws<OperationCanceledException>();
            await Assert.That(checks).IsEqualTo(CancelAfterLookup);
            await Assert.That(state.Text).IsEqualTo(Initial);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Abandoned validation stops between selected paths.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancellationStopsBetweenNativeSelections()
    {
        const int CancelAtCheck = 3;
        var root = Directory.CreateTempSubdirectory("rpf-cocoa-cancel-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first"));
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "second"));
            var state = new FolderDialogNameState(Initial, root.FullName, multiselect: true);
            var checks = 0;
            bool IsCancelled()
            {
                checks++;
                return checks == CancelAtCheck;
            }

            await Assert.That(() => state.TryResolveCancellable(root.FullName, [first.FullName, second.FullName], IsCancelled, out _))
                .Throws<OperationCanceledException>();
            await Assert.That(checks).IsEqualTo(CancelAtCheck);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
