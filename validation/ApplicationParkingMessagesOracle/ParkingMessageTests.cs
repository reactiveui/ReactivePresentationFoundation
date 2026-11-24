// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace ApplicationParkingMessagesOracle;

/// <summary>Observes messages sent to the hidden WPF application owner without ending the Windows session.</summary>
public sealed partial class ParkingMessageTests
{
    /// <summary>Another nonzero activation value.</summary>
    private const int AlternateActiveValue = 2;

    /// <summary>The conflicting exit code requested after the session query.</summary>
    private const int ConflictingExitCode = 42;

    /// <summary>Time allowed for the dedicated application thread.</summary>
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(20);

    /// <summary>Repeated activation messages and canceled session queries reach the application.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParkingWindowReceivesApplicationMessages()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The WPF parking window requires Windows.");
            return;
        }

        await RunProbe();
    }

    /// <summary>Runs the probe on the application apartment.</summary>
    /// <returns>The assertion task.</returns>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static async Task RunProbe()
    {
        var completion = new TaskCompletionSource<(string Events, nint Owner, nint SecondOwner, bool OwnerAlive,
            nint ShutdownResult, nint LogoffResult, nint AcceptedResult, bool Exited, bool ReturnedBeforeExit,
            int ExitCode, bool LateWindowUnexpected)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var events = new List<string>();
                var cancel = true;
                var exited = false;
                nint owner = 0;
                nint secondOwner = 0;
                nint shutdown = 0;
                nint logoff = 0;
                nint accepted = 0;
                var ownerAlive = false;
                var returnedBeforeExit = false;
                var lateWindowUnexpected = false;
                app.Exit += (_, _) => exited = true;
                app.Activated += (_, _) => events.Add("activated");
                app.Deactivated += (_, _) => events.Add("deactivated");
                app.SessionEnding += (_, e) => ObserveSessionEnding(events, e, cancel);
                _ = app.Dispatcher.BeginInvoke(() =>
                {
                    var dialog = new ProbeDialog();
                    _ = dialog.ShowDialog();
                    var second = new ProbeDialog();
                    _ = second.ShowDialog();
                    owner = dialog.Owner;
                    secondOwner = second.Owner;
                    ownerAlive = NativeMethods.IsWindow(owner);
                    _ = NativeMethods.SendMessage(dialog.Owner, 0x001C, AlternateActiveValue, 0);
                    _ = NativeMethods.SendMessage(dialog.Owner, 0x001C, 1, 0);
                    _ = NativeMethods.SendMessage(dialog.Owner, 0x001C, 0, 0);
                    _ = NativeMethods.SendMessage(dialog.Owner, 0x001C, 0, 0);
                    shutdown = NativeMethods.SendMessage(dialog.Owner, 0x0011, 0, 0);
                    logoff = NativeMethods.SendMessage(dialog.Owner, 0x0011, 0, unchecked((nint)(int)0xC0000000));
                    cancel = false;
                    accepted = NativeMethods.SendMessage(dialog.Owner, 0x0011, 0, 0);
                    returnedBeforeExit = !exited && NativeMethods.IsWindow(owner);
                    lateWindowUnexpected = ShowLateWindow();
                    app.Shutdown(ConflictingExitCode);
#if RPF_CANDIDATE
                    StopUnimplementedCandidate(app, events.Count);
#endif
                });
                var exitCode = app.Run();
                completion.SetResult((string.Join(",", events), owner, secondOwner, ownerAlive, shutdown, logoff, accepted, exited, returnedBeforeExit, exitCode, lateWindowUnexpected));
            }
            catch (Exception error)
            {
                _ = completion.TrySetException(error);
            }
        }) { IsBackground = true };
        StartApartment(thread);
        await VerifyResult(await completion.Task.WaitAsync(ProbeTimeout));
    }

    /// <summary>Records a session query and applies the requested response.</summary>
    /// <param name="events">The observed event names.</param>
    /// <param name="arguments">The session event data.</param>
    /// <param name="cancel">Whether to cancel this query.</param>
    private static void ObserveSessionEnding(List<string> events, SessionEndingCancelEventArgs arguments, bool cancel)
    {
        events.Add(arguments.ReasonSessionEnding.ToString());
        arguments.Cancel = cancel;
    }

    /// <summary>Attempts to show a window after shutdown has been admitted.</summary>
    /// <returns>Whether the observed window state differs from the WPF baseline.</returns>
    private static bool ShowLateWindow()
    {
        var window = new Window();
        var initialized = false;
        window.SourceInitialized += (_, _) => initialized = true;
        window.Show();
        var modal = new Window();
        var dialogResult = modal.ShowDialog();
        return window.IsVisible || initialized || window.Visibility != Visibility.Visible || modal.IsVisible || dialogResult is not null;
    }

    /// <summary>Starts the dedicated Windows application apartment.</summary>
    /// <param name="thread">The test thread.</param>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void StartApartment(Thread thread)
    {
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

#if RPF_CANDIDATE
    /// <summary>Ends the probe when the candidate has not delivered the expected messages.</summary>
    /// <param name="app">The candidate application.</param>
    /// <param name="count">The number of observed callbacks.</param>
    private static void StopUnimplementedCandidate(Application app, int count)
    {
        const int ExpectedCallbacks = 7;
        if (count >= ExpectedCallbacks)
        {
            return;
        }

        app.Shutdown();
    }
#endif

    /// <summary>Checks the window identity and the delivered event sequence.</summary>
    /// <param name="result">The completed WPF observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyResult((string Events, nint Owner, nint SecondOwner, bool OwnerAlive,
        nint ShutdownResult, nint LogoffResult, nint AcceptedResult, bool Exited, bool ReturnedBeforeExit, int ExitCode, bool LateWindowUnexpected) result)
    {
        await Assert.That(result.Owner).IsNotEqualTo((nint)0);
        await Assert.That(result.SecondOwner).IsEqualTo(result.Owner);
        await Assert.That(result.OwnerAlive).IsTrue();
        await Assert.That(result.Events).IsEqualTo("activated,activated,deactivated,deactivated,Shutdown,Logoff,Shutdown");
        await Assert.That(result.ShutdownResult).IsEqualTo((nint)0);
        await Assert.That(result.LogoffResult).IsEqualTo((nint)0);
        await Assert.That(result.AcceptedResult).IsEqualTo((nint)1);
        await Assert.That(result.Exited).IsTrue();
        await Assert.That(result.ReturnedBeforeExit).IsTrue();
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.LateWindowUnexpected).IsFalse();
    }

    /// <summary>Native message operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Checks whether the borrowed owner is still alive after presentation.</summary>
        /// <param name="window">The destination HWND.</param>
        /// <returns>Whether the HWND exists.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindow(nint window);

        /// <summary>Sends one message directly to the owner window.</summary>
        /// <param name="window">The destination HWND.</param>
        /// <param name="message">The message identifier.</param>
        /// <param name="wordParameter">The first message parameter.</param>
        /// <param name="longParameter">The second message parameter.</param>
        /// <returns>The native message result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
        internal static partial nint SendMessage(nint window, uint message, nint wordParameter, nint longParameter);
    }

    /// <summary>Captures the owner without displaying a dialog.</summary>
    private sealed class ProbeDialog : CommonDialog
    {
        /// <summary>Gets the native owner supplied by WPF.</summary>
        internal nint Owner { get; private set; }

        public override void Reset() { }

        protected override bool RunDialog(nint hwndOwner)
        {
            Owner = hwndOwner;
            return true;
        }
    }
}
