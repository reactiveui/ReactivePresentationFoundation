// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace RPF.Ribbon.Tests;

/// <summary>Runs the dispatcher for the tests of the menus of the ribbon.</summary>
internal static class RibbonMenuScene
{
    /// <summary>The time the dispatcher runs at most while it waits for a timer, in milliseconds.</summary>
    internal const int DefaultWait = 3000;

    /// <summary>The time between two looks at the condition that is waited for, in milliseconds.</summary>
    private const int Step = 20;

    /// <summary>Runs the work the dispatcher has queued at the priorities up to background.</summary>
    internal static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => frame.Continue = false, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);
    }

    /// <summary>
    /// Ends the mouse capture the way the platform does when the pointer leaves the application: the window stops being the active source and
    /// the capture is lost with no active source, as in WPF where a deactivation clears the active source before it clears the capture.
    /// </summary>
    /// <param name="window">The window that holds the capture.</param>
    internal static void LoseCaptureWithNoActiveSource(Window window) => _ = RPF.Presentation.WindowPointerRouter.SourceDeactivated(window);

    /// <summary>Runs the dispatcher until a condition holds, or the time is over.</summary>
    /// <param name="condition">The condition.</param>
    /// <param name="milliseconds">The longest time to run.</param>
    /// <returns>True when the condition holds.</returns>
    internal static bool PumpUntil(Func<bool> condition, int milliseconds = DefaultWait)
    {
        var start = TimeProvider.System.GetTimestamp();
        var limit = TimeSpan.FromMilliseconds(milliseconds);
        while (!condition() && TimeProvider.System.GetElapsedTime(start) < limit)
        {
            Pump();
            Thread.Sleep(Step);
        }

        return condition();
    }
}
