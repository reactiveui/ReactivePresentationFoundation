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
    /// <summary>The folder-name hint retained while the initial location is resolved.</summary>
    private const string InitialHintName = "initial folder hint";

    /// <summary>Checks owner-thread responsiveness and cancellation during initial hint resolution.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedInitialHint()
    {
        var root = Directory.CreateTempSubdirectory("rpf-initial-hint-");
        try
        {
            var selected = ExerciseInitialHint(root.FullName, cancelWhileBlocked: false, disposeWhileBlocked: false);
            var cancelled = ExerciseInitialHint(root.FullName, cancelWhileBlocked: true, disposeWhileBlocked: false);
            var disposed = ExerciseInitialHint(root.FullName, cancelWhileBlocked: true, disposeWhileBlocked: true);
            await Assert.That(selected.Accepted).IsFalse();
            await Assert.That(selected.Ticks >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(selected.WorkerThread).IsTrue();
            await Assert.That(selected.TimedOut).IsFalse();
            await Assert.That(selected.VisibleWhileBlocked).IsFalse();
            await Assert.That(selected.Selected).IsTrue();
            await Assert.That(selected.NamePreserved).IsTrue();
            await Assert.That(cancelled.Accepted).IsFalse();
            await Assert.That(cancelled.Ticks >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(cancelled.WorkerThread).IsTrue();
            await Assert.That(cancelled.TimedOut).IsFalse();
            await Assert.That(cancelled.VisibleWhileBlocked).IsFalse();
            await Assert.That(cancelled.Selected).IsFalse();
            await Assert.That(disposed.Accepted).IsFalse();
            await Assert.That(disposed.Ticks >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(disposed.TimedOut).IsFalse();
            await Assert.That(disposed.VisibleWhileBlocked).IsFalse();
            await Assert.That(ExerciseNestedInitialHint(root.FullName)).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Holds the initial resolver before driving the native chooser.</summary>
    /// <param name="root">The valid initial directory.</param>
    /// <param name="cancelWhileBlocked">Whether the owner lifetime is cancelled before resolution.</param>
    /// <param name="disposeWhileBlocked">Whether cancellation occurs by disposing the backend.</param>
    /// <returns>The native observations.</returns>
    private static (bool Accepted, int Ticks, bool WorkerThread, bool TimedOut, bool VisibleWhileBlocked, bool Selected, bool NamePreserved) ExerciseInitialHint(
        string root,
        bool cancelWhileBlocked,
        bool disposeWhileBlocked)
    {
        var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
        var model = new OpenFolderDialog { InitialDirectory = root, FolderName = InitialHintName, AddToRecent = false };
        Func<string, string?> resolver = gate.Resolve;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, resolver, null], null)!;
        var state = new InitialHintObservation(root, gate, backend, cancelWhileBlocked, disposeWhileBlocked);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += state.Tick;
        timer.Start();
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            return (accepted, state.Ticks, gate.WorkerThread, gate.TimedOut, state.VisibleWhileBlocked, state.Selected, state.NamePreserved);
        }
        finally
        {
            timer.Stop();
            backend.Dispose();
            gate.Release();
            gate.WaitForFinish();
        }
    }

    /// <summary>Checks that nested startup waits share their one-shot result.</summary>
    /// <param name="root">The valid initial folder.</param>
    /// <returns>Whether both the nested wait and chooser observed the folder.</returns>
    private static bool ExerciseNestedInitialHint(string root)
    {
        var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
        var model = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        Func<string, string?> resolver = gate.Resolve;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, resolver, null], null)!;
        var state = new NestedInitialHintObservation(root, gate, backend);
        var nestedTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        var releaseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        nestedTimer.Tick += state.Enter;
        releaseTimer.Tick += state.Release;
        nestedTimer.Start();
        releaseTimer.Start();
        try
        {
            _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            return state.NestedResult == root && state.Selected && !gate.TimedOut;
        }
        finally
        {
            nestedTimer.Stop();
            releaseTimer.Stop();
            backend.Dispose();
            gate.Release();
            gate.WaitForFinish();
        }
    }

    /// <summary>Drives a nested wait while the initial resolver is blocked.</summary>
    /// <param name="root">The expected folder.</param>
    /// <param name="gate">The controlled resolver.</param>
    /// <param name="backend">The native backend.</param>
    private sealed class NestedInitialHintObservation(string root, InitialHintGate gate, IDisposable backend)
    {
        /// <summary>Whether the nested wait was entered.</summary>
        private bool _entered;

        /// <summary>Number of ticks before releasing the worker.</summary>
        private int _ticks;

        /// <summary>Gets the nested wait's result.</summary>
        internal string? NestedResult { get; private set; }

        /// <summary>Gets whether the chooser selected the folder.</summary>
        internal bool Selected { get; private set; }

        /// <summary>Enters a second wait while the first dispatcher frame is active.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="args">The timer arguments.</param>
        internal void Enter(object? sender, EventArgs args)
        {
            _ = sender;
            _ = args;
            if (_entered || !gate.Started)
            {
                return;
            }

            _entered = true;
            NestedResult = (string)InvokeBackend(backend, "ChooseDirectory")!;
        }

        /// <summary>Releases the worker from a separate timer inside the nested frame.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="args">The timer arguments.</param>
        internal void Release(object? sender, EventArgs args)
        {
            _ = sender;
            _ = args;
            if (!gate.Started || gate.Released || !_entered)
            {
                return;
            }

            _ticks++;
            if (_ticks < BlockedResponsiveTicks)
            {
                return;
            }

            gate.Release();
        }

        /// <summary>Cancels the chooser after its initial folder is visible.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The current pump tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != root)
            {
                return;
            }

            Selected = true;
            NativeMethods.Respond(window, Cancel);
        }
    }

    /// <summary>Tracks native events during the held initial resolver.</summary>
    /// <param name="root">The initial folder.</param>
    /// <param name="gate">The controlled filesystem operation.</param>
    /// <param name="backend">The native backend.</param>
    /// <param name="cancelWhileBlocked">Whether to cancel before discovery finishes.</param>
    /// <param name="disposeWhileBlocked">Whether to dispose instead of cancelling the owner lifetime.</param>
    private sealed class InitialHintObservation(string root, InitialHintGate gate, IDisposable backend, bool cancelWhileBlocked, bool disposeWhileBlocked)
    {
        /// <summary>Gets the number of responsive dispatcher ticks.</summary>
        internal int Ticks { get; private set; }

        /// <summary>Gets whether a chooser appeared before discovery completed.</summary>
        internal bool VisibleWhileBlocked { get; private set; }

        /// <summary>Gets whether the intended folder was selected.</summary>
        internal bool Selected { get; private set; }

        /// <summary>Gets whether the original entry text survived setup.</summary>
        internal bool NamePreserved { get; private set; }

        /// <summary>Releases or cancels a held operation while no chooser is shown.</summary>
        /// <param name="sender">The dispatcher timer.</param>
        /// <param name="args">The timer arguments.</param>
        internal void Tick(object? sender, EventArgs args)
        {
            _ = sender;
            _ = args;
            if (!gate.Started || gate.Released)
            {
                return;
            }

            var windows = NativeMethods.Windows();
            try
            {
                VisibleWhileBlocked |= FindWindow(windows, message: false) != 0;
            }
            finally
            {
                NativeMethods.FreeWindows(windows);
            }

            Ticks++;
            if (Ticks < BlockedResponsiveTicks)
            {
                return;
            }

            if (cancelWhileBlocked)
            {
                if (disposeWhileBlocked)
                {
                    backend.Dispose();
                    return;
                }

                var lifetime = Backend.GetField("_ownerLifetime", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
                _ = lifetime.GetType().GetMethod(nameof(Cancel), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(lifetime, null);
            }
            else
            {
                gate.Release();
            }
        }

        /// <summary>Observes the first presented chooser after resolution.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The current pump tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != root)
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0)
            {
                return;
            }

            Selected = true;
            NamePreserved = EntryText(entry) == InitialHintName;
            NativeMethods.Respond(window, Cancel);
        }
    }

    /// <summary>Holds one initial-directory resolution on its worker.</summary>
    /// <param name="ownerThread">The GTK owner thread.</param>
    private sealed class InitialHintGate(int ownerThread)
    {
        /// <summary>Whether the operation has started.</summary>
        private int _started;

        /// <summary>Whether the operation may return.</summary>
        private int _released;

        /// <summary>Whether the operation has finished.</summary>
        private int _finished;

        /// <summary>Whether the operation ran on a worker.</summary>
        private int _workerThread;

        /// <summary>Whether the independent watchdog expired.</summary>
        private int _timedOut;

        /// <summary>Gets whether the operation started.</summary>
        internal bool Started => Volatile.Read(ref _started) != 0;

        /// <summary>Gets whether the operation was released.</summary>
        internal bool Released => Volatile.Read(ref _released) != 0;

        /// <summary>Gets whether the operation ran off the owner thread.</summary>
        internal bool WorkerThread => Volatile.Read(ref _workerThread) != 0;

        /// <summary>Gets whether the watchdog expired.</summary>
        internal bool TimedOut => Volatile.Read(ref _timedOut) != 0;

        /// <summary>Releases the worker.</summary>
        internal void Release() => Volatile.Write(ref _released, 1);

        /// <summary>Waits for an entered worker to finish.</summary>
        internal void WaitForFinish()
        {
            if (!Started)
            {
                return;
            }

            _ = SpinWait.SpinUntil(() => Volatile.Read(ref _finished) != 0, TimeSpan.FromSeconds(BlockedTimeoutSeconds));
        }

        /// <summary>Waits for release and returns the supplied directory.</summary>
        /// <param name="path">The captured initial path.</param>
        /// <returns>The resolved directory.</returns>
        internal string? Resolve(string path)
        {
            Volatile.Write(ref _workerThread, Environment.CurrentManagedThreadId != ownerThread ? 1 : 0);
            Volatile.Write(ref _started, 1);
            if (!SpinWait.SpinUntil(() => Released, TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
            {
                Volatile.Write(ref _timedOut, 1);
            }

            Volatile.Write(ref _finished, 1);
            return path;
        }
    }
}
