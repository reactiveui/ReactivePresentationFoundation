// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises startup folder notifications delivered after the name is applied.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks a replayed startup notification and subsequent user input.</summary>
    /// <returns>The assertions.</returns>
    private static async Task VerifyDelayedStartupFolderSignal()
    {
        var root = Directory.CreateTempSubdirectory("rpf-startup-signal-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var initial = Directory.CreateDirectory(Path.Combine(root.FullName, "initial")).FullName;
            var later = Directory.CreateDirectory(Path.Combine(root.FullName, "later")).FullName;
            var hintedChild = Directory.CreateDirectory(Path.Combine(initial, InitialHintName)).FullName;
            var editedChild = Directory.CreateDirectory(Path.Combine(initial, EditedStartupName)).FullName;
            var preview = ExerciseDelayedStartupFolderSignal(first, initial, later, (false, false, true, false));
            var edited = ExerciseDelayedStartupFolderSignal(first, initial, later, (true, false, true, false));
            var navigated = ExerciseDelayedStartupFolderSignal(first, initial, later, (false, true, true, false));
            var revisited = ExerciseDelayedStartupFolderSignal(first, initial, later, (false, true, true, true));
            var natural = ExerciseDelayedStartupFolderSignal(first, initial, later, (false, false, false, false));
            var acceptedBeforeSignal = ExerciseDelayedStartupFolderSignal(first, initial, later, (false, false, true, false), replay: false);

            await Assert.That(revisited.Accepted).IsTrue();
            await Assert.That(revisited.AfterNavigation).IsEqualTo(Path.GetFileName(later));
            await Assert.That(revisited.AfterRevisit).IsEqualTo(Path.GetFileName(initial));
            await Assert.That(revisited.Names).IsEquivalentTo(new[] { initial });

            await Assert.That(natural.AppliedBeforeReplay).IsTrue();
            await Assert.That(natural.WorkerThread).IsTrue();
            await Assert.That(natural.WorkerFinished).IsTrue();
            await Assert.That(natural.WorkerTimedOut).IsFalse();
            await Assert.That(natural.NaturalInitialAfterName).IsTrue();
            await Assert.That(natural.ObserverFailed).IsFalse();
            await Assert.That(natural.AfterReplay).IsEqualTo(InitialHintName);
            await Assert.That(natural.Accepted).IsTrue();
            await Assert.That(natural.Names).IsEquivalentTo(new[] { hintedChild });

            await Assert.That(acceptedBeforeSignal.AppliedBeforeReplay).IsTrue();
            await Assert.That(acceptedBeforeSignal.HandlerBlocked).IsTrue();
            await Assert.That(acceptedBeforeSignal.NoSelectionBeforeReplay).IsTrue();
            await Assert.That(acceptedBeforeSignal.Accepted).IsTrue();
            await Assert.That(acceptedBeforeSignal.Names).IsEquivalentTo(new[] { hintedChild });

            foreach (var observation in new[] { preview, edited, navigated, revisited })
            {
                await Assert.That(observation.AppliedBeforeReplay).IsTrue();
                await Assert.That(observation.HandlerBlocked).IsTrue();
                await Assert.That(observation.WorkerThread).IsTrue();
                await Assert.That(observation.WorkerFinished).IsTrue();
                await Assert.That(observation.WorkerTimedOut).IsFalse();
                await Assert.That(observation.NoSelectionBeforeReplay).IsTrue();
                await Assert.That(observation.CallbackDelivered).IsTrue();
                await Assert.That(observation.Accepted).IsTrue();
            }

            await Assert.That(preview.BeforeReplay).IsEqualTo(InitialHintName);
            await Assert.That(preview.AfterReplay).IsEqualTo(InitialHintName);
            await Assert.That(preview.Names).IsEquivalentTo(new[] { hintedChild });
            await Assert.That(edited.BeforeReplay).IsEqualTo(EditedStartupName);
            await Assert.That(edited.AfterReplay).IsEqualTo(EditedStartupName);
            await Assert.That(edited.Names).IsEquivalentTo(new[] { editedChild });
            await Assert.That(navigated.AfterReplay).IsEqualTo(InitialHintName);
            await Assert.That(navigated.AfterNavigation).IsEqualTo(Path.GetFileName(later));
            await Assert.That(navigated.Names).IsEquivalentTo(new[] { later });
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Blocks the actual GTK handler across startup and replays its no-argument signal.</summary>
    /// <param name="first">The folder observed before startup completes.</param>
    /// <param name="initial">The resolved startup folder.</param>
    /// <param name="later">A later user navigation target.</param>
    /// <param name="mode">Whether to edit, navigate, block the signal, and revisit the initial folder.</param>
    /// <param name="replay">Whether to deliver the blocked signal before continuing.</param>
    /// <returns>The native observations.</returns>
    private static StartupSignalObservation ExerciseDelayedStartupFolderSignal(
        string first,
        string initial,
        string later,
        (bool Edit, bool Navigate, bool BlockSignal, bool Revisit) mode,
        bool replay = true)
    {
        var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
        var model = new OpenFolderDialog { InitialDirectory = initial, FolderName = InitialHintName, AddToRecent = false };
        Func<string, string?> resolver = gate.Resolve;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, resolver, null], null)!;
        var observation = new StartupSignalObservation(first, initial, later, gate, backend, mode, replay);
        try
        {
            observation.Accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, observation.Step);
            observation.Names = (string[])Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            observation.WorkerThread = gate.WorkerThread;
            observation.WorkerFinished = gate.WaitForFinish();
            observation.WorkerTimedOut = gate.TimedOut;
            return observation;
        }
        finally
        {
            observation.Unblock();
            gate.Release();
            _ = gate.WaitForFinish();
        }
    }

    /// <summary>Tracks the actual GTK state while replaying a delayed startup callback.</summary>
    /// <param name="first">The folder observed before startup.</param>
    /// <param name="initial">The resolved startup folder.</param>
    /// <param name="later">The later navigation target.</param>
    /// <param name="gate">The held initial-directory resolver.</param>
    /// <param name="backend">The dialog backend.</param>
    /// <param name="mode">The edit, navigation, signal-blocking and revisit choices.</param>
    /// <param name="replay">Whether to deliver the blocked signal before continuing.</param>
    private sealed class StartupSignalObservation(
        string first,
        string initial,
        string later,
        InitialHintGate gate,
        IDisposable backend,
        (bool Edit, bool Navigate, bool BlockSignal, bool Revisit) mode,
        bool replay)
    {
        /// <summary>The private instance-member search flags.</summary>
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>The entry revision property name.</summary>
        private const string RevisionProperty = "Revision";

        /// <summary>The native current-folder notification name.</summary>
        private const string FolderChangedSignal = "current-folder-changed";

        /// <summary>The phase after requesting the first folder.</summary>
        private const int FirstRequested = 1;

        /// <summary>The phase after releasing the startup resolver.</summary>
        private const int Released = 2;

        /// <summary>The phase after requesting later navigation.</summary>
        private const int LaterRequested = 3;

        /// <summary>The phase after submitting the dialog.</summary>
        private const int Submitted = 4;

        /// <summary>The phase after requesting a later revisit to the initial folder.</summary>
        private const int RevisitRequested = 5;

        /// <summary>The current automation phase.</summary>
        private int _stage;

        /// <summary>The entry revision immediately after the acceptance click.</summary>
        private long _submittedRevision;

        /// <summary>The blocked native handler identifier.</summary>
        private nuint _folderSignal;

        /// <summary>The chooser on which the handler was blocked.</summary>
        private nint _blockedChooser;

        /// <summary>Keeps the natural folder signal observer alive.</summary>
        private DestroyNotice? _naturalObserver;

        /// <summary>Gets or sets whether the dialog was accepted.</summary>
        internal bool Accepted { get; set; }

        /// <summary>Gets or sets whether the resolver ran away from the chooser thread.</summary>
        internal bool WorkerThread { get; set; }

        /// <summary>Gets or sets whether the resolver completed.</summary>
        internal bool WorkerFinished { get; set; }

        /// <summary>Gets or sets whether the resolver watchdog expired.</summary>
        internal bool WorkerTimedOut { get; set; }

        /// <summary>Gets whether GTK emitted the initial-folder signal after name application.</summary>
        internal bool NaturalInitialAfterName { get; private set; }

        /// <summary>Gets whether the unmanaged callback observer failed.</summary>
        internal bool ObserverFailed { get; private set; }

        /// <summary>Gets whether startup applied the name before replay.</summary>
        internal bool AppliedBeforeReplay { get; private set; }

        /// <summary>Gets whether the signal handler was blocked before releasing startup.</summary>
        internal bool HandlerBlocked { get; private set; }

        /// <summary>Gets whether there was no manual edit or child selection before replay.</summary>
        internal bool NoSelectionBeforeReplay { get; private set; }

        /// <summary>Gets whether the replay reached the real handler.</summary>
        internal bool CallbackDelivered { get; private set; }

        /// <summary>Gets the entry text before replay.</summary>
        internal string? BeforeReplay { get; private set; }

        /// <summary>Gets the entry text after replay.</summary>
        internal string? AfterReplay { get; private set; }

        /// <summary>Gets the entry text after subsequent navigation.</summary>
        internal string? AfterNavigation { get; private set; }

        /// <summary>Gets the entry text after revisiting the initial folder.</summary>
        internal string? AfterRevisit { get; private set; }

        /// <summary>Gets or sets the accepted paths.</summary>
        internal string[] Names { get; set; } = [];

        /// <summary>Unblocks the handler before the backend destroys its chooser.</summary>
        internal void Unblock()
        {
            if (_blockedChooser == 0)
            {
                return;
            }

            NativeMethods.UnblockTestSignal(_blockedChooser, _folderSignal);
            _blockedChooser = 0;
        }

        /// <summary>Advances the chooser on its owner thread.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            _ = tick;
            if (message || !gate.Started)
            {
                return;
            }

            var state = Backend.GetField("_folderNameEntry", InstanceFlags)!.GetValue(backend)!;
            var type = state.GetType();
            var observed = (string?)type.GetField("_currentFolder", InstanceFlags)!.GetValue(state);
            if (tick == MaximumTicks - 1)
            {
                var useEntry = type.GetField("_useEntry", InstanceFlags)!.GetValue(state);
                var initialFile = type.GetField("_initialFolderFile", InstanceFlags)!.GetValue(state);
                throw new TimeoutException(
                    $"Startup signal stage={_stage}; mode={mode}; replay={replay}; observed={observed}; native={CurrentFolder(window)}; " +
                    $"entry={EntryText(FindFolderNameEntry(window))}; useEntry={useEntry}; initialFile={initialFile}; " +
                    $"revision={Revision(state, type)}; submittedRevision={_submittedRevision}.");
            }

            if (_stage == 0)
            {
                _ = NativeMethods.SetCurrentFolder(window, first);
                _stage = FirstRequested;
            }
            else if (_stage == FirstRequested && CurrentFolder(window) == first && observed == first)
            {
                BlockAndRelease(window, state, type);
            }
            else if (_stage == Released && ReadyForReplay(window))
            {
                Replay(window, state, type);
            }
            else
            {
                CompleteLaterNavigation(window, observed);
            }
        }

        /// <summary>Reads the entry's observed notification revision.</summary>
        /// <param name="state">The entry state.</param>
        /// <param name="type">The entry state type.</param>
        /// <returns>The current revision.</returns>
        private static long Revision(object state, Type type) => (long)type.GetProperty(RevisionProperty, InstanceFlags)!.GetValue(state)!;

        /// <summary>Submits once the later navigation has been observed.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="observed">The entry's observed folder.</param>
        private void CompleteLaterNavigation(nint window, string? observed)
        {
            if (_stage == RevisitRequested && CurrentFolder(window) == initial && observed == initial)
            {
                AfterRevisit = EntryText(FindFolderNameEntry(window));
                _stage = Submitted;
                ClickFolderSelect(window);
                return;
            }

            if (_stage != LaterRequested || CurrentFolder(window) != later || observed != later)
            {
                return;
            }

            AfterNavigation = EntryText(FindFolderNameEntry(window));
            if (mode.Revisit)
            {
                _ = NativeMethods.SetCurrentFolder(window, initial);
                _stage = RevisitRequested;
                return;
            }

            _stage = Submitted;
            ClickFolderSelect(window);
        }

        /// <summary>Blocks and probes the handler before allowing startup to continue.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="state">The entry state.</param>
        /// <param name="type">The entry state type.</param>
        private void BlockAndRelease(nint window, object state, Type type)
        {
            window = FileChooser(window);
            if (!mode.BlockSignal)
            {
                _naturalObserver = ObserveNaturalFolder;
                _ = NativeMethods.CloseTestConnect(window, FolderChangedSignal, Marshal.GetFunctionPointerForDelegate(_naturalObserver), 0, 0, 0);
                gate.Release();
                _stage = Released;
                return;
            }

            _folderSignal = (nuint)type.GetField(nameof(_folderSignal), InstanceFlags)!.GetValue(state)!;
            NativeMethods.BlockTestSignal(window, _folderSignal);
            _blockedChooser = window;
            var revision = Revision(state, type);
            NativeMethods.EmitTestSignal(window, FolderChangedSignal);
            HandlerBlocked = Revision(state, type) == revision;
            gate.Release();
            _stage = Released;
        }

        /// <summary>Observes the ordering of the actual GTK callback.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="data">The unused callback data.</param>
        private void ObserveNaturalFolder(nint window, nint data)
        {
            _ = data;
            try
            {
                if (CurrentFolder(window) == initial)
                {
                    NaturalInitialAfterName = (bool)Backend.GetField("_folderInitialNameApplied", InstanceFlags)!.GetValue(backend)!;
                }
            }
            catch (Exception)
            {
                ObserverFailed = true;
            }
        }

        /// <summary>Checks whether startup and the native chooser have reached the replay point.</summary>
        /// <param name="window">The native chooser.</param>
        /// <returns>Whether the signal can be replayed.</returns>
        private bool ReadyForReplay(nint window)
        {
            var entry = FindFolderNameEntry(window);
            return CurrentFolder(window) == initial &&
                (bool)Backend.GetField("_folderInitialNameApplied", InstanceFlags)!.GetValue(backend)! &&
                entry != 0 && NativeMethods.InitialHintSensitive(entry) != 0;
        }

        /// <summary>Replays the signal and submits or starts the later navigation control.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="state">The entry state.</param>
        /// <param name="type">The entry state type.</param>
        private void Replay(nint window, object state, Type type)
        {
            AppliedBeforeReplay = true;
            NoSelectionBeforeReplay = (long)type.GetField("_meaningfulSelectionRevision", InstanceFlags)!.GetValue(state)! == 0 &&
                (long)type.GetField("_entryEditRevision", InstanceFlags)!.GetValue(state)! == 0;
            var entry = FindFolderNameEntry(window);
            if (mode.Edit)
            {
                _ = Call("SetEntryText", entry, EditedStartupName);
            }

            BeforeReplay = EntryText(entry);
            var revision = Revision(state, type);
            if (mode.BlockSignal && replay)
            {
                Unblock();
                NativeMethods.EmitTestSignal(FileChooser(window), FolderChangedSignal);
                CallbackDelivered = Revision(state, type) > revision;
            }

            AfterReplay = EntryText(entry);
            if (mode.Navigate)
            {
                _ = NativeMethods.SetCurrentFolder(window, later);
                _stage = LaterRequested;
                return;
            }

            _stage = Submitted;
            ClickFolderSelect(window);
            _submittedRevision = Revision(state, type);
        }
    }
}
