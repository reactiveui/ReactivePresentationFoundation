// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Platform.Linux.Tests;

/// <summary>Exercises an owned GTK chooser against an isolated Wayland compositor.</summary>
public sealed partial class WaylandGtkDialogOwnerTests
{
    /// <summary>The maximum wait for the isolated dialog thread.</summary>
    private const int ExitFrameWatchdogSeconds = 30;

    /// <summary>The owned chooser remains visible after a dispatcher frame exit request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnedChooserRemainsOpenAfterExitAllFrames()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_WAYLAND_DIALOG_OWNER_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Wayland display with RPF_WAYLAND_DIALOG_OWNER_TESTS=1.");
            return;
        }

        WaylandActiveDialogOwnerTests.VerifyIsolation();

        var result = await Task.Run(RunExitFrameDialog).WaitAsync(TimeSpan.FromSeconds(ExitFrameWatchdogSeconds));
        await Assert.That(result.Result).IsFalse();
        await Assert.That(result.VisibleTicks).IsGreaterThan(1);
        await Assert.That(result.SameChooser).IsTrue();
        await Assert.That(result.OwnerEnabled).IsTrue();
    }

    /// <summary>Drives a native owned chooser past an exit request and then cancels it.</summary>
    /// <returns>The dialog result, visible polls and owner state.</returns>
    private static (bool? Result, int VisibleTicks, bool SameChooser, bool OwnerEnabled) RunExitFrameDialog()
    {
        var previousFactory = PresentationRuntime.HostFactory;
        LinuxWpfBootstrap.Initialize();
        var owner = new Window { Title = "RPF Wayland frame-exit owner" };
        var dialog = new OpenFolderDialog { Title = DialogTitle, InitialDirectory = Path.GetTempPath(), AddToRecent = false };
        var visibleTicks = 0;
        var ticks = 0;
        nint firstChooser = 0;
        var sameChooser = false;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += (_, _) =>
        {
            ticks++;
            var cancel = visibleTicks > 0;
            var chooser = GtkTestDispatcher.Invoke(() =>
            {
                var widget = FindChooser();
                if (cancel && widget != 0)
                {
                    NativeMethods.Respond(widget, Cancel);
                }

                return widget;
            });
            if (chooser == 0)
            {
                CheckExitChooserTimeout(ticks);
                return;
            }

            visibleTicks++;
            if (visibleTicks == 1)
            {
                firstChooser = chooser;
                Dispatcher.ExitAllFrames();
            }
            else
            {
                sameChooser = firstChooser == chooser;
            }
        };
        try
        {
            owner.Show();
            timer.Start();
            return (dialog.ShowDialog(owner), visibleTicks, sameChooser, owner.IsEnabled);
        }
        finally
        {
            timer.Stop();
            owner.Close();
            PresentationRuntime.HostFactory = previousFactory;
        }
    }

    /// <summary>Stops a chooser test whose widget never appeared.</summary>
    /// <param name="ticks">The number of elapsed polling ticks.</param>
    private static void CheckExitChooserTimeout(int ticks)
    {
        if (ticks < MaximumTicks)
        {
            return;
        }

        throw new TimeoutException("The isolated GTK chooser did not appear.");
    }
}
