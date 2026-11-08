// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The action taken after observing a blocked startup.</summary>
    private enum FileInitialAction
    {
        /// <summary>Click the native Cancel button.</summary>
        Cancel,

        /// <summary>Dispose the backend.</summary>
        Dispose,

        /// <summary>Release the resolver and accept a file.</summary>
        Accept,
    }

    /// <summary>Checks file startup responsiveness, acceptance and cancellation with a held initial hint.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFileInitialPending()
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-initial-pending-");
        try
        {
            var results = new List<(FileInitialPendingResult Result, bool Early)>();
            foreach (var saving in new[] { false, true })
            {
                results.Add((ExerciseFileInitialPending(root.FullName, saving, FileInitialAction.Cancel), true));
                results.Add((ExerciseFileInitialPending(root.FullName, saving, FileInitialAction.Dispose), true));
                results.Add((ExerciseFileInitialPending(root.FullName, saving, FileInitialAction.Accept), false));
            }

            foreach (var (result, early) in results)
            {
                await Assert.That(result.WorkerThread).IsTrue();
                await Assert.That(result.TimedOut).IsFalse();
                await Assert.That(result.Ticks >= BlockedResponsiveTicks).IsTrue();
                await Assert.That(result.Visible).IsTrue();
                await Assert.That(result.ContentDisabled).IsTrue();
                await Assert.That(result.AcceptHidden).IsTrue();
                await Assert.That(result.CancelEnabled).IsTrue();
                await Assert.That(result.ForcedAcceptSent).IsTrue();
                await Assert.That(result.ReturnedWhileBlocked).IsEqualTo(early);
                await Assert.That(result.Accepted).IsEqualTo(!early);
                await Assert.That(result.CorrectFile).IsEqualTo(!early);
                await Assert.That(result.ControlsRestored).IsEqualTo(!early);
                await Assert.That(result.WorkerFinished).IsTrue();
                await Assert.That(result.DisposedAfterLateCompletion).IsTrue();
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Runs one file chooser with its initial location resolver held.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="saving">Whether this is a save chooser.</param>
    /// <param name="action">The action to take while the resolver is held.</param>
    /// <returns>The observed native and managed state.</returns>
    private static FileInitialPendingResult ExerciseFileInitialPending(string root, bool saving, FileInitialAction action)
    {
        var file = Path.Combine(root, saving ? "initial-save.txt" : "initial-open.txt");
        if (!saving)
        {
            File.WriteAllText(file, "test");
        }

        FileDialog model = saving ? new SaveFileDialog() : new OpenFileDialog();
        model.InitialDirectory = root;
        model.AddToRecent = false;
        var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
        Func<string, string?> resolver = gate.Resolve;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, resolver, null, null, null, null], null)!;
        var state = new FileInitialPendingObservation(gate, backend, action, saving, file, root);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += state.ObserveBlocked;
        timer.Start();
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            var returnedWhileBlocked = gate.Started && !gate.Released && !gate.Finished;
            var correctFile = accepted && ((string[])Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!).SequenceEqual([file]);
            backend.Dispose();
            gate.Release();
            var finished = gate.WaitForFinish();
            PumpFileInitialCompletion();
            var dialog = (nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            return new(
                accepted,
                correctFile,
                gate.WorkerThread,
                gate.TimedOut,
                state.Ticks,
                state.Visible,
                state.ContentDisabled,
                state.AcceptHidden,
                state.CancelEnabled,
                state.ForcedAcceptSent,
                returnedWhileBlocked,
                state.ControlsRestored,
                finished,
                dialog == 0);
        }
        finally
        {
            timer.Stop();
            gate.Release();
            _ = gate.WaitForFinish();
        }
    }

    /// <summary>Allows any posted late resolver completion to run after disposal.</summary>
    private static void PumpFileInitialCompletion()
    {
        var frame = new DispatcherFrame();
        var ticks = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += (_, _) =>
        {
            ticks++;
            if (ticks < BlockedResponsiveTicks)
            {
                return;
            }

            frame.Continue = false;
        };
        timer.Start();
        try
        {
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            timer.Stop();
        }
    }

    /// <summary>Checks whether the native cancel button can be used.</summary>
    /// <param name="cancel">The cancel button.</param>
    /// <returns>Whether the button is visible and sensitive.</returns>
    private static bool IsCancelAvailable(nint cancel) =>
        cancel != 0 && NativeMethods.Visible(cancel) != 0 && NativeMethods.InitialHintSensitive(cancel) != 0;

    /// <summary>Records the state of a file chooser during its pending initial lookup.</summary>
    /// <param name="gate">The controlled resolver.</param>
    /// <param name="backend">The chooser backend.</param>
    /// <param name="action">The operation after observing the blocked chooser.</param>
    /// <param name="saving">Whether this is a save chooser.</param>
    /// <param name="file">The expected selected file.</param>
    /// <param name="root">The expected initial folder.</param>
    private sealed class FileInitialPendingObservation(InitialHintGate gate, IDisposable backend, FileInitialAction action, bool saving, string file, string root)
    {
        /// <summary>Whether the controls have been sampled.</summary>
        private bool _sampled;

        /// <summary>Whether the file selection has been requested.</summary>
        private bool _requested;

        /// <summary>Gets the number of responsive dispatcher ticks while held.</summary>
        internal int Ticks { get; private set; }

        /// <summary>Gets whether the chooser was visible while held.</summary>
        internal bool Visible { get; private set; }

        /// <summary>Gets whether chooser content remained insensitive while held.</summary>
        internal bool ContentDisabled { get; private set; }

        /// <summary>Gets whether the GTK accept response remained hidden while held.</summary>
        internal bool AcceptHidden { get; private set; }

        /// <summary>Gets whether Cancel remained visible and sensitive while held.</summary>
        internal bool CancelEnabled { get; private set; }

        /// <summary>Gets whether a forced accept response was sent while held.</summary>
        internal bool ForcedAcceptSent { get; private set; }

        /// <summary>Gets whether the controls were restored after resolution.</summary>
        internal bool ControlsRestored { get; private set; }

        /// <summary>Samples the chooser while the resolver is held.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="args">The timer arguments.</param>
        internal void ObserveBlocked(object? sender, EventArgs args)
        {
            if (!gate.Started || gate.Released)
            {
                return;
            }

            var windows = NativeMethods.Windows();
            try
            {
                var window = FindWindow(windows, message: false);
                if (window == 0)
                {
                    return;
                }

                ObserveControls(window);
                if (!ForcedAcceptSent)
                {
                    ForcedAcceptSent = true;
                    NativeMethods.Respond(window, Accept);
                }

                if (Ticks < BlockedResponsiveTicks)
                {
                    return;
                }

                CompleteBlocked(window);
            }
            finally
            {
                NativeMethods.FreeWindows(windows);
            }
        }

        /// <summary>Accepts a file once the requested folder has loaded.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || !gate.Released || action != FileInitialAction.Accept || tick < SelectionTick || CurrentFolder(window) != root)
            {
                return;
            }

            if (!_requested)
            {
                _requested = true;
                RequestFile(window);
                return;
            }

            ObserveRestored(window);
        }

        /// <summary>Samples the native controls during resolution.</summary>
        /// <param name="window">The chooser.</param>
        private void ObserveControls(nint window)
        {
            Ticks++;
            var chooser = FindHiddenChooser(window);
            var accept = NativeMethods.ResponseWidget(window, Accept);
            var cancel = NativeMethods.ResponseWidget(window, Cancel);
            Visible = true;
            ContentDisabled = (!_sampled || ContentDisabled) && chooser != 0 && NativeMethods.InitialHintSensitive(chooser) == 0;
            AcceptHidden = (!_sampled || AcceptHidden) && accept != 0 && NativeMethods.Visible(accept) == 0;
            CancelEnabled = (!_sampled || CancelEnabled) && IsCancelAvailable(cancel);
            _sampled = true;
        }

        /// <summary>Cancels, disposes, or releases the held resolver.</summary>
        /// <param name="window">The chooser.</param>
        private void CompleteBlocked(nint window)
        {
            if (action == FileInitialAction.Cancel)
            {
                NativeMethods.ClickButton(NativeMethods.ResponseWidget(window, Cancel));
                return;
            }

            if (action == FileInitialAction.Dispose)
            {
                backend.Dispose();
                return;
            }

            gate.Release();
        }

        /// <summary>Requests the file or save name.</summary>
        /// <param name="window">The chooser.</param>
        private void RequestFile(nint window)
        {
            if (saving)
            {
                _ = Call("CurrentName", window, Path.GetFileName(file));
                return;
            }

            _ = Call("SetFileName", window, file);
        }

        /// <summary>Accepts when native controls have been restored.</summary>
        /// <param name="window">The chooser.</param>
        private void ObserveRestored(nint window)
        {
            var chooser = FindHiddenChooser(window);
            var accept = NativeMethods.ResponseWidget(window, Accept);
            ControlsRestored = chooser != 0 && accept != 0 && NativeMethods.Visible(accept) != 0 &&
                NativeMethods.InitialHintSensitive(chooser) != 0 && NativeMethods.InitialHintSensitive(accept) != 0;
            if (!ControlsRestored)
            {
                return;
            }

            NativeMethods.ClickButton(accept);
        }
    }

    /// <summary>Captures the results of one file startup scenario.</summary>
    /// <param name="Accepted">Whether the dialog accepted.</param>
    /// <param name="CorrectFile">Whether the expected file was selected.</param>
    /// <param name="WorkerThread">Whether the resolver ran off the GTK thread.</param>
    /// <param name="TimedOut">Whether the resolver timed out.</param>
    /// <param name="Ticks">The number of responsive dispatcher ticks.</param>
    /// <param name="Visible">Whether the chooser appeared while held.</param>
    /// <param name="ContentDisabled">Whether chooser content was insensitive.</param>
    /// <param name="AcceptHidden">Whether the accept button was hidden.</param>
    /// <param name="CancelEnabled">Whether Cancel was visible and sensitive.</param>
    /// <param name="ForcedAcceptSent">Whether a forced accept response was sent.</param>
    /// <param name="ReturnedWhileBlocked">Whether the dialog returned while held.</param>
    /// <param name="ControlsRestored">Whether controls were restored after resolution.</param>
    /// <param name="WorkerFinished">Whether the resolver finished after release.</param>
    /// <param name="DisposedAfterLateCompletion">Whether the dialog remained disposed after pumping.</param>
    private sealed record FileInitialPendingResult(
        bool Accepted,
        bool CorrectFile,
        bool WorkerThread,
        bool TimedOut,
        int Ticks,
        bool Visible,
        bool ContentDisabled,
        bool AcceptHidden,
        bool CancelEnabled,
        bool ForcedAcceptSent,
        bool ReturnedWhileBlocked,
        bool ControlsRestored,
        bool WorkerFinished,
        bool DisposedAfterLateCompletion);
}
