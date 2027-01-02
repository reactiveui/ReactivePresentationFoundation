// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Platform.Linux.Tests;

/// <summary>Exercises chooser cancellation when a foreign X11 owner closes.</summary>
public sealed partial class X11GtkDialogOwnerTests
{
    /// <summary>Closes the owner while visible and from accepted or vetoed folder callbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClosingForeignOwnerDismissesFolderChooser()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_X11_DIALOG_OWNER_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Xvfb display with RPF_X11_DIALOG_OWNER_TESTS=1.");
            return;
        }

        VerifyIsolation();
        var results = await Task.Run(static () => new[] { RunCloseScenario(X11OwnerClosePhase.Visible), RunCloseScenario(X11OwnerClosePhase.Accepted), RunCloseScenario(X11OwnerClosePhase.Vetoed) })
            .WaitAsync(TimeSpan.FromSeconds(WatchdogSeconds));
        foreach (var result in results)
        {
            await Assert.That(result.Result).IsFalse();
            await Assert.That(result.ChooserFound).IsTrue();
            await Assert.That(result.OwnerClosed).IsTrue();
            await Assert.That(result.OwnerHostReleased).IsTrue();
            await Assert.That(result.ChooserHidden).IsTrue();
            await Assert.That(result.ForeignOwnerSurvived).IsTrue();
            await Assert.That(result.TimedOut).IsFalse();
            await Assert.That(result.ModalDuring).IsTrue();
            await Assert.That(result.ModalEntries).IsEqualTo(1);
            await Assert.That(result.ModalExits).IsEqualTo(1);
        }

        await Assert.That(results[0].Callbacks).IsEqualTo(0);
        await Assert.That(results[1].Callbacks).IsEqualTo(1);
        await Assert.That(results[2].Callbacks).IsEqualTo(1);
    }

    /// <summary>Shows a chooser and closes its owner at the requested lifecycle point.</summary>
    /// <param name="phase">The lifecycle point at which to close the owner.</param>
    /// <returns>The observed lifecycle state.</returns>
    private static CloseResult RunCloseScenario(X11OwnerClosePhase phase)
    {
        var display = NativeMethods.OpenDisplay(null);
        if (display == 0)
        {
            throw new InvalidOperationException("Could not open the isolated X11 display.");
        }

        var xid = NativeMethods.CreateSimpleWindow(display, NativeMethods.DefaultRootWindow(display), 0, 0, OwnerSize, OwnerSize, 0, 0, 0);
        _ = NativeMethods.MapWindow(display, xid);
        _ = NativeMethods.Sync(display, 0);
        var previousFactory = PresentationRuntime.HostFactory;
        var owner = new Window();
        var dialog = new OpenFolderDialog { Title = Title, InitialDirectory = Path.GetTempPath(), AddToRecent = false };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        var driver = new CloseDriver(owner, phase);
        owner.Closed += driver.OnClosed;
        dialog.FolderOk += driver.OnFolderOk;
        timer.Tick += driver.OnTick;

        try
        {
            var factory = new HostFactory((ulong)xid, Environment.GetEnvironmentVariable("DISPLAY"));
            PresentationRuntime.HostFactory = factory;
            owner.Show();
            timer.Start();
            var result = dialog.ShowDialog(owner);
            return new(
                result,
                driver.Found,
                driver.Closed,
                owner.NativeHost is null,
                FindChooser() == 0,
                OwnerExists(display, xid),
                driver.TimedOut,
                driver.Callbacks,
                driver.ModalDuring,
                factory.Created!.ModalEntries,
                factory.Created.ModalExits);
        }
        finally
        {
            timer.Stop();
            owner.Close();
            PresentationRuntime.HostFactory = previousFactory;
            if (OwnerExists(display, xid))
            {
                _ = NativeMethods.DestroyWindow(display, xid);
            }

            _ = NativeMethods.CloseDisplay(display);
        }
    }

    /// <summary>Drives the chooser until the selected owner-close phase.</summary>
    /// <param name="owner">The managed owner.</param>
    /// <param name="phase">The selected close phase.</param>
    private sealed class CloseDriver(Window owner, X11OwnerClosePhase phase)
    {
        /// <summary>The chooser start timestamp.</summary>
        private readonly long _started = Stopwatch.GetTimestamp();

        /// <summary>The selection polling count.</summary>
        private int _ticks;

        /// <summary>Whether the selection was accepted; later polls wait for its callback.</summary>
        private bool _accepted;

        /// <summary>Gets whether the chooser appeared.</summary>
        public bool Found { get; private set; }

        /// <summary>Gets whether the owner closed.</summary>
        public bool Closed { get; private set; }

        /// <summary>Gets whether the watchdog canceled the chooser.</summary>
        public bool TimedOut { get; private set; }

        /// <summary>Gets the number of acceptance callbacks.</summary>
        public int Callbacks { get; private set; }

        /// <summary>Gets whether the modal lease was active while the chooser was visible.</summary>
        public bool ModalDuring { get; private set; }

        /// <summary>Records the owner close event.</summary>
        /// <param name="sender">The owner.</param>
        /// <param name="args">The event arguments.</param>
        public void OnClosed(object? sender, EventArgs args) => Closed = true;

        /// <summary>Closes the owner during the acceptance callback.</summary>
        /// <param name="sender">The dialog.</param>
        /// <param name="args">The cancellation arguments.</param>
        public void OnFolderOk(object? sender, System.ComponentModel.CancelEventArgs args)
        {
            Callbacks++;
            args.Cancel = phase == X11OwnerClosePhase.Vetoed;
            owner.Close();
        }

        /// <summary>Polls for the chooser and requests the selected action.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="args">The event arguments.</param>
        public void OnTick(object? sender, EventArgs args)
        {
            var chooser = FindChooser();
            var expired = Stopwatch.GetElapsedTime(_started) > TimeSpan.FromSeconds(TimeoutSeconds);
            if (chooser == 0)
            {
                if (expired)
                {
                    throw new TimeoutException("The X11 GTK chooser did not appear.");
                }

                return;
            }

            // Record the lease at first sight; later ticks may follow the owner's close, which releases the host.
            if (!Found)
            {
                ModalDuring = owner.NativeHost is Host { ModalActive: true };
            }

            Found = true;
            if (expired)
            {
                TimedOut = true;
                _ = Respond(Cancel);
            }
            else if (phase == X11OwnerClosePhase.Visible)
            {
                owner.Close();
            }
            else
            {
                _ticks++;
                if (_ticks >= SelectionTick)
                {
                    _ = GtkTestDispatcher.Invoke(AcceptOnce);
                }
            }
        }

        /// <summary>Accepts the temporary folder on the GTK thread unless an earlier poll did.</summary>
        /// <returns>Whether the folder was accepted.</returns>
        private bool AcceptOnce()
        {
            var chooser = FindChooserOnGtkThread();
            _accepted = _accepted || (chooser != 0 && TryAcceptTemporaryFolder(chooser));
            return _accepted;
        }
    }

    /// <summary>The lifecycle state observed after a chooser closes.</summary>
    /// <param name="Result">The dialog result.</param>
    /// <param name="ChooserFound">Whether the chooser became visible.</param>
    /// <param name="OwnerClosed">Whether the managed owner closed.</param>
    /// <param name="OwnerHostReleased">Whether the managed host was released.</param>
    /// <param name="ChooserHidden">Whether the chooser stopped being visible.</param>
    /// <param name="ForeignOwnerSurvived">Whether the borrowed X11 window still exists.</param>
    /// <param name="TimedOut">Whether the fallback cancellation ran.</param>
    /// <param name="Callbacks">The number of folder acceptance callbacks.</param>
    /// <param name="ModalDuring">Whether the modal lease was active while the chooser was visible.</param>
    /// <param name="ModalEntries">The number of modal leases acquired.</param>
    /// <param name="ModalExits">The number of modal leases released.</param>
    private sealed record CloseResult(
        bool? Result,
        bool ChooserFound,
        bool OwnerClosed,
        bool OwnerHostReleased,
        bool ChooserHidden,
        bool ForeignOwnerSurvived,
        bool TimedOut,
        int Callbacks,
        bool ModalDuring,
        int ModalEntries,
        int ModalExits);
}
