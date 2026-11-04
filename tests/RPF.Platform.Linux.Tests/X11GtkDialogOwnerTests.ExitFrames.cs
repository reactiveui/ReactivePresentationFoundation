// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Platform.Linux.Tests;

/// <summary>Exercises GTK chooser behavior on an isolated X11 server.</summary>
public sealed partial class X11GtkDialogOwnerTests
{
    /// <summary>A dispatcher exit request does not dismiss the native chooser.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChooserRemainsOpenAfterExitAllFrames()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_X11_DIALOG_OWNER_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Xvfb display with RPF_X11_DIALOG_OWNER_TESTS=1.");
            return;
        }

        VerifyIsolation();
        var observation = await Task.Run(static () =>
        {
            var dialog = new OpenFolderDialog { Title = Title, InitialDirectory = Path.GetTempPath(), AddToRecent = false };
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
            var visibleTicks = 0;
            timer.Tick += (_, _) =>
            {
                var chooser = FindChooser();
                if (chooser == 0)
                {
                    return;
                }

                visibleTicks++;
                if (visibleTicks == 1)
                {
                    Dispatcher.ExitAllFrames();
                }
                else
                {
                    NativeMethods.Respond(chooser, Cancel);
                }
            };
            timer.Start();
            try
            {
                return (Result: dialog.ShowDialog(), VisibleTicks: visibleTicks);
            }
            finally
            {
                timer.Stop();
            }
        }).WaitAsync(TimeSpan.FromSeconds(WatchdogSeconds));

        await Assert.That(observation.Result).IsFalse();
        await Assert.That(observation.VisibleTicks).IsGreaterThan(1);
    }
}
