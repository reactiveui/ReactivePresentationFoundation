// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Characterizes native owner dispatch inside the genuine WPF shutdown callback.</summary>
[NotInParallel]
public sealed partial class OpenFolderOwnedShutdownOracleTests
{
    /// <summary>The CompletionSeconds setting.</summary>
    private const int CompletionSeconds = 35;

    /// <summary>The JoinSeconds setting.</summary>
    private const int JoinSeconds = 5;

    /// <summary>The OwnerWidth setting.</summary>
    private const int OwnerWidth = 420;

    /// <summary>The OwnerHeight setting.</summary>
    private const int OwnerHeight = 220;

    /// <summary>The WatchdogMilliseconds setting.</summary>
    private const int WatchdogMilliseconds = 25_000;

    /// <summary>The InitialDelayMilliseconds setting.</summary>
    private const int InitialDelayMilliseconds = 500;

    /// <summary>The ProbeIntervalMilliseconds setting.</summary>
    private const int ProbeIntervalMilliseconds = 200;

    /// <summary>Requires an owned chooser and a real queued paint while ShowDialog is on the stack.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnedShutdownDialogDispatchesNativeOwnerMessageAndPaint()
    {
        if (!OperatingSystem.IsWindows() ||
            (Environment.GetEnvironmentVariable("RPF_FOLDER_OWNED_SHUTDOWN_ORACLE") != "1" &&
             !Environment.GetCommandLineArgs().Contains("RPF_FOLDER_OWNED_SHUTDOWN_ORACLE=1", StringComparer.Ordinal)))
        {
            Skip.Test("Requires interactive Windows and RPF_FOLDER_OWNED_SHUTDOWN_ORACLE=1.");
            return;
        }

        var completion = new TaskCompletionSource<(bool? Result, bool Started, bool Finished, int Events, int Paints)>(TaskCreationOptions.RunContinuationsAsynchronously);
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
        await Assert.That(thread.Join(TimeSpan.FromSeconds(JoinSeconds))).IsTrue();

        await Assert.That(observed.Result).IsFalse();
        await Assert.That(observed.Started).IsFalse();
        await Assert.That(observed.Finished).IsFalse();
        await Assert.That(observed.Events > 0).IsTrue();
        await Assert.That(observed.Paints > 0).IsTrue();
    }

    /// <summary>Runs the isolated STA observation; a native watchdog requests cancellation after 25 seconds.</summary>
    /// <returns>The flags and native dispatch counts captured before ShowDialog returned.</returns>
    private static (bool? Result, bool Started, bool Finished, int Events, int Paints) Observe()
    {
        const int ProbeMessage = 0x8057;
        var owner = new Window { Title = "WPF owned shutdown paint owner", Width = OwnerWidth, Height = OwnerHeight, Content = "Owned folder dialog native paint oracle" };
        owner.Show();
        var handle = new WindowInteropHelper(owner).Handle;
        var source = HwndSource.FromHwnd(handle);
        var active = false;
        var events = 0;
        var paints = 0;
        var started = false;
        var finished = false;
        bool? result = null;
        nint Hook(nint window, int message, nint word, nint value, ref bool handled)
        {
            _ = word;
            _ = value;
            if (active && !NativeMethods.IsWindowEnabled(handle) && NativeMethods.GetLastActivePopup(handle) != handle)
            {
                if (message == ProbeMessage)
                {
                    events++;
                    _ = NativeMethods.InvalidateRect(window, 0, false);
                }
                else if (message == 0x000F && events > 0)
                {
                    paints++;
                }
            }

            return 0;
        }

        source.AddHook(Hook);
        var dispatcher = Dispatcher.CurrentDispatcher;
        using var watchdog = CreateWatchdog(handle, ProbeMessage);
        dispatcher.ShutdownStarted += (_, _) =>
        {
            started = dispatcher.HasShutdownStarted;
            finished = dispatcher.HasShutdownFinished;
            active = true;
            try
            {
                result = new OpenFolderDialog { Title = "WPF owned shutdown paint chooser", AddToRecent = false }.ShowDialog(owner);
            }
            finally
            {
                active = false;
            }
        };
        try
        {
            dispatcher.InvokeShutdown();
            return (result, started, finished, events, paints);
        }
        finally
        {
            source.RemoveHook(Hook);
            owner.Close();
        }
    }

    /// <summary>Posts probes and requests cancellation at the bounded deadline.</summary>
    /// <param name="handle">The owner handle.</param>
    /// <param name="probeMessage">The queued event message.</param>
    /// <returns>The disposable watchdog timer.</returns>
    private static Timer CreateWatchdog(nint handle, int probeMessage)
    {
        var began = Environment.TickCount64;
        return new(
            _ =>
        {
            _ = NativeMethods.PostMessage(handle, probeMessage, 0, 0);
            var popup = NativeMethods.GetLastActivePopup(handle);
            if (Environment.TickCount64 - began <= WatchdogMilliseconds || popup == 0 || popup == handle)
            {
                return;
            }

            _ = NativeMethods.PostMessage(popup, 0x0010, 0, 0);
        },
            null,
            TimeSpan.FromMilliseconds(InitialDelayMilliseconds),
            TimeSpan.FromMilliseconds(ProbeIntervalMilliseconds));
    }

    /// <summary>Native probe entry points.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Posts a queued native probe or bounded cancellation request.</summary>
        [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PostMessage(nint window, int message, nint word, nint value);

        /// <summary>Invalidates the owner so the modal pump must dispatch a real paint.</summary>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool InvalidateRect(nint window, nint rectangle, [MarshalAs(UnmanagedType.Bool)] bool erase);

        /// <summary>Queries whether modality has disabled the owner.</summary>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindowEnabled(nint window);

        /// <summary>Finds the native modal popup associated with this exact owner.</summary>
        /// <param name="window">The owner handle.</param>
        /// <returns>The popup handle.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GetLastActivePopup(nint window);
    }
}
