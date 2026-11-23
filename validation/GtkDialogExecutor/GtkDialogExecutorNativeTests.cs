// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Executor = Microsoft.Win32.GtkDialogExecutor;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Verifies actual GTK choosers on the dedicated dispatcher in an isolated process.</summary>
[NotInParallel]
public sealed partial class GtkDialogExecutorNativeTests
{
    /// <summary>The GTK cancellation response.</summary>
    private const int Cancel = -6;

    /// <summary>The environment variable identifying the isolated child result.</summary>
    private const string ChildMarkerVariable = "RPF_GTK_EXECUTOR_CHILD_MARKER";

    /// <summary>The maximum child process duration in seconds.</summary>
    private const int ChildTimeoutSeconds = 90;

    /// <summary>The GLib automation interval in milliseconds.</summary>
    private const uint Interval = 50;

    /// <summary>The maximum duration of a native test operation.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>The GLib timeout callback.</summary>
    /// <param name="data">The unused callback state.</param>
    /// <returns>Whether the timeout remains active.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int TimeoutCallback(nint data);

    /// <summary>Two nested GTK choosers use the same executor and both cancel cleanly.</summary>
    /// <param name="cancellationToken">The test runner's cancellation token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedNativeChoosersShareExecutorThread(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_GTK_EXECUTOR_NATIVE_TESTS") != "1")
        {
            Skip.Test("Run in a fresh process on an isolated GTK display with RPF_GTK_EXECUTOR_NATIVE_TESTS=1.");
            return;
        }

        var marker = Environment.GetEnvironmentVariable(ChildMarkerVariable);
        if (marker is null)
        {
            await RunChild(cancellationToken);
            return;
        }

        if (!IsIsolatedChild(marker))
        {
            throw new InvalidOperationException("The child result path is not an isolated temporary path.");
        }

