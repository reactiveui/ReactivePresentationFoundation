// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace RPF.OpenFolderManagedContract;

/// <summary>Records when a real WPF Window closes during dispatcher shutdown.</summary>
[NotInParallel]
public sealed partial class WindowShutdownOrderingOracleTests
{
    /// <summary>The finite deadline for a native owner thread.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>Records direct, explicit-frame or application-loop shutdown in a fresh process.</summary>
    /// <returns>The assertions over the independent owner thread.</returns>
    [Test]
    public async Task WindowClosesAtDispatcherShutdownBoundary()
    {
        if (!OperatingSystem.IsWindows() || !Environment.GetCommandLineArgs().Contains("RPF_WINDOW_SHUTDOWN_ORACLE=1", StringComparer.Ordinal))
        {
            Skip.Test("Requires interactive Windows and RPF_WINDOW_SHUTDOWN_ORACLE=1.");
            return;
        }

        var mode = "direct";
        if (Environment.GetCommandLineArgs().Contains("RPF_WINDOW_SHUTDOWN_APP=1", StringComparer.Ordinal))
        {
            mode = "app";
        }
        else if (Environment.GetCommandLineArgs().Contains("RPF_WINDOW_SHUTDOWN_FRAME=1", StringComparer.Ordinal))
        {
            mode = "frame";
        }

        var completion = new TaskCompletionSource<(bool Closed, bool Visible, bool NativeAlive, bool Finished)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe(mode));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var result = await completion.Task.WaitAsync(Deadline);
        await Assert.That(thread.Join(Deadline)).IsTrue();
        await Assert.That(result.Closed).IsFalse();
        await Assert.That(result.Visible).IsFalse();
        await Assert.That(result.NativeAlive).IsFalse();
        await Assert.That(result.Finished).IsTrue();
    }

    /// <summary>Captures event order from the native Window's actual owner dispatcher.</summary>
    /// <param name="mode">The owning loop used for shutdown.</param>
    /// <returns>The final cleanup flags.</returns>
    private static (bool Closed, bool Visible, bool NativeAlive, bool Finished) Observe(string mode)
    {
        var app = mode == "app" ? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown } : null;
        var owner = new Window { Title = $"WPF window shutdown oracle {Environment.ProcessId} {mode}" };
        var dispatcher = owner.Dispatcher;
        var closed = false;
        nint handle = 0;
        var path = Path.Combine(Path.GetTempPath(), $"rpf-window-shutdown-{Environment.ProcessId}-{mode}.log");
        void Record(string label)
        {
            var line = $"{label} started={dispatcher.HasShutdownStarted} finished={dispatcher.HasShutdownFinished} " +
                $"closed={closed} visible={owner.IsVisible} nativeAlive={NativeMethods.IsWindow(handle)}{Environment.NewLine}";
            File.AppendAllText(path, line);
        }

        owner.Closing += (_, _) => Record("closing");
        owner.Closed += (_, _) =>
        {
            closed = true;
            Record("closed");
        };
        dispatcher.ShutdownStarted += (_, _) => Record("started");
        dispatcher.ShutdownFinished += (_, _) => Record("finished");
        if (app is not null)
        {
            app.Exit += (_, _) => Record("exit");
        }

        owner.Show();
        handle = new WindowInteropHelper(owner).Handle;
        Record("shown");
        if (mode == "direct")
        {
            dispatcher.InvokeShutdown();
            Record("shutdown-return");
        }
        else
        {
            _ = dispatcher.BeginInvoke(() =>
            {
                dispatcher.InvokeShutdown();
                Record("shutdown-return");
            });
            if (app is null)
            {
                Dispatcher.Run();
            }
            else
            {
                _ = app.Run();
            }

            Record("run-return");
        }

        Record($"final appWindows={app?.Windows.Count}");
        return (closed, owner.IsVisible, NativeMethods.IsWindow(handle), dispatcher.HasShutdownFinished);
    }

    /// <summary>Reads the lifetime of the exact native owner window.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Checks whether the captured HWND remains valid.</summary>
        /// <param name="window">The captured owner HWND.</param>
        /// <returns>Whether the window still exists.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindow(nint window);
    }
}
