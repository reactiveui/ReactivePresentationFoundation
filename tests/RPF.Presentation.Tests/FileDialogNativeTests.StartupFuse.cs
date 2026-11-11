// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises an edit while GTK is waiting for its initial folder.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that an edit made before the native folder changes survives its notification.</summary>
    /// <returns>The assertions.</returns>
    private static async Task VerifyStartupEditWhileFolderRequestPending()
    {
        using var filesystem = FuseGate.TryCreate(static lower => _ = Directory.CreateDirectory(Path.Combine(lower, "initial", EditedStartupName)))
            ?? throw new InvalidOperationException("The focused test requires an available FUSE overlay mount.");
        var root = Directory.CreateTempSubdirectory("rpf-startup-fuse-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var initial = Path.Combine(filesystem.MountPath, "initial");
            var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
            var model = new OpenFolderDialog { InitialDirectory = initial, FolderName = InitialHintName, AddToRecent = false };
            Func<string, string?> resolver = gate.Resolve;
            using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, resolver, null], null)!;
            var state = new StartupFuseObservation(first, initial, gate, filesystem, backend);
            try
            {
                bool accepted;
                try
                {
                    accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
                }
                catch (TimeoutException exception)
                {
                    throw new InvalidOperationException($"The FUSE startup probe stalled: {state.Diagnostic}", exception);
                }

                var names = (string[])Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
                await Assert.That(state.EditedWhilePending).IsTrue();
                await Assert.That(filesystem.TimedOut).IsFalse();
                await Assert.That(gate.WorkerThread).IsTrue();
                await Assert.That(gate.TimedOut).IsFalse();
                await Assert.That(state.AfterNavigation).IsEqualTo(EditedStartupName);
                await Assert.That(accepted).IsTrue();
                await Assert.That(names).IsEquivalentTo(new[] { Path.Combine(initial, EditedStartupName) });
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

    /// <summary>Drives a chooser while its startup filesystem request is held.</summary>
    /// <param name="first">The initially observed folder.</param>
    /// <param name="initial">The requested folder on the held mount.</param>
    /// <param name="gate">The initial-directory resolver gate.</param>
    /// <param name="filesystem">The isolated filesystem gate.</param>
    /// <param name="backend">The chooser backend.</param>
    private sealed class StartupFuseObservation(string first, string initial, InitialHintGate gate, FuseGate filesystem, IDisposable backend)
    {
        /// <summary>The stage after requesting the first folder.</summary>
        private const int FirstRequested = 1;

        /// <summary>The stage after holding the initial folder request.</summary>
        private const int InitialPending = 2;

        /// <summary>The stage after releasing the filesystem.</summary>
        private const int Released = 3;

        /// <summary>The stage after submitting the dialog.</summary>
        private const int Submitted = 4;

        /// <summary>The current test stage.</summary>
        private int _stage;

        /// <summary>The last recorded chooser state.</summary>
        private string? _observed;

        /// <summary>The latest native folder.</summary>
        private string? _nativeFolder;

        /// <summary>The latest waiting request count.</summary>
        private int _waiting;

        /// <summary>Whether the initial name was applied in the pending stage.</summary>
        private bool _applied;

        /// <summary>Whether the entry was sensitive in the pending stage.</summary>
        private bool _sensitive;

        /// <summary>Gets whether the edit was applied while a mount request was pending.</summary>
        internal bool EditedWhilePending { get; private set; }

        /// <summary>Gets the name after the native folder notification.</summary>
        internal string? AfterNavigation { get; private set; }

        /// <summary>Gets the last recorded state for diagnosing a timed-out run.</summary>
        internal string Diagnostic => $"stage={_stage}, observed={_observed}, current={_nativeFolder}, waiting={_waiting}, applied={_applied}, sensitive={_sensitive}";

        /// <summary>Advances the test from the GTK owner thread.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether the window is a message.</param>
        /// <param name="tick">The pump tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            _ = tick;
            if (message || !gate.Started)
            {
                return;
            }

            var state = Backend.GetField("_folderNameEntry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            var observed = (string?)state.GetType().GetField("_currentFolder", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(state);
            _observed = observed;
            _nativeFolder = CurrentFolder(window);
            if (_stage == 0)
            {
                _ = NativeMethods.SetCurrentFolder(window, first);
                _stage = FirstRequested;
            }
            else if (_stage == FirstRequested && CurrentFolder(window) == first && observed == first)
            {
                filesystem.Pause();
                gate.Release();
                _stage = InitialPending;
            }
            else if (_stage == InitialPending)
            {
                EditPendingRequest(window);
            }
            else
            {
                CompleteNavigation(window, observed);
            }
        }

        /// <summary>Submits after GTK has entered the requested folder.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="observed">The entry's last observed folder.</param>
        private void CompleteNavigation(nint window, string? observed)
        {
            if (_stage != Released || CurrentFolder(window) != initial || observed != initial)
            {
                return;
            }

            AfterNavigation = EntryText(FindFolderNameEntry(window));
            _stage = Submitted;
            ClickFolderSelect(window);
        }

        /// <summary>Edits after name application while the mount reports an outstanding request.</summary>
        /// <param name="window">The chooser.</param>
        private void EditPendingRequest(nint window)
        {
            var applied = (bool)Backend.GetField("_folderInitialNameApplied", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            var entry = FindFolderNameEntry(window);
            _applied = applied;
            _sensitive = entry != 0 && NativeMethods.InitialHintSensitive(entry) != 0;
            _waiting = filesystem.WaitingRequests;
            if (!applied || !_sensitive || _waiting == 0)
            {
                return;
            }

            EditedWhilePending = CurrentFolder(window) == first;
            _ = Call("SetEntryText", entry, EditedStartupName);
            filesystem.Resume();
            _stage = Released;
        }
    }
}
