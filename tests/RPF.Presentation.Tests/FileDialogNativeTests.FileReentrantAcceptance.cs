// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The number of expected callbacks and native acceptance signals.</summary>
    private const int ReentrantCallbackCount = 2;

    /// <summary>The nested callback entry marker.</summary>
    private const int NestedEntry = 2;

    /// <summary>The nested callback exit marker.</summary>
    private const int NestedExit = 3;

    /// <summary>The outer callback exit marker.</summary>
    private const int OuterExit = 4;

    /// <summary>A native file response inside a veto runs a nested caller callback.</summary>
    /// <param name="vetoNested">Whether the nested acceptance is vetoed.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeFileAcceptDuringVetoCallbackIsRetained(bool vetoNested)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1" ||
            Environment.GetEnvironmentVariable("RPF_FILE_REENTRANT_ACCEPTANCE_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Linux display with RPF_FILE_DIALOG_NATIVE_TESTS=1 and RPF_FILE_REENTRANT_ACCEPTANCE_TESTS=1.");
            return;
        }

        var data = Environment.GetEnvironmentVariable(DataHomeVariable);
        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(data, Path.GetTempPath()) || !GlibUsesRecentDirectory(data!) ||
            !IsIsolatedRecentDirectory(state, Path.GetTempPath()) || string.Equals(data, state, StringComparison.Ordinal))
        {
            Skip.Test("Set XDG_DATA_HOME and XDG_STATE_HOME to separate fresh, empty rpf-dialog-test-* temporary directories.");
            return;
        }

        FileReentrantAcceptanceObservation? observation = null;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                observation = ExerciseFileReentrantAcceptance(vetoNested);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        await Assert.That(thread.Join(TimeSpan.FromSeconds(VetoResponseRaceTimeoutSeconds))).IsTrue();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        await Assert.That(observation).IsNotNull();
        var actual = observation!;
        await Assert.That(actual.Signals).IsEqualTo(ReentrantCallbackCount);
        await Assert.That(actual.SignalsDuringCallback).IsEqualTo(1);
        await Assert.That(actual.Callbacks).IsEqualTo(ReentrantCallbackCount);
        await Assert.That(actual.Order.SequenceEqual([1, NestedEntry, NestedExit, OuterExit])).IsTrue();
        await Assert.That(actual.CallerThread).IsTrue();
        await Assert.That(actual.TimedOut).IsFalse();
        await Assert.That(actual.Result).IsEqualTo(!vetoNested);

        // This checks RPF TryAccept's outer-veto rollback, not an unverified WPF
        // final-selection contract for a recursively accepted native response.
        await Assert.That(actual.Restored).IsTrue();
    }

    /// <summary>Submits a second native response synchronously inside the first FileOk.</summary>
    /// <param name="vetoNested">Whether to veto the nested response.</param>
    /// <returns>The native and managed ordering observations.</returns>
    private static FileReentrantAcceptanceObservation ExerciseFileReentrantAcceptance(bool vetoNested)
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-reentrant-acceptance-");
        try
        {
            var original = Path.Combine(root.FullName, "original.txt");
            var selected = Path.Combine(root.FullName, "selected.txt");
            File.WriteAllText(original, "original");
            File.WriteAllText(selected, "selected");
            var dialog = new OpenFileDialog { FileName = original, InitialDirectory = root.FullName, Filter = "Text|*.txt|All|*.*", AddToRecent = false };
            var scenario = new FileReentrantAcceptanceScenario(selected, vetoNested);
            dialog.FileOk += scenario.OnFileOk;
            var result = Drive(() => dialog.ShowDialog(), scenario.Step);
            return scenario.Observe(result, dialog.FileName == original && dialog.FileNames.SequenceEqual([original]) && dialog.FilterIndex == 1);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Drives and records a nested file acceptance.</summary>
    /// <param name="selected">The selected file.</param>
    /// <param name="vetoNested">Whether the nested callback vetoes acceptance.</param>
    private sealed class FileReentrantAcceptanceScenario(string selected, bool vetoNested)
    {
        /// <summary>The modal caller thread.</summary>
        private readonly int _caller = Environment.CurrentManagedThreadId;

        /// <summary>The callback order.</summary>
        private readonly List<int> _order = [];

        /// <summary>The rooted native signal observer.</summary>
        private VetoResponseHandler? _observer;

        /// <summary>Whether callbacks ran on the caller thread.</summary>
        private bool _callerThread = true;

        /// <summary>The managed callback count.</summary>
        private int _callbacks;

        /// <summary>Whether the outer callback is active.</summary>
        private int _active;

        /// <summary>The native acceptance count.</summary>
        private int _signals;

        /// <summary>The native acceptance count during the callback.</summary>
        private int _signalsDuringCallback;

        /// <summary>Whether the first response was submitted.</summary>
        private bool _submitted;

        /// <summary>Whether cancellation was submitted.</summary>
        private bool _cancelled;

        /// <summary>Whether the driver exhausted its wait.</summary>
        private bool _timedOut;

        /// <summary>The active native chooser.</summary>
        private nint _chooser;

        /// <summary>Handles the managed acceptance callback.</summary>
        /// <param name="sender">The dialog.</param>
        /// <param name="args">The cancellation arguments.</param>
        public void OnFileOk(object? sender, CancelEventArgs args)
        {
            _callerThread &= Environment.CurrentManagedThreadId == _caller;
            _callbacks++;
            if (_callbacks != 1)
            {
                _order.Add(NestedEntry);
                args.Cancel = vetoNested;
                _order.Add(NestedExit);
                return;
            }

            _order.Add(1);
            args.Cancel = true;
            Volatile.Write(ref _active, 1);
            try
            {
                _ = RunOnGtkWorker(() =>
                {
                    NativeMethods.Respond(_chooser, Accept);
                    return true;
                });
            }
            finally
            {
                Volatile.Write(ref _active, 0);
                _order.Add(OuterExit);
            }
        }

        /// <summary>Drives the chooser on the GTK thread.</summary>
        /// <param name="window">The native window.</param>
        /// <param name="message">Whether the window is a message dialog.</param>
        /// <param name="tick">The current driver tick.</param>
        public void Step(nint window, bool message, int tick)
        {
            if (_cancelled)
            {
                return;
            }

            if (ShouldCancel(message, tick))
            {
                _timedOut |= !message && tick >= MaximumTicks - 1;
                _cancelled = true;
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (_submitted || tick < SelectionTick)
            {
                return;
            }

            _ = Call(SetFileNameMethod, window, selected);
            if (!SelectedNames(window).SequenceEqual([selected], StringComparer.Ordinal))
            {
                return;
            }

            _chooser = window;
            _observer = OnResponse;
            _ = NativeMethods.CloseTestConnect(window, "response", Marshal.GetFunctionPointerForDelegate(_observer), 0, 0, 0);
            _submitted = true;
            NativeMethods.Respond(window, Accept);
        }

        /// <summary>Collects the outcome while retaining the native delegate.</summary>
        /// <param name="result">The modal result.</param>
        /// <param name="restored">Whether the original selection was restored.</param>
        /// <returns>The recorded outcome.</returns>
        public FileReentrantAcceptanceObservation Observe(bool? result, bool restored)
        {
            GC.KeepAlive(_observer);
            return new(result, _callbacks, _signals, _signalsDuringCallback, _order.ToArray(), _callerThread, _timedOut, restored);
        }

        /// <summary>Determines whether the driver should cancel the dialog.</summary>
        /// <param name="message">Whether a message dialog is displayed.</param>
        /// <param name="tick">The current driver tick.</param>
        /// <returns>Whether cancellation is required.</returns>
        private bool ShouldCancel(bool message, int tick) => message || tick >= MaximumTicks - 1 ||
            (vetoNested && _callbacks == ReentrantCallbackCount && Volatile.Read(ref _active) == 0);

        /// <summary>Records native acceptance signals.</summary>
        /// <param name="dialog">The chooser.</param>
        /// <param name="response">The response identifier.</param>
        /// <param name="data">The native callback data.</param>
        private void OnResponse(nint dialog, int response, nint data)
        {
            if (response != Accept)
            {
                return;
            }

            _signals++;
            _signalsDuringCallback += Volatile.Read(ref _active);
        }
    }

    /// <summary>The observed response ordering and outer-veto rollback.</summary>
    /// <param name="Result">The modal result.</param>
    /// <param name="Callbacks">The managed callback count.</param>
    /// <param name="Signals">The native acceptance count.</param>
    /// <param name="SignalsDuringCallback">The native acceptance count inside FileOk.</param>
    /// <param name="Order">The callback entry and exit ordering.</param>
    /// <param name="CallerThread">Whether both callbacks used the modal caller thread.</param>
    /// <param name="TimedOut">Whether automation exhausted its bounded wait.</param>
    /// <param name="Restored">Whether the outer veto restored the original managed state.</param>
    private sealed record FileReentrantAcceptanceObservation(bool? Result, int Callbacks, int Signals, int SignalsDuringCallback, int[] Order, bool CallerThread, bool TimedOut, bool Restored);
}
