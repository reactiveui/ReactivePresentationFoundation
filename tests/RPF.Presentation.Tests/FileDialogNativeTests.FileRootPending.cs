// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks file chooser cancellation and restoration while a root probe is blocked.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyPendingFileRoot()
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-root-pending-");
        try
        {
            foreach (var saving in new[] { false, true })
            {
                var cancelled = ExercisePendingFileRoot(root.FullName, saving, cancelWhileBlocked: true);
                var completed = ExercisePendingFileRoot(root.FullName, saving, cancelWhileBlocked: false);
                await VerifyPendingFileRootResult(cancelled, cancelledEarly: true);
                await VerifyPendingFileRootResult(completed, cancelledEarly: false);
                if (Environment.GetEnvironmentVariable("GDK_BACKEND") == "x11")
                {
                    await VerifyPendingFileKeys(root.FullName, saving, cancelWithReturn: false);
                    await VerifyPendingFileKeys(root.FullName, saving, cancelWithReturn: true);
                }
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks Return and Escape while a file chooser root probe is held.</summary>
    /// <param name="root">The root directory.</param>
    /// <param name="saving">Whether to use a save chooser.</param>
    /// <param name="cancelWithReturn">Whether to focus Cancel and activate it with Return.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyPendingFileKeys(string root, bool saving, bool cancelWithReturn)
    {
        FileDialog model = saving ? new SaveFileDialog() : new OpenFileDialog();
        model.RootDirectory = root;
        model.InitialDirectory = root;
        model.FileName = Path.Combine(root, saving ? "pending-save.txt" : "pending-open.txt");
        model.AddToRecent = false;
        var gate = new RootProbeGate(Environment.CurrentManagedThreadId);
        Func<string, bool> exists = gate.Exists;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, exists], null)!;
        var escapeInjected = false;
        var returnInjected = false;
        var returnTick = 0;
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
            {
                if (escapeInjected || message || !gate.Started || gate.Released || tick < BlockedResponsiveTicks)
                {
                    return;
                }

                if (!returnInjected)
                {
                    if (cancelWithReturn)
                    {
                        NativeMethods.EscapeGrabFocus(NativeMethods.ResponseWidget(window, Cancel));
                    }

                    returnInjected = SendReturn(window);
                    returnTick = tick;
                    return;
                }

                if (cancelWithReturn || tick - returnTick < BlockedResponsiveTicks)
                {
                    return;
                }

                escapeInjected = SendEscape(window);
            });
            var returnedWhileBlocked = gate.Started && !gate.Released && !gate.Finished;
            gate.Release();
            gate.WaitForFinish();
            await Assert.That(returnInjected).IsTrue();
            await Assert.That(escapeInjected).IsEqualTo(!cancelWithReturn);
            await Assert.That(accepted).IsFalse();
            await Assert.That(returnedWhileBlocked).IsTrue();
            await Assert.That(gate.Finished).IsTrue();
            await Assert.That(gate.TimedOut).IsFalse();
        }
        finally
        {
            gate.Release();
            gate.WaitForFinish();
        }
    }

    /// <summary>Verifies the blocked and completed startup observations.</summary>
    /// <param name="result">The recorded native observations.</param>
    /// <param name="cancelledEarly">Whether cancellation was requested before release.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyPendingFileRootResult(FileRootPendingResult result, bool cancelledEarly)
    {
        await Assert.That(result.Accepted).IsEqualTo(!cancelledEarly);
        await Assert.That(result.CorrectFile).IsEqualTo(!cancelledEarly);
        await Assert.That(result.KeysDisconnected).IsTrue();
        await Assert.That(result.WorkerThread).IsTrue();
        await Assert.That(result.TimedOut).IsFalse();
        await Assert.That(result.Visible).IsTrue();
        await Assert.That(result.ContentDisabled).IsTrue();
        await Assert.That(result.AcceptDisabled).IsTrue();
        await Assert.That(result.CancelEnabled).IsTrue();
        await Assert.That(result.ReturnedWhileBlocked).IsEqualTo(cancelledEarly);
        await Assert.That(result.TreeAfterRelease).IsEqualTo(!cancelledEarly);
        await Assert.That(result.ControlsRestored).IsEqualTo(!cancelledEarly);
        await Assert.That(result.LateTreeAfterCancellation).IsFalse();
    }

    /// <summary>Runs one blocked root probe on a native file chooser.</summary>
    /// <param name="root">The root directory.</param>
    /// <param name="saving">Whether the chooser is a save dialog.</param>
    /// <param name="cancelWhileBlocked">Whether to cancel before releasing the worker.</param>
    /// <returns>The collected observations.</returns>
    private static FileRootPendingResult ExercisePendingFileRoot(string root, bool saving, bool cancelWhileBlocked)
    {
        FileDialog model = saving ? new SaveFileDialog() : new OpenFileDialog();
        model.InitialDirectory = root;
        model.RootDirectory = root;
        model.AddToRecent = false;
        var file = Path.Combine(root, saving ? "pending-save.txt" : "pending-open.txt");
        if (!saving)
        {
            File.WriteAllText(file, "test");
        }

        var gate = new RootProbeGate(Environment.CurrentManagedThreadId);
        Func<string, bool> exists = gate.Exists;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, exists], null)!;
        var state = new FileRootPendingObservation(gate, cancelWhileBlocked, saving, file, backend);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += state.ObserveBlocked;
        timer.Start();
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            var returnedWhileBlocked = gate.Started && !gate.Released && !gate.Finished;
            gate.Release();
            gate.WaitForFinish();
            return new(
                accepted,
                gate.WorkerThread,
                gate.TimedOut,
                state.Visible,
                state.ContentDisabled,
                state.AcceptDisabled,
                state.CancelEnabled,
                returnedWhileBlocked,
                state.TreeAfterRelease,
                state.ControlsRestored,
                cancelWhileBlocked && Backend.GetField("_folderRootTree", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend) is not null,
                accepted && ((string[])Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!).SequenceEqual([file]),
                KeysDisconnected(backend, state));
        }
        finally
        {
            timer.Stop();
            gate.Release();
            gate.WaitForFinish();
        }
    }

    /// <summary>Checks both temporary keyboard signals have been retired.</summary>
    /// <param name="backend">The native backend.</param>
    /// <param name="state">The recorded native signal identifiers.</param>
    /// <returns>Whether neither signal remains connected.</returns>
    private static bool KeysDisconnected(IDisposable backend, FileRootPendingObservation state)
    {
        var dialog = (nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
        return dialog != 0 && state.KeySignal != 0 && state.KeyReleaseSignal != 0 &&
            NativeMethods.StartupSignalConnected(dialog, state.KeySignal) == 0 &&
            NativeMethods.StartupSignalConnected(dialog, state.KeyReleaseSignal) == 0;
    }

    /// <summary>Declares the test-only GTK signal query.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Checks whether a native signal handler remains connected.</summary>
        /// <param name="instance">The GTK instance.</param>
        /// <param name="signal">The handler identifier.</param>
        /// <returns>Nonzero when the handler is connected.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_handler_is_connected")]
        internal static partial int StartupSignalConnected(nint instance, nuint signal);
    }

    /// <summary>Tracks responsiveness and native control state while a worker is held.</summary>
    /// <param name="gate">The held root probe.</param>
    /// <param name="cancelWhileBlocked">Whether to cancel while held.</param>
    /// <param name="saving">Whether this is a save chooser.</param>
    /// <param name="file">The file to accept after startup.</param>
    /// <param name="backend">The scoped native backend.</param>
    private sealed class FileRootPendingObservation(RootProbeGate gate, bool cancelWhileBlocked, bool saving, string file, IDisposable backend)
    {
        /// <summary>The number of dispatcher ticks observed while blocked.</summary>
        private int _ticks;

        /// <summary>Whether native controls have been sampled.</summary>
        private bool _observedControls;

        /// <summary>Whether the final file selection was requested.</summary>
        private bool _requestedSelection;

        /// <summary>Whether a native selection was requested during startup.</summary>
        private bool _requestedDuringWait;

        /// <summary>Gets whether the chooser was visible during the probe.</summary>
        internal bool Visible { get; private set; }

        /// <summary>Gets whether the chooser content was disabled.</summary>
        internal bool ContentDisabled { get; private set; }

        /// <summary>Gets whether acceptance was disabled.</summary>
        internal bool AcceptDisabled { get; private set; }

        /// <summary>Gets whether Cancel was enabled.</summary>
        internal bool CancelEnabled { get; private set; }

        /// <summary>Gets whether the root tree was attached after release.</summary>
        internal bool TreeAfterRelease { get; private set; }

        /// <summary>Gets whether the chooser controls were restored after release.</summary>
        internal bool ControlsRestored { get; private set; }

        /// <summary>Gets the connected key-press handler identifier.</summary>
        internal nuint KeySignal { get; private set; }

        /// <summary>Gets the connected key-release handler identifier.</summary>
        internal nuint KeyReleaseSignal { get; private set; }

        /// <summary>Observes startup independently of whether a window is visible.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="args">The timer arguments.</param>
        internal void ObserveBlocked(object? sender, EventArgs args)
        {
            if (!gate.Started || gate.Released)
            {
                return;
            }

            _ticks++;
            var windows = NativeMethods.Windows();
            try
            {
                var window = FindWindow(windows, message: false);
                if (window != 0)
                {
                    ObserveControls(window);
                }

                if (_ticks >= BlockedResponsiveTicks)
                {
                    CompleteObservation(window);
                }
            }
            finally
            {
                NativeMethods.FreeWindows(windows);
            }
        }

        /// <summary>Observes the chooser after the root probe completes.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether the window is a message.</param>
        /// <param name="tick">The automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || !gate.Released || tick < SelectionTick)
            {
                return;
            }

            var chooser = FindHiddenChooser(window);
            var accept = NativeMethods.ResponseWidget(window, Accept);
            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            if (tree == 0 || NativeMethods.Visible(tree) == 0)
            {
                return;
            }

            TreeAfterRelease = true;
            if (cancelWhileBlocked)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (!_requestedSelection)
            {
                _requestedSelection = true;
                SelectPendingFile(window);
                return;
            }

            ControlsRestored = AreControlsRestored(chooser, accept);
            if (!ControlsRestored)
            {
                return;
            }

            NativeMethods.ClickButton(accept);
        }

        /// <summary>Checks that the restored chooser and response can receive input.</summary>
        /// <param name="chooser">The chooser widget.</param>
        /// <param name="accept">The response widget.</param>
        /// <returns>Whether both widgets are ready.</returns>
        private bool AreControlsRestored(nint chooser, nint accept) =>
            _requestedSelection && chooser != 0 && accept != 0 && NativeMethods.Visible(accept) != 0 &&
            NativeMethods.InitialHintSensitive(chooser) != 0 && NativeMethods.InitialHintSensitive(accept) != 0;

        /// <summary>Requests a valid file or save name after startup.</summary>
        /// <param name="window">The GTK chooser.</param>
        private void SelectPendingFile(nint window)
        {
            if (saving)
            {
                _ = Call("CurrentName", window, Path.GetFileName(file));
                return;
            }

            _ = Call("SetFileName", window, file);
        }

        /// <summary>Records the native chooser and response controls.</summary>
        /// <param name="window">The GTK chooser.</param>
        private void ObserveControls(nint window)
        {
            KeySignal = (nuint)Backend.GetField("_startupKeySignal", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            KeyReleaseSignal = (nuint)Backend.GetField("_startupKeyReleaseSignal", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            var chooser = FindHiddenChooser(window);
            var accept = NativeMethods.ResponseWidget(window, Accept);
            var cancel = NativeMethods.ResponseWidget(window, Cancel);
            var contentDisabled = chooser != 0 && NativeMethods.InitialHintSensitive(chooser) == 0;
            var acceptDisabled = accept != 0 && NativeMethods.Visible(accept) == 0;
            var cancelEnabled = cancel != 0 && NativeMethods.InitialHintSensitive(cancel) != 0;
            ContentDisabled = (!_observedControls || ContentDisabled) && contentDisabled;
            AcceptDisabled = (!_observedControls || AcceptDisabled) && acceptDisabled;
            CancelEnabled = (!_observedControls || CancelEnabled) && cancelEnabled;
            Visible = true;
            _observedControls = true;
            RequestSelectionDuringWait(window);
        }

        /// <summary>Exercises GTK's asynchronous selection updates while blocked.</summary>
        /// <param name="window">The GTK chooser.</param>
        private void RequestSelectionDuringWait(nint window)
        {
            if (_requestedDuringWait)
            {
                return;
            }

            _requestedDuringWait = true;
            SelectPendingFile(window);
            NativeMethods.Respond(window, Accept);
        }

        /// <summary>Releases or cancels after enough dispatcher ticks.</summary>
        /// <param name="window">The visible chooser, if any.</param>
        private void CompleteObservation(nint window)
        {
            var cancel = window == 0 ? 0 : NativeMethods.ResponseWidget(window, Cancel);
            if (cancelWhileBlocked && cancel != 0 && NativeMethods.InitialHintSensitive(cancel) != 0)
            {
                if (NativeMethods.Visible(cancel) == 0)
                {
                    throw new InvalidOperationException("The GTK Cancel button is hidden during root preparation.");
                }

                NativeMethods.ClickButton(cancel);
                return;
            }

            if (cancelWhileBlocked)
            {
                throw new InvalidOperationException($"Pending cancel unavailable: window={window}, cancel={cancel}, visible={Visible}, enabled={CancelEnabled}, content={ContentDisabled}.");
            }

            gate.Release();
        }
    }

    /// <summary>The observations of a single pending-root run.</summary>
    /// <param name="Accepted">Whether the dialog accepted.</param>
    /// <param name="WorkerThread">Whether the probe ran off the UI thread.</param>
    /// <param name="TimedOut">Whether the probe timed out.</param>
    /// <param name="Visible">Whether the chooser was visible.</param>
    /// <param name="ContentDisabled">Whether its content was disabled.</param>
    /// <param name="AcceptDisabled">Whether acceptance was disabled.</param>
    /// <param name="CancelEnabled">Whether cancellation was enabled.</param>
    /// <param name="ReturnedWhileBlocked">Whether the dialog returned before release.</param>
    /// <param name="TreeAfterRelease">Whether the root tree appeared after release.</param>
    /// <param name="ControlsRestored">Whether controls were restored.</param>
    /// <param name="LateTreeAfterCancellation">Whether a cancelled worker attached a tree.</param>
    /// <param name="CorrectFile">Whether acceptance returned the expected file.</param>
    /// <param name="KeysDisconnected">Whether the temporary key handlers were retired.</param>
    private sealed record FileRootPendingResult(
        bool Accepted,
        bool WorkerThread,
        bool TimedOut,
        bool Visible,
        bool ContentDisabled,
        bool AcceptDisabled,
        bool CancelEnabled,
        bool ReturnedWhileBlocked,
        bool TreeAfterRelease,
        bool ControlsRestored,
        bool LateTreeAfterCancellation,
        bool CorrectFile,
        bool KeysDisconnected);
}
