// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace ApplicationParkingQueuedOracle;

/// <summary>Checks native queue dispatch without a presentation window or visible dialog.</summary>
public sealed partial class ParkingQueuedMessageTests
{
    /// <summary>Another nonzero activation value.</summary>
    private const int AlternateActiveValue = 2;

    /// <summary>Time before stopping an application with a broken native pump.</summary>
    private static readonly TimeSpan FallbackTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Outer bound for the application thread.</summary>
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(20);

    /// <summary>Posted activation messages reach a parking-only application's event handlers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParkingOnlyApplicationDispatchesPostedActivationMessages()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The WPF parking window requires Windows.");
            return;
        }

        await RunProbe();
    }

    /// <summary>Runs one application in this dedicated test executable's only application apartment.</summary>
    /// <returns>The assertion task.</returns>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static async Task RunProbe()
    {
        var completion = new TaskCompletionSource<(string Events, bool Posted, bool Exited, bool TimedOut, int Windows)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var events = new List<string>();
                var posted = false;
                var exited = false;
                var timedOut = false;
                var windows = -1;
                app.Exit += (_, _) => exited = true;
                app.Activated += (_, _) => events.Add("activated");
                app.Deactivated += (_, _) =>
                {
                    events.Add("deactivated");
                    if (events.Count != 4)
                    {
                        return;
                    }

                    app.Shutdown();
                };

                // The dispatcher fallback still runs when native parking queue dispatch is broken.
                using var fallback = new Timer(
                    _ => app.Dispatcher.BeginInvoke(() =>
                    {
                        timedOut = true;
                        app.Shutdown();
                    }),
                    null,
                    FallbackTimeout,
                    Timeout.InfiniteTimeSpan);
                _ = app.Dispatcher.BeginInvoke(() =>
                {
                    var dialog = new ProbeDialog();
                    _ = dialog.ShowDialog();
                    windows = app.Windows.Count;
                    posted = NativeMethods.PostMessage(dialog.Owner, 0x001C, AlternateActiveValue, 0)
                        && NativeMethods.PostMessage(dialog.Owner, 0x001C, 1, 0)
                        && NativeMethods.PostMessage(dialog.Owner, 0x001C, 0, 0)
                        && NativeMethods.PostMessage(dialog.Owner, 0x001C, 0, 0);
                });
                _ = app.Run();
                completion.SetResult((string.Join(",", events), posted, exited, timedOut, windows));
            }
            catch (Exception error)
            {
                _ = completion.TrySetException(error);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var result = await completion.Task.WaitAsync(ProbeTimeout);
        await VerifyResult(result);
    }

    /// <summary>Checks queue delivery and shutdown after the application loop returns.</summary>
    /// <param name="result">The application observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyResult((string Events, bool Posted, bool Exited, bool TimedOut, int Windows) result)
    {
        await Assert.That(result.Posted).IsTrue();
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.TimedOut).IsFalse();
        await Assert.That(result.Events).IsEqualTo("activated,activated,deactivated,deactivated");
        await Assert.That(result.Exited).IsTrue();
    }

    /// <summary>Native message queue operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Posts an activation message only to this application's borrowed parking HWND.</summary>
        /// <param name="window">The destination HWND.</param>
        /// <param name="message">The message identifier.</param>
        /// <param name="wordParameter">The first message parameter.</param>
        /// <param name="longParameter">The second message parameter.</param>
        /// <returns>Whether the message was queued.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PostMessage(nint window, uint message, nint wordParameter, nint longParameter);
    }

    /// <summary>Captures the owner without displaying a dialog.</summary>
    private sealed class ProbeDialog : CommonDialog
    {
        /// <summary>Gets the native owner supplied to the dialog.</summary>
        internal nint Owner { get; private set; }

        public override void Reset() { }

        protected override bool RunDialog(nint hwndOwner)
        {
            Owner = hwndOwner;
            return true;
        }
    }
}
