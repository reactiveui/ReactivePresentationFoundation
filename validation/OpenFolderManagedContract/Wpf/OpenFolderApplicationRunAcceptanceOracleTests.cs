// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Observes shutdown requested while a real native folder chooser is active.</summary>
[NotInParallel]
public sealed partial class OpenFolderApplicationRunAcceptanceOracleTests
{
    /// <summary>Completion timeout.</summary>
    private const int CompletionSeconds = 110;

    /// <summary>The independent hard-deadline exit status.</summary>
    private const int DeadlineExitCode = 124;

    /// <summary>Join timeout.</summary>
    private const int JoinSeconds = 5;

    /// <summary>Owner width.</summary>
    private const int OwnerWidth = 420;

    /// <summary>Owner height.</summary>
    private const int OwnerHeight = 220;

    /// <summary>Watchdog deadline.</summary>
    private const int WatchdogMilliseconds = 90_000;

    /// <summary>Probe interval.</summary>
    private const int ProbeMilliseconds = 200;

    /// <summary>Native GetWindow command for the owner.</summary>
    private const uint GetWindowOwner = 4;

    /// <summary>Delay before sampling a surviving chooser.</summary>
    private const int SettledProbeMilliseconds = 1_000;

    /// <summary>Runs an opt-in isolated STA observation with an exact-window watchdog.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcceptNativeChooserAfterShutdownReturns()
    {
        if (!OperatingSystem.IsWindows() || !Environment.GetCommandLineArgs().Contains("RPF_FOLDER_APPLICATION_RUN_ACCEPTANCE_ORACLE=1", StringComparer.Ordinal))
        {
            Skip.Test("Requires interactive Windows and RPF_FOLDER_APPLICATION_RUN_ACCEPTANCE_ORACLE=1.");
            return;
        }

        var owned = Environment.GetCommandLineArgs().Contains("RPF_FOLDER_APPLICATION_RUN_OWNED=1", StringComparer.Ordinal);
        var completion = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe(owned));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionSeconds));
        await Validate(observed, owned);
        await Assert.That(thread.Join(TimeSpan.FromSeconds(JoinSeconds))).IsTrue();
    }

    /// <summary>Checks the observed native lifecycle contract.</summary>
    /// <param name="observed">Ordered observation journal.</param>
    /// <param name="owned">Whether the chooser has an owner.</param>
    /// <returns>The assertion task.</returns>
    private static async Task Validate(string[] observed, bool owned)
    {
        var entered = Array.FindIndex(observed, static line => line.EndsWith(" InvokeShutdown-enter", StringComparison.Ordinal));
        var started = Array.FindIndex(observed, static line => line.EndsWith(" ShutdownStarted", StringComparison.Ordinal));
        var finished = Array.FindIndex(observed, static line => line.EndsWith(" ShutdownFinished", StringComparison.Ordinal));
        var returned = Array.FindIndex(observed, static line => line.Contains(" InvokeShutdown-return ", StringComparison.Ordinal));
        var accepted = Array.FindIndex(observed, static line => line.Contains(" FolderOk ", StringComparison.Ordinal));
        var dialogReturned = Array.FindIndex(observed, static line => line.Contains(" ShowDialog-return result=", StringComparison.Ordinal));
        await Assert.That(entered >= 0 && entered < started && started < returned && returned < accepted && accepted < dialogReturned && dialogReturned < finished).IsTrue();
        await Assert.That(observed[started].Contains("started=False finished=False", StringComparison.Ordinal)).IsTrue();
        await Assert.That(observed[finished].Contains("started=True finished=False", StringComparison.Ordinal)).IsTrue();
        await Assert.That(observed[returned].Contains("started=True finished=False InvokeShutdown-return chooserAlive=True", StringComparison.Ordinal)).IsTrue();
        await Assert.That(observed[dialogReturned].Contains("started=True finished=False ShowDialog-return result=True", StringComparison.Ordinal)).IsTrue();
        await Assert.That(Array.FindLastIndex(observed, static line => line.Contains(" FolderOk ", StringComparison.Ordinal))).IsEqualTo(accepted);
        await Assert.That(observed[accepted].Contains("started=True finished=False FolderOk count=1 originalCaller=True access=True", StringComparison.Ordinal)).IsTrue();
        await Assert.That(observed[dialogReturned].Contains("selectionMatches=True", StringComparison.Ordinal)).IsTrue();
        await Assert.That(Array.Exists(observed, static line => line.Contains("watchdog-", StringComparison.Ordinal))).IsFalse();
        await Assert.That(Array.Exists(observed, static line => line.Contains("exception=", StringComparison.Ordinal))).IsFalse();
        await Assert.That(Array.Exists(observed, static line => line.Contains(" chooser-after-request ", StringComparison.Ordinal))).IsTrue();
        await Assert.That(observed[0].Contains($"owned={owned}", StringComparison.Ordinal)).IsTrue();
        await Assert.That(Array.Exists(observed, static line => line.Contains("started=True finished=True Application.Run-return exitCode=0", StringComparison.Ordinal))).IsTrue();
    }

    /// <summary>Journals ordering without assuming a native shutdown outcome.</summary>
    /// <param name="owned">Whether to supply an owner.</param>
    /// <returns>The ordered observation journal.</returns>
    private static string[] Observe(bool owned)
    {
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var dispatcher = application.Dispatcher;
        var title = $"WPF application run acceptance chooser {Environment.ProcessId} {owned}";
        Window? owner = owned ? new Window { Title = $"WPF application run acceptance owner {Environment.ProcessId}", Width = OwnerWidth, Height = OwnerHeight } : null;
        owner?.Show();
        var observations = new List<string>();
        var sequence = 0;
        var triggered = 0;
        var began = Environment.TickCount64;
        void Record(string label)
        {
            lock (observations)
            {
                sequence++;
                var line = $"APPLICATION-RUN-ACCEPTANCE owned={owned} seq={sequence} elapsed={Environment.TickCount64 - began} " +
                    $"started={dispatcher.HasShutdownStarted} finished={dispatcher.HasShutdownFinished} {label}";
                observations.Add(line);
                File.AppendAllText(Path.Combine(Path.GetTempPath(), $"rpf-application-run-acceptance-{Environment.ProcessId}-{owned}.log"), line + Environment.NewLine);
            }
        }
        dispatcher.ShutdownStarted += (_, _) => Record("ShutdownStarted");
        dispatcher.ShutdownFinished += (_, _) => Record("ShutdownFinished");
        using var hardDeadline = new Timer(static _ => Environment.Exit(DeadlineExitCode), null, TimeSpan.FromSeconds(CompletionSeconds), Timeout.InfiniteTimeSpan);
        using var watchdog = CreateWatchdog(dispatcher, title, began, Record, () => Interlocked.Exchange(ref triggered, 1));
        _ = dispatcher.BeginInvoke(() =>
        {
            Record("ShowDialog-enter");
            ShowChooser(dispatcher, title, owner, Record);
        });
        Record("Application.Run-enter");
        var exitCode = application.Run();
        Record($"Application.Run-return exitCode={exitCode}");
        Record($"observation-end triggered={triggered}");
        if (triggered != 0)
        {
            return observations.ToArray();
        }

        throw new InvalidOperationException("The chooser was never observed; shutdown was not tested.");
    }

    /// <summary>Starts the bounded observer.</summary>
    /// <param name="dispatcher">Chooser dispatcher.</param>
    /// <param name="title">Exact chooser title.</param>
    /// <param name="began">Start timestamp.</param>
    /// <param name="record">Journal sink.</param>
    /// <param name="trigger">One-time trigger.</param>
    /// <returns>The watchdog timer.</returns>
    private static Timer CreateWatchdog(Dispatcher dispatcher, string title, long began, Action<string> record, Func<int> trigger)
    {
        var sampledAfterShutdown = 0;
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

            if (trigger() == 0)
            {
                record($"chooser-observed {DescribeWindow(chooser)}");
                _ = dispatcher.BeginInvoke(() => InvokeShutdown(dispatcher, chooser, record));
            }

            if (dispatcher.HasShutdownStarted && Environment.TickCount64 - began >= SettledProbeMilliseconds &&
                Interlocked.Exchange(ref sampledAfterShutdown, 1) == 0)
            {
                record($"chooser-after-request {DescribeWindow(chooser)}");
            }

            if (Environment.TickCount64 - began <= WatchdogMilliseconds)
            {
                return;
            }

            record("watchdog-close-exact-chooser");
            _ = NativeMethods.PostMessage(chooser, 0x0010, 0, 0);
        },
        null,
        ProbeMilliseconds,
        ProbeMilliseconds);
    }

    /// <summary>Runs the chooser.</summary>
    /// <param name="dispatcher">Chooser dispatcher.</param>
    /// <param name="title">Exact title.</param>
    /// <param name="owner">Optional owner.</param>
    /// <param name="record">Journal sink.</param>
    private static void ShowChooser(Dispatcher dispatcher, string title, Window? owner, Action<string> record)
    {
        try
        {
            var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"rpf-application-run-acceptance-folder-{Environment.ProcessId}"));
            var dialog = new OpenFolderDialog { Title = title, AddToRecent = false, InitialDirectory = folder.FullName };
            var caller = Environment.CurrentManagedThreadId;
            var callbacks = 0;
            dialog.FolderOk += (_, _) =>
            {
                callbacks++;
                record($"FolderOk count={callbacks} originalCaller={Environment.CurrentManagedThreadId == caller} access={dispatcher.CheckAccess()} " +
                    $"thread={Environment.CurrentManagedThreadId} folder={dialog.FolderName}");
            };
            var result = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
            var selectionMatches = string.Equals(Path.TrimEndingDirectorySeparator(dialog.FolderName), Path.TrimEndingDirectorySeparator(folder.FullName), StringComparison.OrdinalIgnoreCase);
            record($"ShowDialog-return result={result} selectionMatches={selectionMatches} callbacks={callbacks} originalCaller={Environment.CurrentManagedThreadId == caller}");
        }
        catch (Exception exception)
        {
            record($"ShowDialog-exception={exception.GetType().FullName}:{exception.Message}");
        }
        finally
        {
            if (!dispatcher.HasShutdownStarted)
            {
                owner?.Close();
                dispatcher.InvokeShutdown();
            }
        }
    }

    /// <summary>Captures the shutdown call result independently of ShowDialog.</summary>
    /// <param name="dispatcher">The chooser dispatcher.</param>
    /// <param name="chooser">The exact chooser window.</param>
    /// <param name="record">The journal sink.</param>
    private static void InvokeShutdown(Dispatcher dispatcher, nint chooser, Action<string> record)
    {
        record("InvokeShutdown-enter");
        try
        {
            dispatcher.InvokeShutdown();
            record($"InvokeShutdown-return chooserAlive={NativeMethods.IsWindow(chooser)} {DescribeWindow(chooser)}");
        }
        catch (Exception exception)
        {
            record($"InvokeShutdown-exception={exception.GetType().FullName}:{exception.Message}");
        }
    }

    /// <summary>Reads native window state without modifying or activating either window.</summary>
    /// <param name="chooser">The exact chooser handle.</param>
    /// <returns>The chooser and owner state.</returns>
    private static string DescribeWindow(nint chooser)
    {
        var owner = NativeMethods.GetWindow(chooser, GetWindowOwner);
        _ = NativeMethods.GetWindowThreadProcessId(owner, out var ownerProcessId);
        return $"chooserHandle=0x{chooser:X} visible={NativeMethods.IsWindowVisible(chooser)} enabled={NativeMethods.IsWindowEnabled(chooser)} " +
            $"ownerHandle=0x{owner:X} ownerAlive={NativeMethods.IsWindow(owner)} ownerVisible={NativeMethods.IsWindowVisible(owner)} " +
            $"ownerEnabled={NativeMethods.IsWindowEnabled(owner)} ownerProcessId={ownerProcessId}";
    }

    /// <summary>Native observation and bounded exact-window cancellation.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Finds the unique oracle chooser.</summary>
        [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint FindWindow(string? className, string title);

        /// <summary>Validates process identity.</summary>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetWindowThreadProcessId(nint window, out uint processId);

        /// <summary>Observes survival after shutdown returns.</summary>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindow(nint window);

        /// <summary>Reads the native owner handle.</summary>
        /// <param name="window">The native window.</param>
        /// <param name="command">The requested relationship.</param>
        /// <returns>The related window handle, or zero.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GetWindow(nint window, uint command);

        /// <summary>Reads the visibility flag.</summary>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindowVisible(nint window);

        /// <summary>Reads the enabled flag.</summary>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindowEnabled(nint window);

        /// <summary>Requests cancellation of this exact oracle chooser.</summary>
        [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PostMessage(nint window, int message, nint word, nint value);
    }
}
