// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Platform.Linux.Tests;

/// <summary>Exercises nested native dialog loops against an isolated Wayland compositor.</summary>
public sealed partial class WaylandActiveDialogOwnerTests
{
    /// <summary>A confirmation remains visible after an exit request inside an outer dispatcher frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfirmationSurvivesExitAllFrames()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_WAYLAND_CONFIRMATION_OWNER_CLOSE_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Wayland display with RPF_WAYLAND_CONFIRMATION_OWNER_CLOSE_TESTS=1.");
            return;
        }

        VerifyIsolation();
        var result = await Task.Run(RunConfirmationExitScenario).WaitAsync(TimeSpan.FromSeconds(OwnerCloseWatchdogSeconds));
        await Assert.That(result.Result).IsTrue();
        await Assert.That(result.ConfirmationTicks).IsGreaterThan(1);
        await Assert.That(result.SameConfirmation).IsTrue();
        await Assert.That(result.ChooserStillVisible).IsTrue();
        await Assert.That(result.OuterFrameExited).IsTrue();
        await Assert.That(result.Callbacks).IsEqualTo(1);
        await Assert.That(result.WindowsReleased).IsTrue();
        await Assert.That(result.Watchdog).IsFalse();
        await Assert.That(result.Fallback).IsFalse();
    }

    /// <summary>Runs a save dialog and its confirmation within an outer cooperative frame.</summary>
    /// <returns>The observed dialog and frame state.</returns>
    private static (bool? Result, int ConfirmationTicks, bool SameConfirmation, bool ChooserStillVisible,
        bool OuterFrameExited, int Callbacks, bool WindowsReleased, bool Watchdog, bool Fallback) RunConfirmationExitScenario()
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-confirmation-exit-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            using var backend = new WaylandNativeWindowBackend();
            PlatformWpfBootstrap.Initialize(backend);
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(app);
            var owner = new Window { Title = "RPF Wayland confirmation exit owner" };
            var dialog = new SaveFileDialog { Title = DialogTitle, InitialDirectory = directory, CreatePrompt = true, AddToRecent = false };
            var callbacks = 0;
            dialog.FileOk += (_, _) => callbacks++;
            var driver = new ExitConfirmationDriver(directory);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
            timer.Tick += driver.Tick;
            var outer = new DispatcherFrame();
            var fallbackTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
            var fallback = false;
            fallbackTimer.Tick += (_, _) =>
            {
                fallback = true;
                outer.Continue = false;
            };
            bool? result = null;
            var returned = false;
            try
            {
                owner.Show();
                timer.Start();
                _ = Dispatcher.CurrentDispatcher.BeginInvoke(new(() =>
                {
                    result = dialog.ShowDialog(owner);
                    returned = true;
                    fallbackTimer.Start();
                    StopOuterIfNoExitRequest(outer, driver);
                }));
                Dispatcher.PushFrame(outer);
                return (result, driver.ConfirmationTicks, driver.SameConfirmation, driver.ChooserStillVisible, returned,
                    callbacks, FindAnyChooser() == 0 && driver.ConfirmationReleased, driver.Watchdog, fallback);
            }
            finally
            {
                timer.Stop();
                fallbackTimer.Stop();
                owner.Close();
            }
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            Directory.Delete(directory);
        }
    }

    /// <summary>Ends the outer frame after a fallback that never requested frame exit.</summary>
    /// <param name="outer">The outer frame.</param>
    /// <param name="driver">The native interaction state.</param>
    private static void StopOuterIfNoExitRequest(DispatcherFrame outer, ExitConfirmationDriver driver)
    {
        if (driver.ConfirmationTicks != 0)
        {
            return;
        }

        outer.Continue = false;
    }

    /// <summary>Drives the save chooser and observes its confirmation across a frame exit.</summary>
    /// <param name="directory">The isolated destination directory.</param>
    private sealed class ExitConfirmationDriver(string directory)
    {
        /// <summary>The start of the bounded native interaction.</summary>
        private readonly long _start = Stopwatch.GetTimestamp();

        /// <summary>The number of timer ticks.</summary>
        private int _ticks;

        /// <summary>Whether the destination name has been set.</summary>
        private bool _nameSet;

        /// <summary>Whether the chooser has been submitted.</summary>
        private bool _submitted;

        /// <summary>The observed confirmation pointer, retained only for comparison.</summary>
        private nint _confirmation;

        /// <summary>Gets the number of visible confirmation ticks.</summary>
        internal int ConfirmationTicks { get; private set; }

        /// <summary>Gets whether the same confirmation remained visible after exit.</summary>
        internal bool SameConfirmation { get; private set; }

        /// <summary>Gets whether the chooser remained visible behind the confirmation.</summary>
        internal bool ChooserStillVisible { get; private set; }

        /// <summary>Gets whether the timeout fallback was used.</summary>
        internal bool Watchdog { get; private set; }

        /// <summary>Gets whether GTK released the observed confirmation.</summary>
        internal bool ConfirmationReleased => _confirmation != 0 && !IsTopLevel(_confirmation);

        /// <summary>Advances the chooser or its confirmation.</summary>
        /// <param name="sender">The timer sender.</param>
        /// <param name="args">The timer arguments.</param>
        internal void Tick(object? sender, EventArgs args)
        {
            _ticks++;
            var chooser = FindChooser();
            if (chooser == 0)
            {
                if (Stopwatch.GetElapsedTime(_start).TotalMilliseconds >= TimeoutMilliseconds)
                {
                    throw new TimeoutException("The isolated GTK chooser did not appear.");
                }

                return;
            }

            var message = FindConfirmation(chooser, visibleOnly: true);
            if (Stopwatch.GetElapsedTime(_start).TotalMilliseconds >= TimeoutMilliseconds)
            {
                Watchdog = true;
                NativeMethods.Respond(message != 0 ? message : chooser, Cancel);
            }
            else if (message != 0)
            {
                HandleConfirmation(chooser, message);
            }
            else
            {
                SelectAndSubmit(chooser);
            }
        }

        /// <summary>Requests exit on the first confirmation tick and responds on the next.</summary>
        /// <param name="chooser">The chooser widget.</param>
        /// <param name="message">The confirmation widget.</param>
        private void HandleConfirmation(nint chooser, nint message)
        {
            ConfirmationTicks++;
            if (ConfirmationTicks == 1)
            {
                _confirmation = message;
                Dispatcher.ExitAllFrames();
                return;
            }

            SameConfirmation = _confirmation == message;
            ChooserStillVisible = NativeMethods.IsVisible(chooser) != 0;
            NativeMethods.Respond(message, ConfirmationYes);
        }

        /// <summary>Sets a new destination and submits it once GTK loads the directory.</summary>
        /// <param name="chooser">The chooser widget.</param>
        private void SelectAndSubmit(nint chooser)
        {
            if (!_nameSet && _ticks >= OwnerCloseSelectionTick)
            {
                _nameSet = NativeMethods.SetCurrentFolder(chooser, directory) != 0;
                if (_nameSet)
                {
                    NativeMethods.SetCurrentName(chooser, "created.txt");
                }
            }
            else if (_nameSet && !_submitted && _ticks >= ConfirmationSubmitTick)
            {
                _submitted = true;
                NativeMethods.Respond(chooser, OwnerCloseAccept);
            }
        }
    }
}
