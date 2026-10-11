// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Checks dispatcher progress while the native modal chooser is visible.</summary>
public sealed partial class OpenFolderDialogWindowsNativeTests
{
    /// <summary>A dispatcher timer continues on its owner thread while the native chooser is open.</summary>
    /// <param name="insidePump">Whether presentation begins inside an already executing dispatcher operation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeModalLoopContinuesDispatcherTimers(bool insidePump)
    {
        if (!Enabled())
        {
            Skip.Test(SkipReason);
            return;
        }

        var root = CreateFolders();
        try
        {
            var observation = await OnOwnerThread(() => RunTimerScenario(root.FullName, insidePump));
            await Assert.That(observation.Result).IsTrue();
            await Assert.That(observation.Elapsed > observation.Interval).IsTrue();
            await Assert.That(observation.Ticks).IsGreaterThan(0);
            await Assert.That(observation.OwnerThread).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Runs the timer scenario either directly or inside an executing dispatcher operation.</summary>
    /// <param name="root">The owned parent directory.</param>
    /// <param name="insidePump">Whether to nest presentation in the dispatcher pump.</param>
    /// <returns>The observed timer progress.</returns>
    private static (bool? Result, int Ticks, bool OwnerThread, TimeSpan Elapsed, TimeSpan Interval) RunTimerScenario(string root, bool insidePump)
    {
        if (!insidePump)
        {
            return ShowWithTimer(root, "dispatcher timer - wait then accept");
        }

        var dispatcher = Dispatcher.CurrentDispatcher;
        (bool? Result, int Ticks, bool OwnerThread, TimeSpan Elapsed, TimeSpan Interval) observation = default;
        _ = dispatcher.BeginInvoke(new(() => observation = ShowWithTimer(root, "nested dispatcher timer - wait then accept")));
        dispatcher.Pump();
        return observation;
    }

    /// <summary>Measures owner-thread ticks delivered before the user accepts the real shell chooser.</summary>
    /// <param name="root">The owned parent directory.</param>
    /// <param name="stage">The interaction stage.</param>
    /// <returns>The observed timer progress.</returns>
    private static (bool? Result, int Ticks, bool OwnerThread, TimeSpan Elapsed, TimeSpan Interval) ShowWithTimer(string root, string stage)
    {
        var dialog = CreateDialog(root, stage);
        var owner = Thread.CurrentThread;
        var ticks = 0;
        var ownerThread = true;
        const int TimerIntervalMilliseconds = 50;
        var interval = TimeSpan.FromMilliseconds(TimerIntervalMilliseconds);
        var timer = new DispatcherTimer { Interval = interval };
        timer.Tick += (_, _) =>
        {
            ticks++;
            ownerThread &= Thread.CurrentThread == owner;
        };
        var started = Stopwatch.GetTimestamp();
        var ticksAtAcceptance = 0;
        dialog.FolderOk += (_, _) => ticksAtAcceptance = ticks;
        timer.Start();
        try
        {
            var result = dialog.ShowDialog();
            return (Result: result, Ticks: ticksAtAcceptance, OwnerThread: ownerThread, Elapsed: Stopwatch.GetElapsedTime(started), Interval: interval);
        }
        finally
        {
            timer.Stop();
        }
    }
}
