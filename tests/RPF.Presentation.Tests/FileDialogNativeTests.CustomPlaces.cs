// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The first shortcut name in the native fixture.</summary>
    private const string FirstPlaceName = "first";

    /// <summary>Checks background custom-place preparation and native shortcut installation.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedCustomPlaces()
    {
        var root = Directory.CreateTempSubdirectory("rpf-custom-places-");
        try
        {
            var physical = Directory.CreateDirectory(Path.Combine(root.FullName, "physical")).FullName;
            var deep = Directory.CreateDirectory(Path.Combine(physical, "deep")).FullName;
            var first = Directory.CreateDirectory(Path.Combine(physical, FirstPlaceName)).FullName;
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, FirstPlaceName));
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, "alias"), deep);
            var firstInput = Path.Combine(root.FullName, "alias", "..", FirstPlaceName);
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
            var shown = ExerciseCustomPlaces(root.FullName, firstInput, second, cancelWhileBlocked: false);
            var cancelled = ExerciseCustomPlaces(root.FullName, firstInput, second, cancelWhileBlocked: true);
            await Assert.That(shown.Accepted).IsFalse();
            await Assert.That(shown.Ticks >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(shown.WorkerThread).IsTrue();
            await Assert.That(shown.TimedOut).IsFalse();
            await Assert.That(shown.VisibleWhileBlocked).IsFalse();
            await Assert.That(shown.Places).IsEquivalentTo([first, second], TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(cancelled.Accepted).IsFalse();
            await Assert.That(cancelled.Ticks >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(cancelled.WorkerThread).IsTrue();
            await Assert.That(cancelled.TimedOut).IsFalse();
            await Assert.That(cancelled.VisibleWhileBlocked).IsFalse();
            await Assert.That(cancelled.Places).IsEmpty();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Holds custom-place resolution while the dispatcher continues.</summary>
    /// <param name="root">The initial folder.</param>
    /// <param name="first">The first existing shortcut.</param>
    /// <param name="second">The second existing shortcut.</param>
    /// <param name="cancelWhileBlocked">Whether to cancel before resolution completes.</param>
    /// <returns>The native observations.</returns>
    private static (bool Accepted, int Ticks, bool WorkerThread, bool TimedOut, bool VisibleWhileBlocked, string[] Places) ExerciseCustomPlaces(
        string root,
        string first,
        string second,
        bool cancelWhileBlocked)
    {
        var gate = new CustomPlaceGate(first, Environment.CurrentManagedThreadId);
        var model = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        model.CustomPlaces.Add(new(first));
        model.CustomPlaces.Add(new(Path.Combine(root, "missing")));
        model.CustomPlaces.Add(new(second));
        Func<Guid, string?, string?> resolver = gate.Resolve;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, null, null, resolver, null], null)!;
        var state = new CustomPlaceObservation(root, gate, backend, cancelWhileBlocked);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += state.Tick;
        timer.Start();
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            return (accepted, state.Ticks, gate.WorkerThread, gate.TimedOut, state.VisibleWhileBlocked, state.Places);
        }
        finally
        {
            timer.Stop();
            backend.Dispose();
            gate.Release();
            gate.WaitForFinish();
        }
    }

    /// <summary>Reads and frees GTK's list of shortcut folders.</summary>
    /// <param name="chooser">The native chooser.</param>
    /// <returns>The shortcut paths in GTK order.</returns>
    private static string[] ReadShortcutFolders(nint chooser)
    {
        var list = NativeMethods.ShortcutFolders(chooser);
        List<string> paths = [];
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                paths.Add(Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(node))!);
            }
        }
        finally
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                _ = Call("Free", Marshal.ReadIntPtr(node));
            }

            NativeMethods.FreeList(list);
        }

        return [.. paths];
    }

    /// <summary>Native functions used to inspect custom places.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Lists custom shortcut folder names.</summary>
        /// <param name="chooser">The GTK file chooser.</param>
        /// <returns>An owned singly linked list of owned strings.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_list_shortcut_folders")]
        internal static partial nint ShortcutFolders(nint chooser);
    }

    /// <summary>Tracks a chooser while custom places are prepared.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="gate">The controlled resolver.</param>
    /// <param name="backend">The native backend.</param>
    /// <param name="cancelWhileBlocked">Whether to cancel before preparation finishes.</param>
    private sealed class CustomPlaceObservation(string root, CustomPlaceGate gate, IDisposable backend, bool cancelWhileBlocked)
    {
        /// <summary>Gets the number of responsive dispatcher ticks.</summary>
        internal int Ticks { get; private set; }

        /// <summary>Gets whether a chooser was visible while preparation was held.</summary>
        internal bool VisibleWhileBlocked { get; private set; }

        /// <summary>Gets the shortcut paths returned by GTK.</summary>
        internal string[] Places { get; private set; } = [];

        /// <summary>Releases or cancels a blocked pre-presentation operation.</summary>
        /// <param name="sender">The timer.</param>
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
                var lifetime = Backend.GetField("_ownerLifetime", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
                _ = lifetime.GetType().GetMethod(nameof(Cancel), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(lifetime, null);
            }
            else
            {
                gate.Release();
            }
        }

        /// <summary>Reads actual GTK shortcuts and cancels the chooser.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The dispatcher tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != root)
            {
                return;
            }

            // GTK can include unrelated application shortcuts in its returned list.
            List<string> fixturePlaces = [];
            foreach (var path in ReadShortcutFolders(window))
            {
                if (path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                {
                    fixturePlaces.Add(path);
                }
            }

            Places = [.. fixturePlaces];
            NativeMethods.Respond(window, Cancel);
        }
    }

    /// <summary>Holds the first custom-place resolution on its worker.</summary>
    /// <param name="first">The first shortcut path.</param>
    /// <param name="ownerThread">The GTK owner thread.</param>
    private sealed class CustomPlaceGate(string first, int ownerThread)
    {
        /// <summary>Whether the worker entered.</summary>
        private int _started;

        /// <summary>Whether the worker may return.</summary>
        private int _released;

        /// <summary>Whether the gated call finished.</summary>
        private int _finished;

        /// <summary>Whether the resolver ran off the owner thread.</summary>
        private int _workerThread;

        /// <summary>Whether the watchdog expired.</summary>
        private int _timedOut;

        /// <summary>Gets whether the worker entered the gate.</summary>
        internal bool Started => Volatile.Read(ref _started) != 0;

        /// <summary>Gets whether the gate was released.</summary>
        internal bool Released => Volatile.Read(ref _released) != 0;

        /// <summary>Gets whether the resolver ran off the owner thread.</summary>
        internal bool WorkerThread => Volatile.Read(ref _workerThread) != 0;

        /// <summary>Gets whether the watchdog expired.</summary>
        internal bool TimedOut => Volatile.Read(ref _timedOut) != 0;

        /// <summary>Releases the worker.</summary>
        internal void Release() => Volatile.Write(ref _released, 1);

        /// <summary>Waits for an entered worker before removing its fixture.</summary>
        internal void WaitForFinish()
        {
            if (!Started)
            {
                return;
            }

            _ = SpinWait.SpinUntil(() => Volatile.Read(ref _finished) != 0, TimeSpan.FromSeconds(BlockedTimeoutSeconds));
        }

        /// <summary>Returns the descriptor path after holding the first item.</summary>
        /// <param name="knownFolder">The known-folder identifier.</param>
        /// <param name="path">The literal path.</param>
        /// <returns>The resolved path.</returns>
        internal string? Resolve(Guid knownFolder, string? path)
        {
            _ = knownFolder;
            if (!string.Equals(path, first, StringComparison.Ordinal))
            {
                return path;
            }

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
