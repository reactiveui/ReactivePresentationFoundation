// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises a failed GTK startup request followed by a later folder visit.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The startup path used for the failure and later visit.</summary>
    private const string FailedStartupName = "initial";

    /// <summary>Checks that a later visit to a formerly invalid initial target is handled as navigation.</summary>
    /// <returns>The assertions.</returns>
    private static async Task VerifyFailedStartupThenVisitInitialFolder()
    {
        using var filesystem = FuseGate.TryCreate(static lower => File.WriteAllText(Path.Combine(lower, FailedStartupName), "not a directory"))
            ?? throw new InvalidOperationException("The focused test requires an available FUSE overlay mount.");
        var root = Directory.CreateTempSubdirectory("rpf-startup-failure-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var initial = Path.Combine(filesystem.MountPath, FailedStartupName);
            var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
            var model = new OpenFolderDialog { InitialDirectory = initial, FolderName = InitialHintName, AddToRecent = false };
            Func<string, string?> resolver = gate.Resolve;
            using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, resolver, null], null)!;
            var state = new StartupFuseFailureObservation(first, initial, gate, filesystem, backend);
            try
            {
                bool accepted;
                try
                {
                    accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
                }
                catch (TimeoutException exception)
                {
                    throw new InvalidOperationException($"The FUSE failure probe stalled: {state.Diagnostic}", exception);
                }

                var names = (string[])Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
                await Assert.That(state.PendingWasObserved).IsTrue();
                await Assert.That(state.FailureWasObserved).IsTrue();
                await Assert.That(filesystem.TimedOut).IsFalse();
                await Assert.That(gate.WorkerThread).IsTrue();
                await Assert.That(gate.TimedOut).IsFalse();
                await Assert.That(gate.WaitForFinish()).IsTrue();
                await Assert.That(state.AfterVisit).IsEqualTo(FailedStartupName);
                await Assert.That(accepted).IsTrue();
                await Assert.That(names).IsEquivalentTo(new[] { initial });
            }
            finally
            {
                try
                {
                    filesystem.Resume();
                }
                finally
                {
                    gate.Release();
                    _ = gate.WaitForFinish();
                }
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Native cursor inspection for the GTK 3 test fixture.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the realized window for a widget.</summary>
        /// <param name="widget">The chooser widget.</param>
        /// <returns>The borrowed GDK window.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_window")]
        internal static partial nint TestWidgetWindow(nint widget);

        /// <summary>Gets a GDK window's borrowed cursor.</summary>
        /// <param name="window">The realized window.</param>
        /// <returns>The cursor, or zero for the default cursor.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_window_get_cursor")]
        internal static partial nint TestCursor(nint window);
    }

    /// <summary>Drives a failed startup query and a later native folder request.</summary>
    /// <param name="first">The initial observed folder.</param>
    /// <param name="initial">The path first presented as a file, then a directory.</param>
    /// <param name="gate">The resolver gate.</param>
    /// <param name="filesystem">The FUSE gate.</param>
    /// <param name="backend">The chooser backend.</param>
    private sealed class StartupFuseFailureObservation(string first, string initial, InitialHintGate gate, FuseGate filesystem, IDisposable backend)
    {
        /// <summary>The stage after requesting the original folder.</summary>
        private const int FirstRequested = 1;

        /// <summary>The stage while the invalid startup request is held.</summary>
        private const int InitialPending = 2;

        /// <summary>The stage after resuming the invalid request.</summary>
        private const int InitialReleased = 3;

        /// <summary>The stage after requesting the now-valid target.</summary>
        private const int VisitRequested = 4;

        /// <summary>The stage after submitting the dialog.</summary>
        private const int Submitted = 5;

        /// <summary>The current automation stage.</summary>
        private int _stage;

        /// <summary>The last native folder.</summary>
        private string? _current;

        /// <summary>The last observed folder.</summary>
        private string? _observed;

        /// <summary>The last pending request count.</summary>
        private int _waiting;

        /// <summary>The last native cursor state.</summary>
        private bool _busy;

        /// <summary>Gets whether the initial query was held with GTK's busy cursor.</summary>
        internal bool PendingWasObserved { get; private set; }

        /// <summary>Gets whether GTK cleared its cursor without changing the original folder.</summary>
        internal bool FailureWasObserved { get; private set; }

        /// <summary>Gets the displayed name after the later visit.</summary>
        internal string? AfterVisit { get; private set; }

        /// <summary>Gets the last state to diagnose timeouts.</summary>
        internal string Diagnostic => $"stage={_stage}, current={_current}, observed={_observed}, waiting={_waiting}, busy={_busy}";

        /// <summary>Advances the test on the GTK owner thread.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether a message is displayed.</param>
        /// <param name="tick">The pump tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            _ = tick;
            if (message || !gate.Started)
            {
                return;
            }

            var state = Backend.GetField("_folderNameEntry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            _observed = (string?)state.GetType().GetField("_currentFolder", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(state);
            _current = CurrentFolder(window);
            var nativeWindow = NativeMethods.TestWidgetWindow(window);
            _busy = nativeWindow != 0 && NativeMethods.TestCursor(nativeWindow) != 0;
            if (_stage == 0)
            {
                _ = NativeMethods.SetCurrentFolder(window, first);
                _stage = FirstRequested;
            }
            else if (_stage == FirstRequested && _current == first && _observed == first && !_busy)
            {
                filesystem.Pause();
                gate.Release();
                _stage = InitialPending;
            }
            else
            {
                ContinueRequest(window);
            }
        }

        /// <summary>Observes the held and completed native query, then requests the target.</summary>
        /// <param name="window">The chooser.</param>
        private void ContinueRequest(nint window)
        {
            if (_stage == InitialPending)
            {
                ObservePending();
            }
            else if (_stage == InitialReleased && !_busy && filesystem.WaitingRequests == 0 && _current == first)
            {
                FailureWasObserved = true;
                File.Delete(initial);
                _ = Directory.CreateDirectory(initial);
                _ = NativeMethods.SetCurrentFolder(window, initial);
                _stage = VisitRequested;
            }
            else if (_stage == VisitRequested && _current == initial && _observed == initial)
            {
                AfterVisit = EntryText(FindFolderNameEntry(window));
                _stage = Submitted;
                if (AfterVisit == FailedStartupName)
                {
                    ClickFolderSelect(window);
                }
                else
                {
                    NativeMethods.Respond(window, Cancel);
                }
            }
        }

        /// <summary>Releases the invalid query once GTK and the mount both report it pending.</summary>
        private void ObservePending()
        {
            var applied = (bool)Backend.GetField("_folderInitialNameApplied", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            var applying = (bool)Backend.GetField("_folderInitialDirectoryApplying", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            _waiting = filesystem.WaitingRequests;
            if (!applied || applying || _waiting == 0 || !_busy || _current != first)
            {
                return;
            }

            PendingWasObserved = true;
            filesystem.Resume();
            _stage = InitialReleased;
        }
    }
}
