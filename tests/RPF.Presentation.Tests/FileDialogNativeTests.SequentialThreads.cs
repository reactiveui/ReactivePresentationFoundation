// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises separate callers of the native GTK chooser.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The time limit for one native dialog caller.</summary>
    private const int SequentialDialogTimeoutSeconds = 30;

    /// <summary>The parent-owned directory inherited by an isolated native child.</summary>
    private const string SequentialChildRootVariable = "RPF_FOLDER_SEQUENTIAL_CHILD_ROOT";

    /// <summary>The GLib timeout callback.</summary>
    /// <param name="data">The unused callback state.</param>
    /// <returns>Whether the timeout remains active.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SequentialTimeout(nint data);

    /// <summary>Separate dialog instances can be shown after their predecessor's caller exits.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SequentialFolderDialogsUseDifferentCallerThreads()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FOLDER_SEQUENTIAL_THREADS_TESTS") != "1")
        {
            Skip.Test("Run in a fresh process on an isolated GTK display with RPF_FOLDER_SEQUENTIAL_THREADS_TESTS=1.");
            return;
        }

        var data = Environment.GetEnvironmentVariable(DataHomeVariable);
        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (data is null || !IsIsolatedRecentDirectory(data, Path.GetTempPath()) ||
            !IsIsolatedRecentDirectory(state, Path.GetTempPath()) ||
            string.Equals(data, state, StringComparison.Ordinal) || !GlibUsesRecentDirectory(data))
        {
            Skip.Test("Use separate fresh rpf-dialog-test-* data and state directories under the system temporary directory.");
            return;
        }

        const string ChildVariable = "RPF_FOLDER_SEQUENTIAL_CANCELLATION_CHILD";
        if (Environment.GetEnvironmentVariable(ChildVariable) != "1")
        {
            await RunSequentialChild(ChildVariable, nameof(SequentialFolderDialogsUseDifferentCallerThreads));
            return;
        }

        VerifySequentialChildControl();
        var first = await ShowOnNewThread();
        await Assert.That(first.Result).IsFalse();
        var second = await ShowOnNewThread();
        await Assert.That(second.Result).IsFalse();
        await Assert.That(second.Caller).IsNotSameReferenceAs(first.Caller);
        WriteSequentialChildSuccess(nameof(SequentialFolderDialogsUseDifferentCallerThreads));
    }

    /// <summary>Changed native selections and FolderOk remain on each sequential caller dispatcher.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SequentialFolderAcceptanceUsesEachCallerThread()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FOLDER_SEQUENTIAL_ACCEPTANCE_TESTS") != "1")
        {
            Skip.Test("Run in a fresh process on an isolated GTK display with RPF_FOLDER_SEQUENTIAL_ACCEPTANCE_TESTS=1.");
            return;
        }

        if (!HasSequentialRecentIsolation())
        {
            Skip.Test("Use separate fresh rpf-dialog-test-* data and state directories under the system temporary directory.");
            return;
        }

        const string ChildVariable = "RPF_FOLDER_SEQUENTIAL_ACCEPTANCE_CHILD";
        if (Environment.GetEnvironmentVariable(ChildVariable) != "1")
        {
            await RunSequentialChild(ChildVariable, nameof(SequentialFolderAcceptanceUsesEachCallerThread));
            return;
        }

        VerifySequentialChildControl();
        Thread? previous = null;
        foreach (var name in new[] { "first 日本語 100%", "second folder" })
        {
            var caller = await VerifySequentialSelection(name);
            if (previous is not null)
            {
                await Assert.That(caller).IsNotSameReferenceAs(previous);
            }

            previous = caller;
        }

        WriteSequentialChildSuccess(nameof(SequentialFolderAcceptanceUsesEachCallerThread));
    }

    /// <summary>Checks that native recent storage uses separate isolated directories.</summary>
    /// <returns>Whether both XDG locations satisfy the native-test isolation guard.</returns>
    private static bool HasSequentialRecentIsolation()
    {
        var data = Environment.GetEnvironmentVariable(DataHomeVariable);
        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        return data is not null && IsIsolatedRecentDirectory(data, Path.GetTempPath()) &&
            IsIsolatedRecentDirectory(state, Path.GetTempPath()) &&
            !string.Equals(data, state, StringComparison.Ordinal) && GlibUsesRecentDirectory(data);
    }

    /// <summary>Bounds the entire native experiment so a failed caller cannot survive into later tests.</summary>
    /// <param name="childVariable">The recursion guard inherited by the child.</param>
    /// <param name="testName">The exact sequential scenario run by the child.</param>
    /// <returns>The asynchronous child verification.</returns>
    private static async Task RunSequentialChild(string childVariable, string testName)
    {
        const int ChildTimeoutMilliseconds = 70_000;
        var milliseconds = Environment.GetEnvironmentVariable("RPF_FOLDER_SEQUENTIAL_CHILD_TIMEOUT_MILLISECONDS");
        var duration = milliseconds is null ? ChildTimeoutMilliseconds : int.Parse(milliseconds, CultureInfo.InvariantCulture);
        if (duration is <= 0 or > ChildTimeoutMilliseconds)
        {
            throw new InvalidOperationException("Sequential child timeout must be positive and at most 70000 milliseconds.");
        }

        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot locate the current test host.");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        if (Path.GetFileNameWithoutExtension(executable) == "dotnet")
        {
            start.ArgumentList.Add(typeof(FileDialogNativeTests).Assembly.Location);
        }

        start.Environment[childVariable] = "1";
        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add($"/*/*/FileDialogNativeTests/{testName}");
        start.ArgumentList.Add("--minimum-expected-tests");
        start.ArgumentList.Add("1");
        start.ArgumentList.Add("--results-directory");
        var results = Path.Combine(Path.GetTempPath(), $"rpf-sequential-child-{Guid.NewGuid():N}");
        start.ArgumentList.Add(results);
        start.Environment[SequentialChildRootVariable] = results;
        using var child = Process.Start(start) ?? throw new InvalidOperationException("Could not start the isolated sequential chooser test.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(duration));
        var output = child.StandardOutput.ReadToEndAsync(timeout.Token);
        var error = child.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
#if NET11_0_OR_GREATER
            var status = await child.WaitForExitStatusAsync(timeout.Token);
            await Assert.That(status.Canceled).IsFalse();
            var diagnostics = await output + await error;
            await Assert.That(status.Signal).IsNull().Because(diagnostics);
            await Assert.That(status.ExitCode).IsEqualTo(0).Because(diagnostics);
#else
            await child.WaitForExitAsync(timeout.Token);
            var diagnostics = await output + await error;
            await Assert.That(child.ExitCode).IsEqualTo(0).Because(diagnostics);
#endif
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(results, "completed"), timeout.Token)).IsEqualTo(testName);
        }
        finally
        {
            await CleanupSequentialChild(child, results);
        }
    }

    /// <summary>Reaps the child before removing its owned files, including an exited-process cancellation race.</summary>
    /// <param name="child">The isolated native child.</param>
    /// <param name="results">Its uniquely owned results and selection tree directory.</param>
    /// <returns>The asynchronous cleanup.</returns>
    private static async Task CleanupSequentialChild(Process child, string results)
    {
        try
        {
            if (!child.HasExited)
            {
                try
                {
                    child.Kill(entireProcessTree: true);
                }
                catch (Exception exception) when ((exception is InvalidOperationException or Win32Exception) && child.HasExited)
                {
                    await child.WaitForExitAsync();
                }

#if NET11_0_OR_GREATER
                _ = await child.WaitForExitStatusAsync();
#else
                await child.WaitForExitAsync();
#endif
            }
        }
        finally
        {
            if (Directory.Exists(results))
            {
                Directory.Delete(results, recursive: true);
            }
        }
    }

    /// <summary>Writes a success witness only after every native child assertion has passed.</summary>
    /// <param name="testName">The successfully completed scenario.</param>
    private static void WriteSequentialChildSuccess(string testName)
    {
        var root = Environment.GetEnvironmentVariable(SequentialChildRootVariable) ??
            throw new InvalidOperationException("Sequential native tests must run through their isolated child wrapper.");
        File.WriteAllText(Path.Combine(root, "completed"), testName);
    }

    /// <summary>Injects an explicit child failure only when running the harness control.</summary>
    private static void VerifySequentialChildControl()
    {
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_SEQUENTIAL_CHILD_FAILURE_TEST") != "1")
        {
            return;
        }

        throw new InvalidOperationException("Requested sequential child failure control.");
    }

    /// <summary>Verifies a changed native selection on one caller.</summary>
    /// <param name="name">The folder selected through GTK.</param>
    /// <returns>The caller thread.</returns>
    private static async Task<Thread> VerifySequentialSelection(string name)
    {
        string? selected = null;
        Thread? callbackThread = null;
        string? observed = null;
        string? final = null;
        string[] nativeSelection = [];
        var callbacks = 0;
        var result = await ShowOnNewThread(reportFailure => WithSequentialFolderTree(
            name,
            (root, initial, selectedPath) =>
            {
                selected = selectedPath;
                var dialog = new OpenFolderDialog { AddToRecent = false, FolderName = initial, InitialDirectory = root, Title = "RPF sequential acceptance test" };
                dialog.FolderOk += (_, _) =>
                {
                    callbackThread = Thread.CurrentThread;
                    observed = dialog.FolderName;
                    callbacks++;
                };
                var accepted = ShowOnGtkContext(dialog, selected, names => nativeSelection = names, reportFailure);
                final = dialog.FolderName;
                return accepted;
            }));
        if (selected is null)
        {
            throw new InvalidOperationException("The native caller did not record its selected directory.");
        }

        await Assert.That(result.Result).IsTrue();
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(callbackThread).IsSameReferenceAs(result.Caller);
        await Assert.That(nativeSelection).IsEquivalentTo([selected]);
        await Assert.That(observed).IsEqualTo(selected);
        await Assert.That(final).IsEqualTo(selected);
        return result.Caller;
    }

    /// <summary>Keeps the temporary tree owned by the caller until its dialog exits.</summary>
    /// <param name="name">The selected folder name.</param>
    /// <param name="show">The dialog operation with root, initial and selected paths.</param>
    /// <returns>The dialog result.</returns>
    private static bool? WithSequentialFolderTree(string name, Func<string, string, string, bool?> show)
    {
        var childRoot = Environment.GetEnvironmentVariable(SequentialChildRootVariable) ??
            throw new InvalidOperationException("Sequential acceptance must run through its isolated child wrapper.");
        var root = Directory.CreateDirectory(Path.Combine(childRoot, $"selection-{Guid.NewGuid():N}"));
        try
        {
            return show(root.FullName, root.CreateSubdirectory("initial folder").FullName, root.CreateSubdirectory(name).FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Shows a chooser on a fresh caller thread, then waits for that thread to exit.</summary>
    /// <param name="show">The dialog operation, or null to show and cancel a new chooser.</param>
    /// <returns>The result and the thread that created the dialog.</returns>
    private static async Task<(bool? Result, Thread Caller)> ShowOnNewThread(Func<Action<Exception>, bool?>? show = null)
    {
        var completion = new TaskCompletionSource<(bool?, Thread)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                Action<Exception> reportFailure = exception => completion.TrySetException(exception);
                var result = show is null ? ShowOnGtkContext(null, reportFailure: reportFailure) : show(reportFailure);
                _ = completion.TrySetResult((result, Thread.CurrentThread));
            }
            catch (Exception exception)
            {
                _ = completion.TrySetException(exception);
            }
        }) { IsBackground = true };
        caller.Start();
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(SequentialDialogTimeoutSeconds));
        caller.Join();
        return result;
    }

    /// <summary>Responds to a real chooser from its GLib context.</summary>
    /// <param name="acceptDialog">The folder dialog to accept, or null to cancel a new dialog.</param>
    /// <param name="changedSelection">The native selection to request after observing the initial entry.</param>
    /// <param name="observeSelection">Records the independently read native selection before acceptance.</param>
    /// <param name="reportFailure">Reports an automation failure even if native dialog creation is blocked.</param>
    /// <returns>The public dialog result.</returns>
    private static bool? ShowOnGtkContext(OpenFolderDialog? acceptDialog, string? changedSelection = null, Action<string[]>? observeSelection = null, Action<Exception>? reportFailure = null)
    {
        var shownDialog = acceptDialog ?? new OpenFolderDialog { AddToRecent = false };
        shownDialog.Title = $"RPF sequential folder test {Guid.NewGuid():N}";
        var automation = new SequentialChooserAutomation(acceptDialog, changedSelection, observeSelection, reportFailure, shownDialog.Title);
        SequentialTimeout callback = automation.Tick;
        var source = NativeMethods.AddSequentialTimeout(TickMilliseconds, Marshal.GetFunctionPointerForDelegate(callback), 0);
        try
        {
            var result = shownDialog.ShowDialog();
            automation.ThrowIfFailed();
            return result;
        }
        finally
        {
            automation.Stop(source);
            GC.KeepAlive(callback);
        }
    }

    /// <summary>GLib functions used to schedule automation on its owning context.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads a window title for exact per-show automation scoping.</summary>
        /// <param name="window">The native window.</param>
        /// <returns>The borrowed UTF-8 title.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_title")]
        internal static partial nint SequentialWindowTitle(nint window);

        /// <summary>Schedules a callback on the default GLib context.</summary>
        /// <param name="interval">The interval in milliseconds.</param>
        /// <param name="callback">The rooted callback pointer.</param>
        /// <param name="data">The callback argument.</param>
        /// <returns>The source identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_timeout_add")]
        internal static partial uint AddSequentialTimeout(uint interval, nint callback, nint data);

        /// <summary>Removes a pending GLib source.</summary>
        /// <param name="source">The source identifier.</param>
        /// <returns>Whether the source existed.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_source_remove")]
        internal static partial int RemoveSequentialSource(uint source);
    }

    /// <summary>Owns native automation state and contains managed failures at the unmanaged callback boundary.</summary>
    /// <param name="dialog">The accepted dialog, or null for cancellation.</param>
    /// <param name="changedSelection">The replacement native selection.</param>
    /// <param name="observeSelection">Records the independently read native selection.</param>
    /// <param name="reportFailure">Reports failures to the managed waiter.</param>
    /// <param name="title">The unique title identifying this show operation.</param>
    private sealed class SequentialChooserAutomation(OpenFolderDialog? dialog, string? changedSelection, Action<string[]>? observeSelection, Action<Exception>? reportFailure, string title)
    {
        /// <summary>Serializes callback execution and source removal.</summary>
        private readonly Lock _gate = new();

        /// <summary>Bounds automation before the caller wait expires.</summary>
        private readonly Stopwatch _elapsed = Stopwatch.StartNew();

        /// <summary>The entry text required before proceeding.</summary>
        private string? _expected = dialog?.FolderName;

        /// <summary>The captured managed automation failure.</summary>
        private Exception? _failure;

        /// <summary>Whether the source has stopped.</summary>
        private bool _stopped;

        /// <summary>Whether native selection has been requested.</summary>
        private bool _selectionRequested;

        /// <summary>The number of observed chooser ticks.</summary>
        private int _ticks;

        /// <summary>Runs one tick without allowing managed failures to cross the native boundary.</summary>
        /// <param name="_">Unused callback state.</param>
        /// <returns>Whether another tick is needed.</returns>
        internal int Tick(nint _)
        {
            lock (_gate)
            {
                if (_stopped || _elapsed.Elapsed.TotalSeconds >= SequentialDialogTimeoutSeconds)
                {
                    _stopped = true;
                    return 0;
                }

                nint window = 0;
                try
                {
                    var windows = NativeMethods.Windows();
                    try
                    {
                        window = FindOwnWindow(windows);
                        if (_failure is not null)
                        {
                            _stopped = CancelAfterFailure(window);
                            return _stopped ? 0 : 1;
                        }

                        CheckDeadline();
                        return window == 0 ? 1 : DriveWindow(window);
                    }
                    finally
                    {
                        NativeMethods.FreeWindows(windows);
                    }
                }
                catch (Exception exception)
                {
                    _failure = exception;
                    _stopped = CancelAfterFailure(window);
                    reportFailure?.Invoke(_failure);
                    return _stopped ? 0 : 1;
                }
            }
        }

        /// <summary>Stops the source while preventing a callback from racing dialog cleanup.</summary>
        /// <param name="source">The GLib source.</param>
        internal void Stop(uint source)
        {
            lock (_gate)
            {
                if (!_stopped && source != 0)
                {
                    _ = NativeMethods.RemoveSequentialSource(source);
                }

                _stopped = true;
            }
        }

        /// <summary>Surfaces automation failures on the managed caller.</summary>
        internal void ThrowIfFailed()
        {
            if (_failure is null)
            {
                return;
            }

            throw new InvalidOperationException("Sequential chooser automation failed.", _failure);
        }

        /// <summary>Requests cancellation after recording the original automation failure.</summary>
        /// <param name="window">The observed chooser, if any.</param>
        /// <returns>Whether cancellation could be requested.</returns>
        private bool CancelAfterFailure(nint window)
        {
            if (window == 0)
            {
                return false;
            }

            try
            {
                NativeMethods.Respond(window, Cancel);
                return true;
            }
            catch (Exception exception)
            {
                var previous = _failure;
                _failure = previous is null ? exception : new AggregateException(previous, exception);
                return false;
            }
        }

        /// <summary>Changes native selection once, then waits for independent native observations before acceptance.</summary>
        /// <param name="window">The native chooser window.</param>
        /// <returns>Whether another tick is needed.</returns>
        private int DriveWindow(nint window)
        {
            var entry = dialog is null ? 0 : FindFolderNameEntry(window);
            _ticks++;
            if (!EntryReady(entry))
            {
                return 1;
            }

            if (changedSelection is not null && !_selectionRequested)
            {
                _ = Call(SetFileNameMethod, window, changedSelection);
                _selectionRequested = true;
                _expected = Path.GetFileName(changedSelection);
                return 1;
            }

            if (changedSelection is not null && !SelectionReady(window))
            {
                return 1;
            }

            _stopped = true;
            NativeMethods.Respond(window, dialog is null ? Cancel : Accept);
            return 0;
        }

        /// <summary>Checks the observed entry independently of the public model.</summary>
        /// <param name="entry">The native entry.</param>
        /// <returns>Whether the expected entry text is visible.</returns>
        private bool EntryReady(nint entry) => dialog is null || (_ticks >= SelectionTick && entry != 0 && EntryText(entry) == _expected);

        /// <summary>Finds only the window owned by this exact show operation.</summary>
        /// <param name="windows">The borrowed top-level window list.</param>
        /// <returns>The matching window, or zero.</returns>
        private nint FindOwnWindow(nint windows)
        {
            for (var node = windows; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var window = Marshal.ReadIntPtr(node);
                if (Marshal.PtrToStringUTF8(NativeMethods.SequentialWindowTitle(window)) == title)
                {
                    return window;
                }
            }

            return 0;
        }

        /// <summary>Reads and records the exact native selected path.</summary>
        /// <param name="window">The chooser.</param>
        /// <returns>Whether GTK has applied the replacement selection.</returns>
        private bool SelectionReady(nint window)
        {
            var names = SelectedNames(window);
            if (names.Length != 1 || names[0] != changedSelection)
            {
                return false;
            }

            observeSelection?.Invoke(names);
            return true;
        }

        /// <summary>Stops automation before the caller wait expires.</summary>
        private void CheckDeadline()
        {
            const int CancellationMarginSeconds = 5;
            if (_elapsed.Elapsed.TotalSeconds < SequentialDialogTimeoutSeconds - CancellationMarginSeconds)
            {
                return;
            }

            throw new TimeoutException("Sequential chooser automation did not observe its expected native state.");
        }
    }
}
