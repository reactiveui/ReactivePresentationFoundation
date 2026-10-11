// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The bounded native interaction deadline in seconds.</summary>
    private const int ShutdownCompletionSeconds = 30;

    /// <summary>The caller thread termination deadline in seconds.</summary>
    private const int ShutdownJoinSeconds = 5;

    /// <summary>A public chooser remains usable while the caller raises ShutdownStarted.</summary>
    /// <param name="accept">Whether native automation submits a selection.</param>
    /// <param name="veto">Whether FolderOk vetoes the selection before native cancellation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task NativeFolderDialogOperatesDuringCallerShutdownStarted(bool accept, bool veto)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1")
        {
            Skip.Test("Requires an isolated Linux display and RPF_FILE_DIALOG_NATIVE_TESTS=1.");
            return;
        }

        // Keep the fixture for diagnostics; native chooser automation never touches user folders.
        var root = Directory.CreateTempSubdirectory("rpf-folder-shutdown-").FullName;
        var selected = Directory.CreateDirectory(Path.Combine(root, "selected")).FullName;
        var previous = Directory.CreateDirectory(Path.Combine(root, "previous")).FullName;
        var completion = new TaskCompletionSource<FolderShutdownObservation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                completion.SetResult(ExerciseFolderShutdown(root, selected, previous, accept, veto));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        caller.Start();

        var actual = await completion.Task.WaitAsync(TimeSpan.FromSeconds(ShutdownCompletionSeconds));
        await Assert.That(caller.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds))).IsTrue();
        await Assert.That(actual.Started).IsFalse();
        await Assert.That(actual.Finished).IsFalse();
        await Assert.That(actual.ChooserSeen).IsTrue();
        await Assert.That(actual.NativeOnWorker).IsTrue();
        await Assert.That(actual.Result).IsEqualTo(accept && !veto);
        await Assert.That(actual.CallbackCount).IsEqualTo(accept ? 1 : 0);
        await Assert.That(actual.FinalName).IsEqualTo(accept && !veto ? selected : previous);
        await Assert.That(actual.ShutdownCompleted).IsTrue();
        await Assert.That(actual.FinishedCount).IsEqualTo(1);
        await Assert.That(actual.CallerWindowPumps).IsGreaterThan(0);
        if (!accept)
        {
            return;
        }

        await Assert.That(actual.CallbackOnCaller).IsTrue();
        await Assert.That(actual.CallbackName).IsEqualTo(selected);
        await Assert.That(actual.CallbackStarted).IsFalse();
        await Assert.That(actual.CallbackFinished).IsFalse();
    }

    /// <summary>Runs one public chooser within the shutdown-started event.</summary>
    /// <param name="root">The fixture root.</param>
    /// <param name="selected">The tentative selection.</param>
    /// <param name="previous">The original selection.</param>
    /// <param name="accept">Whether automation submits acceptance.</param>
    /// <param name="veto">Whether the callback rejects acceptance.</param>
    /// <returns>The observed native and dispatcher behavior.</returns>
    private static FolderShutdownObservation ExerciseFolderShutdown(string root, string selected, string previous, bool accept, bool veto)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        using var windows = new GtkCallerWindowPumpContext();
        var observation = new FolderShutdownObservation();
        var acceptanceSubmitted = 0;
        using var callbackCompleted = new ManualResetEventSlim();
        var dialog = new OpenFolderDialog { InitialDirectory = root, FolderName = previous, AddToRecent = false };
        dialog.FolderOk += (_, args) =>
        {
            observation.CallbackCount++;
            observation.CallbackOnCaller = dispatcher.CheckAccess();
            observation.CallbackName = dialog.FolderName;
            observation.CallbackStarted = dispatcher.HasShutdownStarted;
            observation.CallbackFinished = dispatcher.HasShutdownFinished;
            args.Cancel = veto;
            callbackCompleted.Set();
        };
        dispatcher.ShutdownFinished += (_, _) => observation.FinishedCount++;
        dispatcher.ShutdownStarted += (_, _) =>
        {
            observation.Started = dispatcher.HasShutdownStarted;
            observation.Finished = dispatcher.HasShutdownFinished;
            var pumpsBefore = windows.PumpCount;
            observation.Result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                observation.ChooserSeen = true;
                observation.NativeOnWorker = !dispatcher.CheckAccess();
                if (message || !accept || (veto && callbackCompleted.IsSet))
                {
                    NativeMethods.Respond(window, Cancel);
                    return;
                }

                if (tick < SelectionTick || Volatile.Read(ref acceptanceSubmitted) != 0)
                {
                    return;
                }

                _ = Call("SetFileName", window, selected);
                if (!SelectedNames(window).Contains(selected, StringComparer.Ordinal) ||
                    Interlocked.Exchange(ref acceptanceSubmitted, 1) != 0)
                {
                    return;
                }

                NativeMethods.Respond(window, Accept);
            });
            observation.FinalName = dialog.FolderName;
            observation.CallerWindowPumps = windows.PumpCount - pumpsBefore;
        };
        windows.Show();
        dispatcher.InvokeShutdown();
        observation.ShutdownCompleted = dispatcher.HasShutdownStarted && dispatcher.HasShutdownFinished;
        return observation;
    }

    /// <summary>Captures observations without making assertions inside native callbacks.</summary>
    private sealed class FolderShutdownObservation
    {
        /// <summary>Gets or sets the Started observation.</summary>
        public bool Started { get; set; }

        /// <summary>Gets or sets the Finished observation.</summary>
        public bool Finished { get; set; }

        /// <summary>Gets or sets the ChooserSeen observation.</summary>
        public bool ChooserSeen { get; set; }

        /// <summary>Gets or sets the NativeOnWorker observation.</summary>
        public bool NativeOnWorker { get; set; }

        /// <summary>Gets or sets the Result observation.</summary>
        public bool? Result { get; set; }

        /// <summary>Gets or sets the CallbackCount observation.</summary>
        public int CallbackCount { get; set; }

        /// <summary>Gets or sets the CallbackOnCaller observation.</summary>
        public bool CallbackOnCaller { get; set; }

        /// <summary>Gets or sets the CallbackName observation.</summary>
        public string? CallbackName { get; set; }

        /// <summary>Gets or sets the CallbackStarted observation.</summary>
        public bool CallbackStarted { get; set; }

        /// <summary>Gets or sets the CallbackFinished observation.</summary>
        public bool CallbackFinished { get; set; }

        /// <summary>Gets or sets the FinalName observation.</summary>
        public string? FinalName { get; set; }

        /// <summary>Gets or sets the ShutdownCompleted observation.</summary>
        public bool ShutdownCompleted { get; set; }

        /// <summary>Gets or sets the FinishedCount observation.</summary>
        public int FinishedCount { get; set; }

        /// <summary>Gets or sets actual caller window host pumps while the chooser is active.</summary>
        public int CallerWindowPumps { get; set; }
    }
}
