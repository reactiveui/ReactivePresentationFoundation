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
    /// <summary>A user edit that must survive delayed root attachment.</summary>
    private const string ProbeEntryText = "name typed while probing";

    /// <summary>Checks delayed root attachment and closure with a blocked probe.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedRootProbe()
    {
        var root = Directory.CreateTempSubdirectory("rpf-root-probe-");
        try
        {
            var attached = ExerciseRootProbe(root.FullName, cancelWhileBlocked: false);
            var cancelled = ExerciseRootProbe(root.FullName, cancelWhileBlocked: true);
            await Assert.That(attached.Accepted).IsFalse();
            await Assert.That(attached.Ticks >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(attached.WorkerThread).IsTrue();
            await Assert.That(attached.TimedOut).IsFalse();
            await Assert.That(attached.EarlyTree).IsFalse();
            await Assert.That(attached.TreeVisible).IsTrue();
            await Assert.That(attached.EntryPreserved).IsTrue();
            await Assert.That(cancelled.Accepted).IsFalse();
            await Assert.That(cancelled.Ticks >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(cancelled.WorkerThread).IsTrue();
            await Assert.That(cancelled.TimedOut).IsFalse();
            await Assert.That(cancelled.TreeVisible).IsFalse();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Holds the initial root probe while driving a real chooser.</summary>
    /// <param name="root">The root folder.</param>
    /// <param name="cancelWhileBlocked">Whether to close before releasing the probe.</param>
    /// <returns>Observations from the GTK owner and probe worker.</returns>
    private static (bool Accepted, int Ticks, bool WorkerThread, bool TimedOut, bool TreeVisible, bool EntryPreserved, bool EarlyTree) ExerciseRootProbe(
        string root,
        bool cancelWhileBlocked)
    {
        var gate = new RootProbeGate(Environment.CurrentManagedThreadId);
        var model = new OpenFolderDialog { InitialDirectory = root, RootDirectory = root, AddToRecent = false };
        Func<string, bool> exists = gate.Exists;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, exists], null)!;
        var state = new RootProbeObservation(root, gate, cancelWhileBlocked);
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            if (cancelWhileBlocked)
            {
                backend.Dispose();
                gate.Release();
                gate.WaitForFinish();
                state.TreeVisible = Backend.GetField("_folderRootTree", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend) is not null;
            }

            return (accepted, state.Ticks, gate.WorkerThread, gate.TimedOut, state.TreeVisible, state.EntryPreserved, state.EarlyTree);
        }
        finally
        {
            gate.Release();
            gate.WaitForFinish();
        }
    }

    /// <summary>Tracks GTK observations while a root probe is held.</summary>
    /// <param name="root">The requested folder.</param>
    /// <param name="gate">The controlled probe.</param>
    /// <param name="cancelWhileBlocked">Whether to cancel before the result.</param>
    private sealed class RootProbeObservation(string root, RootProbeGate gate, bool cancelWhileBlocked)
    {
        /// <summary>Whether the name entry has been edited.</summary>
        private bool _edited;

        /// <summary>Gets the number of responsive GTK ticks.</summary>
        internal int Ticks { get; private set; }

        /// <summary>Gets or sets whether the tree became visible.</summary>
        internal bool TreeVisible { get; set; }

        /// <summary>Gets whether the name entry retained the edit.</summary>
        internal bool EntryPreserved { get; private set; }

        /// <summary>Gets whether a tree appeared before discovery completed.</summary>
        internal bool EarlyTree { get; private set; }

        /// <summary>Advances the native chooser probe.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="message">Whether a message box is active.</param>
        /// <param name="tick">The current pump tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != root)
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0 || !gate.Started)
            {
                return;
            }

            if (!_edited)
            {
                _ = Call("SetEntryText", entry, ProbeEntryText);
                _edited = true;
            }

            if (!gate.Released)
            {
                EarlyTree |= FindRootTree(NativeMethods.ExtraWidget(window)) != 0;
                AdvanceBlocked(window);
                return;
            }

            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            if (tree == 0 || NativeMethods.Visible(tree) == 0)
            {
                return;
            }

            TreeVisible = true;
            EntryPreserved = EntryText(entry) == ProbeEntryText;
            NativeMethods.Respond(window, Cancel);
        }

        /// <summary>Counts responsive ticks and releases or cancels the chooser.</summary>
        /// <param name="window">The native chooser.</param>
        private void AdvanceBlocked(nint window)
        {
            Ticks++;
            if (Ticks < BlockedResponsiveTicks)
            {
                return;
            }

            if (cancelWhileBlocked)
            {
                NativeMethods.Respond(window, Cancel);
            }
            else
            {
                gate.Release();
            }
        }
    }

    /// <summary>Provides an independently bounded directory-existence operation.</summary>
    /// <param name="ownerThread">The GTK owner thread.</param>
    private sealed class RootProbeGate(int ownerThread)
    {
        /// <summary>Whether the operation started.</summary>
        private int _started;

        /// <summary>Whether the operation may return.</summary>
        private int _released;

        /// <summary>Whether the operation finished.</summary>
        private int _finished;

        /// <summary>Whether the operation ran off the owner thread.</summary>
        private int _workerThread;

        /// <summary>Whether the watchdog expired.</summary>
        private int _timedOut;

        /// <summary>Gets whether the probe has started.</summary>
        internal bool Started => Volatile.Read(ref _started) != 0;

        /// <summary>Gets whether the probe was released.</summary>
        internal bool Released => Volatile.Read(ref _released) != 0;

        /// <summary>Gets whether the probe ran on a worker.</summary>
        internal bool WorkerThread => Volatile.Read(ref _workerThread) != 0;

        /// <summary>Gets whether the watchdog expired.</summary>
        internal bool TimedOut => Volatile.Read(ref _timedOut) != 0;

        /// <summary>Releases the worker.</summary>
        internal void Release() => Volatile.Write(ref _released, 1);

        /// <summary>Waits for an entered worker before removing the fixture.</summary>
        internal void WaitForFinish()
        {
            if (!Started)
            {
                return;
            }

            _ = SpinWait.SpinUntil(() => Volatile.Read(ref _finished) != 0, TimeSpan.FromSeconds(BlockedTimeoutSeconds));
        }

        /// <summary>Blocks until released, then reports that the fixture exists.</summary>
        /// <param name="path">The requested root.</param>
        /// <returns>Whether the root exists.</returns>
        internal bool Exists(string path)
        {
            _ = path;
            Volatile.Write(ref _workerThread, Environment.CurrentManagedThreadId != ownerThread ? 1 : 0);
            Volatile.Write(ref _started, 1);
            if (!SpinWait.SpinUntil(() => Released, TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
            {
                Volatile.Write(ref _timedOut, 1);
            }

            Volatile.Write(ref _finished, 1);
            return true;
        }
    }
}
