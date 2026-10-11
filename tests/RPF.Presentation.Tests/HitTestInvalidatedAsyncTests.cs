// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <c>InputManager.HitTestInvalidatedAsync</c> is raised, once and after the work that changed the hit test.</summary>
[NotInParallel]
public sealed class HitTestInvalidatedAsyncTests
{
    /// <summary>The number of dispatcher rounds a test lets the dispatcher run.</summary>
    private const int Rounds = 5;

    /// <summary>The size of the test element.</summary>
    private const double Size = 10;

    /// <summary>A larger size of the test element.</summary>
    private const double LargerSize = 20;

    /// <summary>Verifies a layout pass that moved or resized content raises the event, after the layout and not within it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutRaisesTheEventAfterwards()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var target = new Border { Width = Size, Height = Size };
            var owner = new Window { Content = target };
            owner.Show();
            owner.UpdateLayout();
            PumpRounds();
            var count = 0;
            EventHandler handler = (_, _) => count++;
            InputManager.Current.HitTestInvalidatedAsync += handler;
            target.Width = LargerSize;
            owner.UpdateLayout();
            var duringLayout = count;
            PumpRounds();
            InputManager.Current.HitTestInvalidatedAsync -= handler;
            owner.Close();
            return (duringLayout, count);
        });

        await Assert.That(result.duringLayout).IsEqualTo(0);
        await Assert.That(result.count).IsEqualTo(1);
    }

    /// <summary>Verifies several changes before the dispatcher runs raise the event once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ManyChangesRaiseTheEventOnce()
    {
        var count = await PopupTests.OnUiThread(static _ =>
        {
            var target = new Border { Width = Size, Height = Size };
            var owner = new Window { Content = target };
            owner.Show();
            owner.UpdateLayout();
            PumpRounds();
            var raised = 0;
            EventHandler handler = (_, _) => raised++;
            InputManager.Current.HitTestInvalidatedAsync += handler;
            target.IsHitTestVisible = false;
            target.IsHitTestVisible = true;
            target.Width = LargerSize;
            owner.UpdateLayout();
            PumpRounds();
            InputManager.Current.HitTestInvalidatedAsync -= handler;
            owner.Close();
            return raised;
        });

        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Verifies a change of the hit test visibility raises the event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestVisibilityRaisesTheEvent()
    {
        var count = await PopupTests.OnUiThread(static _ =>
        {
            var target = new Border { Width = Size, Height = Size };
            var owner = new Window { Content = target };
            owner.Show();
            owner.UpdateLayout();
            PumpRounds();
            var raised = 0;
            EventHandler handler = (_, _) => raised++;
            InputManager.Current.HitTestInvalidatedAsync += handler;
            target.IsHitTestVisible = false;
            PumpRounds();
            InputManager.Current.HitTestInvalidatedAsync -= handler;
            owner.Close();
            return raised;
        });

        await Assert.That(count).IsGreaterThanOrEqualTo(1);
    }

    /// <summary>Runs the dispatcher of the calling thread for a few rounds.</summary>
    private static void PumpRounds()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var frame = new DispatcherFrame();
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new DispatcherOperationCallback(ExitFrame), frame);
            Dispatcher.PushFrame(frame);
        }
    }

    /// <summary>Ends a dispatcher frame.</summary>
    /// <param name="state">The frame.</param>
    /// <returns>Nothing.</returns>
    private static object? ExitFrame(object state)
    {
        ((DispatcherFrame)state).Continue = false;
        return null;
    }
}
