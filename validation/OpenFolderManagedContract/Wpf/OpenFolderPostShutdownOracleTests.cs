// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Observes a new ownerless chooser after dispatcher shutdown has completed.</summary>
[NotInParallel]
public sealed partial class OpenFolderPostShutdownOracleTests
{
    /// <summary>Maximum test completion time.</summary>
    private const int CompletionSeconds = 35;

    /// <summary>Maximum STA thread join time.</summary>
    private const int JoinSeconds = 5;

    /// <summary>Time before cancelling an observed chooser.</summary>
    private const int WatchdogMilliseconds = 10_000;

    /// <summary>Initial delay before searching for the chooser.</summary>
    private const int InitialProbeMilliseconds = 100;

    /// <summary>Interval between chooser searches.</summary>
    private const int ProbeMilliseconds = 200;

    /// <summary>Runs the opt-in interactive observation on an isolated STA.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowDialogAfterCompletedShutdown()
    {
        if (!OperatingSystem.IsWindows() || !Environment.GetCommandLineArgs().Contains("RPF_FOLDER_POST_SHUTDOWN_ORACLE=1", StringComparer.Ordinal))
        {
            Skip.Test("Requires interactive Windows and RPF_FOLDER_POST_SHUTDOWN_ORACLE=1.");
            return;
        }

        var completion = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionSeconds));
        var started = Array.FindIndex(observed, static line => line.Contains("started=False finished=False ShutdownStarted", StringComparison.Ordinal));
        var finished = Array.FindIndex(observed, static line => line.Contains("started=True finished=False ShutdownFinished", StringComparison.Ordinal));
        var shutdownReturned = Array.FindIndex(observed, static line => line.Contains("started=True finished=True InvokeShutdown-return", StringComparison.Ordinal));
        var entered = Array.FindIndex(observed, static line => line.Contains("started=True finished=True ShowDialog-enter", StringComparison.Ordinal));
        var chooser = Array.FindIndex(observed, static line => line.Contains("started=True finished=True chooser-observed", StringComparison.Ordinal));
        var closed = Array.FindIndex(observed, static line => line.Contains("started=True finished=True watchdog-close-exact-chooser", StringComparison.Ordinal));
        var returned = Array.FindIndex(observed, static line => line.Contains("started=True finished=True ShowDialog-return result=False", StringComparison.Ordinal));
        await Assert.That(started >= 0 && started < finished && finished < shutdownReturned && shutdownReturned < entered &&
            entered < chooser && chooser < closed && closed < returned).IsTrue();
        await Assert.That(Array.Exists(observed, static line => line.Contains(" FolderOk", StringComparison.Ordinal))).IsFalse();
        await Assert.That(Array.Exists(observed, static line => line.Contains("exception=", StringComparison.Ordinal))).IsFalse();
        await Assert.That(thread.Join(TimeSpan.FromSeconds(JoinSeconds))).IsTrue();
    }

    /// <summary>Records shutdown and the later chooser outcome.</summary>
    /// <returns>The observation journal.</returns>
    private static string[] Observe()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var title = $"WPF post shutdown chooser {Environment.ProcessId}";
        var observations = new List<string>();
        var began = Environment.TickCount64;
        var sequence = 0;
        void Record(string message)
        {
            var line = $"POST-SHUTDOWN seq={Interlocked.Increment(ref sequence)} elapsed={Environment.TickCount64 - began} " +
                $"started={dispatcher.HasShutdownStarted} finished={dispatcher.HasShutdownFinished} {message}";
            lock (observations)
            {
                observations.Add(line);
                File.AppendAllText(Path.Combine(Path.GetTempPath(), $"rpf-post-shutdown-{Environment.ProcessId}.log"), line + Environment.NewLine);
            }
        }

        dispatcher.ShutdownStarted += (_, _) => Record("ShutdownStarted");
        dispatcher.ShutdownFinished += (_, _) => Record("ShutdownFinished");
        Record("InvokeShutdown-enter");
        dispatcher.InvokeShutdown();
        Record("InvokeShutdown-return");
        using var watchdog = CreateWatchdog(title, Record);

        try
        {
            var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"rpf-post-shutdown-folder-{Environment.ProcessId}"));
            var dialog = new OpenFolderDialog { Title = title, AddToRecent = false, InitialDirectory = folder.FullName };
            dialog.FolderOk += (_, _) => Record("FolderOk");
            Record("ShowDialog-enter");
            var result = dialog.ShowDialog();
            Record($"ShowDialog-return result={result}");
        }
        catch (Exception exception)
        {
            Record($"ShowDialog-exception={exception.GetType().FullName}:{exception.Message}");
        }

        lock (observations)
        {
            return observations.ToArray();
        }
    }

    /// <summary>Closes only the exact observed same-process chooser after a bounded interval.</summary>
    /// <param name="title">Unique chooser title.</param>
    /// <param name="record">Journal sink.</param>
    /// <returns>The watchdog timer.</returns>
    private static Timer CreateWatchdog(string title, Action<string> record)
    {
        var seen = 0L;
        return new(
        _ =>
        {
            var chooser = NativeMethods.FindWindow(null, title);
            if (chooser == 0)
            {
                return;
            }

            _ = NativeMethods.GetWindowThreadProcessId(chooser, out var processId);
            if (processId != Environment.ProcessId)
            {
                return;
            }

            if (Interlocked.CompareExchange(ref seen, Environment.TickCount64, 0) == 0)
            {
                record($"chooser-observed handle=0x{chooser:X} visible={NativeMethods.IsWindowVisible(chooser)} enabled={NativeMethods.IsWindowEnabled(chooser)}");
            }

            if (Environment.TickCount64 - Interlocked.Read(ref seen) < WatchdogMilliseconds)
            {
                return;
            }

            record($"watchdog-close-exact-chooser handle=0x{chooser:X}");
            _ = NativeMethods.PostMessage(chooser, 0x0010, 0, 0);
        },
        null,
        InitialProbeMilliseconds,
        ProbeMilliseconds);
    }

    /// <summary>Native window observation and cancellation.</summary>
    private static partial class NativeMethods
    {
        [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint FindWindow(string? className, string title);

        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetWindowThreadProcessId(nint window, out uint processId);

        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindowVisible(nint window);

        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindowEnabled(nint window);

        [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PostMessage(nint window, int message, nint word, nint value);
    }
}
