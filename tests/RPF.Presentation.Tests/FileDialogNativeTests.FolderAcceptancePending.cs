// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The cancellation case.</summary>
    private const string PendingCancel = "cancel";

    /// <summary>The entry edit case.</summary>
    private const string PendingEdit = "edit";

    /// <summary>The navigation case.</summary>
    private const string PendingNavigate = "navigate";

    /// <summary>The native entry text setter.</summary>
    private const string EntrySetterName = "SetEntryText";

    /// <summary>Checks cancellation and invalidation while production acceptance workers are occupied.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedPendingAcceptance()
    {
        var root = Directory.CreateTempSubdirectory("rpf-pending-acceptance-");
        try
        {
            await VerifyQueuedCancelBeforeReadyAcceptance(root.FullName);
            await VerifyNestedIterationCancellation(root.FullName);
            await VerifyLoopCompletionFailure(root.FullName);
            await VerifyQueuedKeyboardCancelBeforeReadyAcceptance(root.FullName);
            await VerifyAcceptanceWithRepeatingIdle(root.FullName);
            foreach (var change in new[] { PendingCancel, PendingEdit, PendingNavigate })
            {
                var observed = ExercisePendingAcceptance(root.FullName, change);
                await Assert.That(observed.Result).IsFalse();
                await Assert.That(observed.Queued).IsTrue();
                await Assert.That(observed.Events).IsEqualTo(0);
                await Assert.That(observed.ResponsiveTicks >= BlockedResponsiveTicks).IsTrue();
                await Assert.That(observed.WorkersFinished).IsTrue();
                await Assert.That(observed.TimedOut).IsFalse();
                await Assert.That(observed.Preserved).IsTrue();
            }

            var retry = RunOnGtkWorker(() => ExercisePendingReselect(root.FullName));
            await Assert.That(retry.Queued).IsTrue();
            await Assert.That(retry.Replaced).IsTrue();
            await Assert.That(retry.SameRevision).IsTrue();
            await Assert.That(retry.Accepted).IsTrue();
            await Assert.That(retry.Selected).IsEqualTo(retry.Expected);
            await Assert.That(retry.Events).IsEqualTo(1);
            await Assert.That(retry.WorkersFinished).IsTrue();
            await Assert.That(retry.TimedOut).IsFalse();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Submits the same native selection twice while acceptance workers are blocked.</summary>
    /// <param name="root">The fixture root.</param>
    /// <returns>The queue and accepted selection observations.</returns>
    private static (bool Queued, bool Replaced, bool SameRevision, bool Accepted, string Selected, string Expected, int Events, bool WorkersFinished, bool TimedOut)
        ExercisePendingReselect(string root)
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "reselect")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, "child")).FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false };
        var events = 0;
        dialog.FolderOk += (_, _) => events++;
        using var backend = CreateBackend(dialog);
        var entry = Backend.GetField("_folderNameEntry", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        using var gate = new PendingAcceptanceGate();
        var driver = new PendingReselectDriver(folder, child, entry, gate);
        bool shown;
        try
        {
            gate.Start();
            shown = Drive(() => (bool)InvokeBackend(backend, "Show")!, driver.Tick);
        }
        finally
        {
            gate.Release();
        }

        var finished = gate.WaitForWorkers();
        var names = (string[])Backend.GetProperty("FileNames", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var accept = typeof(OpenFolderDialog).GetMethod("TryAccept", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var accepted = shown && (bool)accept.Invoke(dialog, [names])!;
        return (driver.Queued, driver.Replaced, driver.SameRevision, accepted, dialog.FolderName, child, events, finished, gate.TimedOut);
    }

    /// <summary>Occupies production workers while driving one real chooser.</summary>
    /// <param name="root">The fixture root.</param>
    /// <param name="change">The invalidating interaction.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, bool Queued, int Events, int ResponsiveTicks, bool WorkersFinished, bool TimedOut, bool Preserved) ExercisePendingAcceptance(string root, string change)
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, change)).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, "child")).FullName;
        var previous = Directory.CreateDirectory(Path.Combine(folder, "previous")).FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = folder, FolderName = previous, AddToRecent = false };
        var events = 0;
        dialog.FolderOk += (_, _) => events++;
        using var gate = new PendingAcceptanceGate();
        var driver = new PendingAcceptanceDriver(folder, child, previous, change, gate);
        bool? result;
        try
        {
            gate.Start();
            result = Drive(() => dialog.ShowDialog(), driver.Tick);
        }
        finally
        {
            gate.Release();
        }

        var finished = gate.WaitForWorkers();
        return (result, driver.Queued, events, driver.ResponsiveTicks, finished, gate.TimedOut, dialog.FolderName == previous);
    }

    /// <summary>Submits twice without changing the entry revision.</summary>
    /// <param name="folder">The initial folder.</param>
    /// <param name="child">The requested child.</param>
    /// <param name="entry">The managed folder entry.</param>
    /// <param name="gate">The blocked acceptance workers.</param>
    private sealed class PendingReselectDriver(string folder, string child, object entry, PendingAcceptanceGate gate)
    {
        /// <summary>Whether the first Select was clicked.</summary>
        private bool _clicked;

        /// <summary>Gets whether the first operation was queued.</summary>
        public bool Queued { get; private set; }

        /// <summary>Gets whether the second operation replaced the first.</summary>
        public bool Replaced { get; private set; }

        /// <summary>Gets whether the entry revision stayed unchanged.</summary>
        public bool SameRevision { get; private set; }

        /// <summary>Drives the chooser on its owner thread.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether a validation message is visible.</param>
        /// <param name="tick">The automation tick.</param>
        public void Tick(nint window, bool message, int tick)
        {
            if (message)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (!_clicked)
            {
                var nativeEntry = FindFolderNameEntry(window);
                if (tick < SelectionTick || nativeEntry == 0 || CurrentFolder(window) != folder)
                {
                    return;
                }

                _ = Call(EntrySetterName, nativeEntry, child);
                _clicked = true;
                ClickFolderSelect(window);
                return;
            }

            if (Queued || gate.PendingTicket is not { } first)
            {
                return;
            }

            Queued = true;
            var revision = entry.GetType().GetProperty("Revision", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var before = (long)revision.GetValue(entry)!;
            ClickFolderSelect(window);
            SameRevision = before == (long)revision.GetValue(entry)!;
            var second = gate.PendingTicket;
            Replaced = second is not null && !ReferenceEquals(first, second);
            gate.Drain();
        }
    }

    /// <summary>Controls the production executor through framework reflection.</summary>
    private sealed class PendingAcceptanceGate : IDisposable
    {
        /// <summary>The production acceptance concurrency.</summary>
        private const int WorkerCount = 2;

        /// <summary>The production executor type, never the test project's linked copy.</summary>
        private readonly Type _executor = typeof(FileDialog).Assembly.GetType("Microsoft.Win32.GtkFolderAcceptanceExecutor", throwOnError: true)!;

        /// <summary>The occupied-worker barrier.</summary>
        private readonly CountdownEvent _started = new(WorkerCount);

        /// <summary>The worker completion barrier.</summary>
        private readonly CountdownEvent _finished = new(WorkerCount);

        /// <summary>The controlled worker release.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>The queue drain marker.</summary>
        private readonly ManualResetEventSlim _drained = new();

        /// <summary>The watchdog observation.</summary>
        private int _timedOut;

        /// <summary>Whether a drain marker was submitted.</summary>
        private bool _drainRequested;

        /// <summary>Gets whether the watchdog expired.</summary>
        public bool TimedOut => Volatile.Read(ref _timedOut) != 0;

        /// <summary>Gets whether the marker passed through the queue.</summary>
        public bool Drained => _drained.IsSet;

        /// <summary>Gets whether an acceptance request is queued.</summary>
        public bool HasPending
        {
            get
            {
                var pending = _executor.GetField("Pending", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
                return (int)pending.GetType().GetProperty("Count")!.GetValue(pending)! > 0;
            }
        }

        /// <summary>Gets the first queued ticket while both workers are blocked.</summary>
        public object? PendingTicket
        {
            get
            {
                var pending = _executor.GetField("Pending", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
                var first = pending.GetType().GetProperty("First")!.GetValue(pending);
                return first?.GetType().GetProperty("Value")!.GetValue(first);
            }
        }

        /// <summary>Occupies both production workers.</summary>
        public void Start()
        {
            Enqueue(Block);
            Enqueue(Block);
            if (_started.Wait(TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
            {
                return;
            }

            throw new TimeoutException("The production GTK acceptance workers did not start.");
        }

        /// <summary>Allows workers to complete.</summary>
        public void Release() => _release.Set();

        /// <summary>Queues a drain marker and releases workers.</summary>
        public void Drain()
        {
            if (_release.IsSet)
            {
                return;
            }

            _drainRequested = true;
            Enqueue(() => _drained.Set());
            Release();
        }

        /// <summary>Waits for occupied workers to leave their controlled callbacks.</summary>
        /// <returns>Whether all workers finished.</returns>
        public bool WaitForWorkers() => _finished.Wait(TimeSpan.FromSeconds(BlockedTimeoutSeconds));

        /// <summary>Releases workers and cleans up completed synchronization objects.</summary>
        public void Dispose()
        {
            Release();
            if (!WaitForWorkers() || (_drainRequested && !_drained.Wait(TimeSpan.FromSeconds(BlockedTimeoutSeconds))))
            {
                return;
            }

            _started.Dispose();
            _finished.Dispose();
            _release.Dispose();
            _drained.Dispose();
        }

        /// <summary>Runs a controlled callback on a production worker.</summary>
        private void Block()
        {
            _ = _started.Signal();
            if (!_release.Wait(TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
            {
                _ = Interlocked.Exchange(ref _timedOut, 1);
            }

            _ = _finished.Signal();
        }

        /// <summary>Submits to the actual framework queue.</summary>
        /// <param name="action">The worker callback.</param>
        private void Enqueue(Action action) => _ = _executor.GetMethod(nameof(Enqueue), BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [action]);
    }

    /// <summary>Drives the GTK interaction without blocking its owner thread.</summary>
    /// <param name="folder">The chooser's initial folder.</param>
    /// <param name="child">The requested child.</param>
    /// <param name="previous">The original public value.</param>
    /// <param name="change">The invalidating interaction.</param>
    /// <param name="gate">The occupied executor.</param>
    private sealed class PendingAcceptanceDriver(string folder, string child, string previous, string change, PendingAcceptanceGate gate)
    {
        /// <summary>Whether Select has been clicked.</summary>
        private bool _clicked;

        /// <summary>Whether the pending operation has been invalidated.</summary>
        private bool _changed;

        /// <summary>The number of ticks after workers drained.</summary>
        private int _drainedTicks;

        /// <summary>Gets whether the acceptance operation reached the production queue.</summary>
        public bool Queued { get; private set; }

        /// <summary>Gets responsive ticks while both workers were blocked.</summary>
        public int ResponsiveTicks { get; private set; }

        /// <summary>Performs one native automation tick.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="message">Whether a validation message is visible.</param>
        /// <param name="tick">The automation tick.</param>
        public void Tick(nint window, bool message, int tick)
        {
            if (message)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (!_clicked)
            {
                Submit(window, tick);
                return;
            }

            if (!_changed)
            {
                Queued |= gate.HasPending;
                ResponsiveTicks++;
                if (!Queued || ResponsiveTicks < BlockedResponsiveTicks)
                {
                    return;
                }

                Change(window);
                return;
            }

            if (!CanDrain(window))
            {
                return;
            }

            gate.Drain();
            if (!gate.Drained)
            {
                return;
            }

            _drainedTicks++;
            if (_drainedTicks < BlockedResponsiveTicks)
            {
                return;
            }

            NativeMethods.Respond(window, Cancel);
        }

        /// <summary>Checks whether the invalidating interaction has completed.</summary>
        /// <param name="window">The native chooser.</param>
        /// <returns>Whether workers may now finish.</returns>
        private bool CanDrain(nint window) => change != PendingCancel && (change != PendingNavigate || CurrentFolder(window) == previous);

        /// <summary>Clicks Select once the chooser and folder entry are loaded.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="tick">The automation tick.</param>
        private void Submit(nint window, int tick)
        {
            var entry = FindFolderNameEntry(window);
            if (tick < SelectionTick || entry == 0 || CurrentFolder(window) != folder)
            {
                return;
            }

            _ = Call(EntrySetterName, entry, child);
            _clicked = true;
            ClickFolderSelect(window);
        }

        /// <summary>Invalidates the pending acceptance with an actual GTK interaction.</summary>
        /// <param name="window">The native chooser.</param>
        private void Change(nint window)
        {
            _changed = true;
            if (change == PendingCancel)
            {
                NativeMethods.Respond(window, Cancel);
            }
            else if (change == PendingEdit)
            {
                _ = Call(EntrySetterName, FindFolderNameEntry(window), previous);
            }
            else
            {
                _ = NativeMethods.SetCurrentFolder(window, previous);
            }
        }
    }
}