        await VerifyNestedChoosers();
        await using var created = new FileStream(marker, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    /// <summary>Runs the native probe in a child that can be terminated if GTK wedges.</summary>
    /// <param name="cancellationToken">The test runner's cancellation token.</param>
    /// <returns>The asynchronous child-process operation.</returns>
    private static async Task RunChild(CancellationToken cancellationToken)
    {
        var directory = Directory.CreateTempSubdirectory("rpf-gtk-executor-child-");
        var preserveDirectory = false;
        var succeeded = false;
        try
        {
            var marker = Path.Combine(directory.FullName, "success");
            using var process = CreateChild(directory.FullName, marker);
            _ = process.Start();
            Exception? waitFailure = null;
            try
            {
                await WaitForChild(process, directory.FullName, cancellationToken);
            }
            catch (Exception exception)
            {
                waitFailure = exception;
            }

            Exception? stopFailure = null;
            if (!process.HasExited)
            {
                preserveDirectory = true;
                try
                {
                    await StopChild(process);
                    preserveDirectory = false;
                }
                catch (Exception exception)
                {
                    stopFailure = exception;
                }
            }

            ThrowFailures(waitFailure, stopFailure);
            var status = await process.WaitForExitStatusAsync(cancellationToken);
            var diagnostics = $"Child output and results are associated with {directory.FullName}.";
            await Assert.That(status.Signal).IsNull().Because(diagnostics);
            await Assert.That(status.ExitCode).IsEqualTo(0).Because(diagnostics);
            await Assert.That(File.Exists(marker)).IsTrue().Because(diagnostics);
            succeeded = true;
        }
        finally
        {
            if (succeeded && !preserveDirectory)
            {
                directory.Delete(recursive: true);
            }
        }
    }

    /// <summary>Creates the child process configuration with private GTK state.</summary>
    /// <param name="root">The owned temporary directory.</param>
    /// <param name="marker">The child success marker.</param>
    /// <returns>The unstarted child process.</returns>
    private static Process CreateChild(string root, string marker)
    {
        var process = new Process
        {
            StartInfo = new(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };
        process.StartInfo.ArgumentList.Add(typeof(GtkDialogExecutorNativeTests).Assembly.Location);
        process.StartInfo.ArgumentList.Add("--treenode-filter");
        process.StartInfo.ArgumentList.Add("/*/*/GtkDialogExecutorNativeTests/NestedNativeChoosersShareExecutorThread");
        process.StartInfo.ArgumentList.Add("--results-directory");
        process.StartInfo.ArgumentList.Add(root);
        process.StartInfo.ArgumentList.Add("--report-trx");
        process.StartInfo.Environment[ChildMarkerVariable] = marker;
        ConfigureChildIsolation(process.StartInfo, root);
        return process;
    }

    /// <summary>Creates fresh private GTK state for the child process.</summary>
    /// <param name="start">The child process configuration.</param>
    /// <param name="root">The owned temporary directory.</param>
    private static void ConfigureChildIsolation(ProcessStartInfo start, string root)
    {
        foreach (var (variable, name) in new[]
        {
            ("XDG_DATA_HOME", "data"),
            ("XDG_STATE_HOME", "state"),
            ("XDG_CONFIG_HOME", "config"),
            ("XDG_CACHE_HOME", "cache"),
        })
        {
            var path = Path.Combine(root, name);
            _ = Directory.CreateDirectory(path);
            start.Environment[variable] = path;
        }

        start.Environment["GSETTINGS_BACKEND"] = "memory";
    }

    /// <summary>Waits for the child without losing timeout context.</summary>
    /// <param name="process">The child process.</param>
    /// <param name="directory">The retained diagnostic directory.</param>
    /// <param name="cancellationToken">The runner's cancellation token.</param>
    /// <returns>The asynchronous wait.</returns>
    private static async Task WaitForChild(Process process, string directory, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(ChildTimeoutSeconds));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"GTK child exceeded {ChildTimeoutSeconds} seconds; results are under {directory}.", exception);
        }
    }

    /// <summary>Terminates the owned child and waits a bounded time for its exit.</summary>
    /// <param name="process">The child process.</param>
    /// <returns>The asynchronous stop.</returns>
    private static async Task StopChild(Process process)
    {
        process.Kill(entireProcessTree: true);
        using var timeout = new CancellationTokenSource(Timeout);
        await process.WaitForExitAsync(timeout.Token);
    }

    /// <summary>Preserves both the original failure and any cleanup failure.</summary>
    /// <param name="failure">The operation failure.</param>
    /// <param name="cleanup">The cleanup failure.</param>
    private static void ThrowFailures(Exception? failure, Exception? cleanup)
    {
        if (failure is not null && cleanup is not null)
        {
            throw new AggregateException("The native test and cleanup both failed.", failure, cleanup);
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        if (cleanup is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(cleanup).Throw();
    }

    /// <summary>Shows nested choosers after the child has established isolation.</summary>
    /// <returns>The asynchronous native test.</returns>
    private static async Task VerifyNestedChoosers()
    {
        var executor = Executor.Start(static () => { });
        var outerVisible = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var innerVisible = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowOuter = 0;
        var allowInner = 0;
        var outer = executor.InvokeAsync(() => ShowAndCancel(
            () => Volatile.Read(ref allowOuter) != 0,
            () => outerVisible.TrySetResult()));
        Exception? failure = null;
        Exception? cleanup = null;
        try
        {
            await WaitForVisibility(outerVisible.Task, outer);
            await Assert.That(outer.IsCompleted).IsFalse();
            var inner = executor.InvokeAsync(() => ShowAndCancel(
                () => Volatile.Read(ref allowInner) != 0,
                () => innerVisible.TrySetResult()));
            await WaitForVisibility(innerVisible.Task, inner);
            await Assert.That(outer.IsCompleted).IsFalse();
            await Assert.That(inner.IsCompleted).IsFalse();
            Volatile.Write(ref allowInner, 1);
            var nested = await inner.WaitAsync(Timeout);
            Volatile.Write(ref allowOuter, 1);
            var first = await outer.WaitAsync(Timeout);
            await Assert.That(first.Result).IsFalse();
            await Assert.That(first.Visible).IsTrue();
            await Assert.That(nested.Result).IsFalse();
            await Assert.That(nested.Visible).IsTrue();
            await Assert.That(nested.Thread).IsSameReferenceAs(first.Thread);
            await VerifyNativeCallerDrain(executor);
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            Volatile.Write(ref allowInner, 1);
            Volatile.Write(ref allowOuter, 1);
            try
            {
                await executor.DisposeAsync().AsTask().WaitAsync(Timeout);
            }
            catch (Exception exception)
            {
                cleanup = exception;
            }
        }

        ThrowFailures(failure, cleanup);
    }

    /// <summary>Observes startup failures instead of waiting for a window that cannot appear.</summary>
    /// <param name="visible">The visibility signal.</param>
    /// <param name="operation">The chooser operation.</param>
    /// <returns>The asynchronous wait.</returns>
    private static async Task WaitForVisibility(Task visible, Task operation)
    {
        var winner = await Task.WhenAny(visible, operation).WaitAsync(Timeout);
        if (!ReferenceEquals(winner, operation))
        {
            return;
        }

        await operation.WaitAsync(Timeout);
        throw new InvalidOperationException("The chooser completed before it became visible.");
    }

    /// <summary>Shows a real backend and responds on its owning GTK context.</summary>
    /// <param name="mayCancel">Whether the test may cancel the chooser.</param>
    /// <param name="shown">Reports that GTK made the chooser visible.</param>
    /// <returns>The result, visibility observation and owner thread.</returns>
    private static (bool Result, bool Visible, Thread Thread) ShowAndCancel(Func<bool> mayCancel, Action shown)
    {
        var backendType = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFileDialog", throwOnError: true)!;
        using var backend = (IDisposable)Activator.CreateInstance(
            backendType,
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [new OpenFolderDialog { AddToRecent = false }],
            null)!;
        var dialog = (nint)backendType.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
        var visible = false;
        var responded = false;
        TimeoutCallback callback = _ =>
        {
            if (NativeMethods.Visible(dialog) == 0)
            {
                return 1;
            }

            if (!visible)
            {
                visible = true;
                shown();
            }

            if (!mayCancel())
            {
                return 1;
            }

            responded = true;
            NativeMethods.Respond(dialog, Cancel);
            return 0;
        };
        var source = NativeMethods.AddTimeout(Interval, Marshal.GetFunctionPointerForDelegate(callback), 0);
        try
        {
            var result = (bool)backendType.GetMethod("Show", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(backend, null)!;
            return (result, visible, Thread.CurrentThread);
        }
        finally
        {
            if (!responded && source != 0)
            {
                _ = NativeMethods.RemoveSource(source);
            }

            GC.KeepAlive(callback);
        }
    }

    /// <summary>Checks that a child directory is not a link and is initially empty.</summary>
    /// <param name="path">The proposed directory.</param>
    /// <returns>Whether the directory is safe for this native test.</returns>
    private static bool IsFreshDirectory(string path)
    {
        if (!Directory.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
        {
            return false;
        }

        using var entries = Directory.EnumerateFileSystemEntries(path).GetEnumerator();
        return !entries.MoveNext();
    }

    /// <summary>Checks the child marker and its private GTK state directories.</summary>
    /// <param name="path">The proposed marker.</param>
    /// <returns>Whether the path has the expected shape.</returns>
    private static bool IsIsolatedChild(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is null || !IsChildRoot(path, directory))
        {
            return false;
        }

        foreach (var (variable, name) in new[]
        {
            ("XDG_DATA_HOME", "data"),
            ("XDG_STATE_HOME", "state"),
            ("XDG_CONFIG_HOME", "config"),
            ("XDG_CACHE_HOME", "cache"),
        })
        {
            var expected = Path.Combine(directory, name);
            if (!string.Equals(Environment.GetEnvironmentVariable(variable), expected, StringComparison.Ordinal) || !IsFreshDirectory(expected))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks the marker and the temporary root before inspecting child state.</summary>
    /// <param name="path">The marker path.</param>
    /// <param name="directory">The proposed root.</param>
    /// <returns>Whether the root has the expected isolated shape.</returns>
    private static bool IsChildRoot(string path, string directory) =>
        Path.GetFileName(path) == "success" && Directory.Exists(directory) &&
        (File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0 &&
        string.Equals(Path.GetFullPath(path), path, StringComparison.Ordinal) &&
        string.Equals(Path.GetDirectoryName(directory), Path.TrimEndingDirectorySeparator(Path.GetTempPath()), StringComparison.Ordinal) &&
        Path.GetFileName(directory).StartsWith("rpf-gtk-executor-child-", StringComparison.Ordinal) &&
        Environment.GetEnvironmentVariable("GSETTINGS_BACKEND") == "memory";

    /// <summary>GTK and GLib functions used only on the executor thread.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Schedules a callback on the default GLib context.</summary>
        /// <param name="interval">The interval in milliseconds.</param>
        /// <param name="callback">The rooted callback pointer.</param>
        /// <param name="data">The callback argument.</param>
        /// <returns>The source identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_timeout_add")]
        internal static partial uint AddTimeout(uint interval, nint callback, nint data);

        /// <summary>Removes a pending GLib source.</summary>
        /// <param name="source">The source identifier.</param>
        /// <returns>Whether the source existed.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_source_remove")]
        internal static partial int RemoveSource(uint source);

        /// <summary>Reads whether the GTK widget is visible.</summary>
        /// <param name="widget">The widget to inspect.</param>
        /// <returns>Nonzero when visible.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_visible")]
        internal static partial int Visible(nint widget);

        /// <summary>Submits a native dialog response.</summary>
        /// <param name="dialog">The dialog.</param>
        /// <param name="response">The response identifier.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_response")]
        internal static partial void Respond(nint dialog, int response);
    }
}
