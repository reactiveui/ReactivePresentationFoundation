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
    /// <summary>The bounded wait for the native race exercise.</summary>
    private const int VetoResponseRaceTimeoutSeconds = 30;

    /// <summary>The native responses and managed callbacks required by the race.</summary>
    private const int ExpectedVetoResponseCount = 2;

    /// <summary>The native GTK dialog response signature.</summary>
    /// <param name="dialog">The emitting dialog.</param>
    /// <param name="response">The response identifier.</param>
    /// <param name="data">The signal data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void VetoResponseHandler(nint dialog, int response, nint data);

    /// <summary>A Select emitted during a veto invokes a nested acceptance callback.</summary>
    /// <param name="vetoNested">Whether the nested selection is vetoed too.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeFolderSelectDuringVetoCallbackIsRetained(bool vetoNested)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1" ||
            Environment.GetEnvironmentVariable("RPF_FOLDER_VETO_RESPONSE_RACE_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Linux display with RPF_FILE_DIALOG_NATIVE_TESTS=1 and RPF_FOLDER_VETO_RESPONSE_RACE_TESTS=1.");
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

        VetoResponseRaceObservation? observation = null;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                observation = ExerciseVetoResponseRace(vetoNested);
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

        // Check the controlled race happened before interpreting a missing managed acceptance.
        await Assert.That(actual.SelectSignalsDuringCallback).IsEqualTo(1);
        await Assert.That(actual.SelectSignals).IsEqualTo(ExpectedVetoResponseCount);
        await Assert.That(actual.TimedOut).IsFalse();
        await Assert.That(actual.Result).IsEqualTo(!vetoNested);
        await Assert.That(actual.CallbackCount).IsEqualTo(ExpectedVetoResponseCount);
        await Assert.That(actual.NestedCallback).IsTrue();
        await Assert.That(actual.Selected).IsEqualTo(string.Empty);
    }

    /// <summary>Emits exactly two real Select clicks, with the second inside the first caller callback.</summary>
    /// <param name="vetoNested">Whether to veto the nested selection.</param>
    /// <returns>The response, callback and timeout observations.</returns>
    private static VetoResponseRaceObservation ExerciseVetoResponseRace(bool vetoNested)
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-veto-response-");
        try
        {
            var selected = root.CreateSubdirectory("selected").FullName;
            var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, AddToRecent = false };
            nint chooser = 0;
            var callbackCount = 0;
            var callbackActive = 0;
            var nestedCallback = false;
            var selectSignals = 0;
            var signalsDuringCallback = 0;
            var submitted = false;
            var timedOut = false;
            VetoResponseHandler observer = (_, response, _) =>
            {
                if (response != 1)
                {
                    return;
                }

                selectSignals++;
                signalsDuringCallback += Volatile.Read(ref callbackActive);
            };
            dialog.FolderOk += (_, args) =>
            {
                nestedCallback |= callbackCount != 0 && Volatile.Read(ref callbackActive) != 0;
                CancelFirstFolderSelection(args, ref callbackCount, chooser, ref callbackActive, vetoNested);
            };

            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (vetoNested && callbackCount == ExpectedVetoResponseCount && Volatile.Read(ref callbackActive) == 0)
                {
                    NativeMethods.Respond(window, Cancel);
                    return;
                }

                if (message || tick >= MaximumTicks - 1)
                {
                    timedOut |= !message;
                    NativeMethods.Respond(window, Cancel);
                    return;
                }

                SubmitRaceSelection(window, tick, selected, observer, ref chooser, ref submitted);
            });
            GC.KeepAlive(observer);
            return new(result, callbackCount, selectSignals, signalsDuringCallback, timedOut, dialog.FolderName, nestedCallback);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Submits the first selection when the chooser has loaded it.</summary>
    /// <param name="window">The chooser.</param>
    /// <param name="tick">The current driver tick.</param>
    /// <param name="selected">The selected folder.</param>
    /// <param name="observer">The native response observer.</param>
    /// <param name="chooser">Receives the chooser used by the callback.</param>
    /// <param name="submitted">Records whether the first response was sent.</param>
    private static void SubmitRaceSelection(nint window, int tick, string selected, VetoResponseHandler observer, ref nint chooser, ref bool submitted)
    {
        if (submitted || tick < SelectionTick || !FolderChooserReady(window))
        {
            return;
        }

        _ = Call(SetFileNameMethod, window, selected);
        if (!SelectedNames(window).SequenceEqual([selected], StringComparer.Ordinal))
        {
            return;
        }

        chooser = window;
        _ = NativeMethods.CloseTestConnect(window, "response", Marshal.GetFunctionPointerForDelegate(observer), 0, 0, 0);
        submitted = true;
        ClickFolderSelect(window);
    }

    /// <summary>Vetoes the first selection after synchronously emitting the next native response.</summary>
    /// <param name="args">The managed acceptance event.</param>
    /// <param name="callbackCount">The current acceptance count.</param>
    /// <param name="chooser">The native chooser.</param>
    /// <param name="callbackActive">The independently observed callback activity.</param>
    /// <param name="vetoNested">Whether to veto the nested selection.</param>
    private static void CancelFirstFolderSelection(CancelEventArgs args, ref int callbackCount, nint chooser, ref int callbackActive, bool vetoNested)
    {
        callbackCount++;
        if (callbackCount != 1)
        {
            args.Cancel = vetoNested;
            return;
        }

        args.Cancel = true;
        Volatile.Write(ref callbackActive, 1);
        try
        {
            // The caller bridge pumps the GTK worker while this callback is active.
            // Synchronous dispatch orders the click before the first veto returns.
            _ = RunOnGtkWorker(() =>
            {
                ClickFolderSelect(chooser);
                return true;
            });
        }
        finally
        {
            Volatile.Write(ref callbackActive, 0);
        }
    }

    /// <summary>The independently counted native and managed acceptance observations.</summary>
    /// <param name="Result">The managed modal result.</param>
    /// <param name="CallbackCount">The managed acceptance callback count.</param>
    /// <param name="SelectSignals">The native Select signal count.</param>
    /// <param name="SelectSignalsDuringCallback">Native Select signals emitted inside the veto callback.</param>
    /// <param name="TimedOut">Whether bounded automation cancelled the stalled chooser.</param>
    /// <param name="Selected">The resulting managed folder.</param>
    /// <param name="NestedCallback">Whether the second callback ran inside the first.</param>
    private sealed record VetoResponseRaceObservation(bool? Result, int CallbackCount, int SelectSignals, int SelectSignalsDuringCallback, bool TimedOut, string Selected, bool NestedCallback);
}
