// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises separate callers of the native GTK chooser.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The time limit for one native dialog caller.</summary>
    private const int SequentialDialogTimeoutSeconds = 30;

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

        var first = await ShowOnNewThread();
        await Assert.That(first.Result).IsFalse();
        var second = await ShowOnNewThread();
        await Assert.That(second.Result).IsFalse();
        await Assert.That(second.Caller).IsNotSameReferenceAs(first.Caller);
    }

    /// <summary>Accepted selections and FolderOk remain on each sequential caller dispatcher.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SequentialFolderAcceptanceUsesEachCallerThread()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FOLDER_SEQUENTIAL_ACCEPTANCE_TESTS") != "1")
        {
            Skip.Test("Run in a fresh process on an isolated GTK display with RPF_FOLDER_SEQUENTIAL_ACCEPTANCE_TESTS=1.");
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

        var root = Directory.CreateTempSubdirectory("rpf-sequential-acceptance-");
        try
        {
            Thread? previous = null;
            foreach (var name in new[] { "first 日本語 100%", "second folder" })
            {
                var selected = Directory.CreateDirectory(Path.Combine(root.FullName, name)).FullName;
                Thread? callbackThread = null;
                string? observed = null;
                string? final = null;
                var callbacks = 0;
                var result = await ShowOnNewThread(() =>
                {
                    var dialog = new OpenFolderDialog { AddToRecent = false, FolderName = selected, Title = "RPF sequential acceptance test" };
                    dialog.FolderOk += (_, _) =>
                    {
                        callbackThread = Thread.CurrentThread;
                        observed = dialog.FolderName;
                        callbacks++;
                    };
                    var accepted = ShowOnGtkContext(dialog);
                    final = dialog.FolderName;
                    return accepted;
                });
                await Assert.That(result.Result).IsTrue();
                await Assert.That(callbacks).IsEqualTo(1);
                await Assert.That(callbackThread).IsSameReferenceAs(result.Caller);
                await Assert.That(observed).IsEqualTo(selected);
                await Assert.That(final).IsEqualTo(selected);
                if (previous is not null)
                {
                    await Assert.That(result.Caller).IsNotSameReferenceAs(previous);
                }

                previous = result.Caller;
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Shows a chooser on a fresh caller thread, then waits for that thread to exit.</summary>
    /// <param name="show">The dialog operation, or null to show and cancel a new chooser.</param>
    /// <returns>The result and the thread that created the dialog.</returns>
    private static async Task<(bool? Result, Thread Caller)> ShowOnNewThread(Func<bool?>? show = null)
    {
        var completion = new TaskCompletionSource<(bool?, Thread)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                completion.SetResult(((show ?? ShowAndCancelOnGtkContext)(), Thread.CurrentThread));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        caller.Start();
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(SequentialDialogTimeoutSeconds));
        caller.Join();
        return result;
    }

    /// <summary>Cancels the displayed chooser from its GLib context.</summary>
    /// <returns>The public dialog result.</returns>
    private static bool? ShowAndCancelOnGtkContext()
        => ShowOnGtkContext(null);

    /// <summary>Responds to a real chooser from its GLib context.</summary>
    /// <param name="acceptDialog">The folder dialog to accept, or null to cancel a new dialog.</param>
    /// <returns>The public dialog result.</returns>
    private static bool? ShowOnGtkContext(OpenFolderDialog? acceptDialog)
    {
        var gate = new object();
        var stopped = false;
        var completed = false;
        var ticks = 0;
        var expected = acceptDialog?.FolderName;
        SequentialTimeout callback = _ =>
        {
            lock (gate)
            {
                if (stopped)
                {
                    return 0;
                }

                var windows = NativeMethods.Windows();
                try
                {
                    var window = FindWindow(windows, message: false);
                    if (window == 0)
                    {
                        return 1;
                    }

                    var entry = acceptDialog is null ? 0 : FindFolderNameEntry(window);
                    ticks++;
                    if (acceptDialog is not null &&
                        (ticks < SelectionTick || entry == 0 || EntryText(entry) != expected))
                    {
                        return 1;
                    }

                    completed = true;
                    NativeMethods.Respond(window, acceptDialog is null ? Cancel : Accept);
                    return 0;
                }
                finally
                {
                    NativeMethods.FreeWindows(windows);
                }
            }
        };
        var source = NativeMethods.AddSequentialTimeout(TickMilliseconds, Marshal.GetFunctionPointerForDelegate(callback), 0);
        try
        {
            return (acceptDialog ?? new OpenFolderDialog { AddToRecent = false, Title = "RPF sequential folder test" }).ShowDialog();
        }
        finally
        {
            lock (gate)
            {
                stopped = true;
                if (!completed && source != 0)
                {
                    _ = NativeMethods.RemoveSequentialSource(source);
                }
            }

            GC.KeepAlive(callback);
        }
    }

    /// <summary>GLib functions used to schedule automation on its owning context.</summary>
    private static partial class NativeMethods
    {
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
}
