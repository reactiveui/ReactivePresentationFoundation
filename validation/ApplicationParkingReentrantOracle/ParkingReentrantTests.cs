// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace ApplicationParkingReentrantOracle;

/// <summary>Observes explicit shutdown inside a canceled session-ending callback.</summary>
public sealed partial class ParkingReentrantTests
{
    /// <summary>The explicitly requested exit code.</summary>
    private const int RequestedExitCode = 42;

    /// <summary>The exit code supplied by the Exit handler.</summary>
    private const int FinalExitCode = 43;

    /// <summary>The process exit code before the probe starts.</summary>
    private const int InitialEnvironmentExitCode = 17;

    /// <summary>Maximum time allowed for the application thread.</summary>
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(20);

    /// <summary>Verifies the synchronous reply precedes the queued application shutdown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanceledSessionQueryPreservesExplicitShutdown()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The application parking window requires Windows.");
            return;
        }

        await RunProbe();
    }

    /// <summary>Runs the singleton application on a dedicated apartment.</summary>
    /// <returns>The assertion task.</returns>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static async Task RunProbe()
    {
        var completion = new TaskCompletionSource<(nint Owner, nint Reply, bool Alive, bool ExitedBeforeReturn,
            bool Exited, int Code, int ImmediateExitCode, int FinalEnvironmentCode, string Events)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var events = new List<string>();
                var exited = false;
                nint owner = 0;
                nint reply = 0;
                var alive = false;
                var exitedBeforeReturn = false;
                var immediateExitCode = 0;
                app.Exit += (_, e) =>
                {
                    exited = true;
                    events.Add("exit");
                    e.ApplicationExitCode = FinalExitCode;
                };
                app.SessionEnding += (_, e) =>
                {
                    events.Add(e.ReasonSessionEnding.ToString());
                    app.Shutdown(RequestedExitCode);
                    immediateExitCode = Environment.ExitCode;
                    e.Cancel = true;
                };
                _ = app.Dispatcher.BeginInvoke(() =>
                {
                    var dialog = new ProbeDialog();
                    _ = dialog.ShowDialog();
                    owner = dialog.Owner;
                    reply = NativeMethods.SendMessage(owner, 0x0011, 0, 0);
                    exitedBeforeReturn = exited;
                    alive = NativeMethods.IsWindow(owner);
                    events.Add("returned");
#if RPF_CANDIDATE
                    StopUnimplementedCandidate(app, events.Count);
#endif
                });
                var (code, finalEnvironmentCode) = RunWithSentinel(app);
                completion.SetResult((owner, reply, alive, exitedBeforeReturn, exited, code, immediateExitCode, finalEnvironmentCode, string.Join(",", events)));
            }
            catch (Exception error)
            {
                _ = completion.TrySetException(error);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await VerifyResult(await completion.Task.WaitAsync(ProbeTimeout));
    }

    /// <summary>Runs with a distinct initial environment exit code and restores it afterward.</summary>
    /// <param name="app">The application.</param>
    /// <returns>The run result and final process exit code.</returns>
    private static (int Code, int EnvironmentCode) RunWithSentinel(Application app)
    {
        var previousExitCode = Environment.ExitCode;
        try
        {
            Environment.ExitCode = InitialEnvironmentExitCode;
            var code = app.Run();
            return (code, Environment.ExitCode);
        }
        finally
        {
            Environment.ExitCode = previousExitCode;
        }
    }

#if RPF_CANDIDATE
    /// <summary>Ends the probe if the native callback was not delivered.</summary>
    /// <param name="app">The candidate application.</param>
    /// <param name="count">The number of observed events.</param>
    private static void StopUnimplementedCandidate(Application app, int count)
    {
        if (count != 1)
        {
            return;
        }

        app.Shutdown();
    }
#endif

    /// <summary>Checks synchronous and eventual shutdown observations.</summary>
    /// <param name="result">The application observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyResult((nint Owner, nint Reply, bool Alive, bool ExitedBeforeReturn,
        bool Exited, int Code, int ImmediateExitCode, int FinalEnvironmentCode, string Events) result)
    {
        await Assert.That(result.Owner).IsNotEqualTo((nint)0);
        await Assert.That(result.Reply).IsEqualTo((nint)0);
        await Assert.That(result.Alive).IsTrue();
        await Assert.That(result.ExitedBeforeReturn).IsFalse();
        await Assert.That(result.Exited).IsTrue();
        await Assert.That(result.Code).IsEqualTo(FinalExitCode);
        await Assert.That(result.ImmediateExitCode).IsEqualTo(RequestedExitCode);
        await Assert.That(result.FinalEnvironmentCode).IsEqualTo(FinalExitCode);
        await Assert.That(result.Events).IsEqualTo("Shutdown,returned,exit");
    }

    /// <summary>Native message operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Tests whether the owner still exists after the synchronous reply.</summary>
        /// <param name="window">The owner HWND.</param>
        /// <returns>Whether the HWND exists.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindow(nint window);

        /// <summary>Sends a session query directly without ending the Windows session.</summary>
        /// <param name="window">The owner HWND.</param>
        /// <param name="message">The message identifier.</param>
        /// <param name="wordParameter">The first parameter.</param>
        /// <param name="longParameter">The second parameter.</param>
        /// <returns>The synchronous reply.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
        internal static partial nint SendMessage(nint window, uint message, nint wordParameter, nint longParameter);
    }

    /// <summary>Obtains the application owner without showing interactive UI.</summary>
    private sealed class ProbeDialog : CommonDialog
    {
        /// <summary>Gets the borrowed native owner.</summary>
        internal nint Owner { get; private set; }

        public override void Reset() { }

        protected override bool RunDialog(nint hwndOwner)
        {
            Owner = hwndOwner;
            return true;
        }
    }
}
