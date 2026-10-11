// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace RPF.Platform.Tests;

/// <summary>Checks that browser overlay input fixtures retire their queued layout.</summary>
[NotInParallel]
public sealed class BrowserOverlayLayoutIsolationTests
{
    /// <summary>The successor's finite layout extent.</summary>
    private const double Extent = 40;

    /// <summary>A later text-free layout must not measure an overlay editor after its temporary measurer is restored.</summary>
    /// <param name="keyboardTraversal">Whether to run the keyboard traversal fixture.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OverlayInputFixtureDoesNotLeaveTextLayoutForAnotherRoot(bool keyboardTraversal)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => RunScenario(completion, keyboardTraversal)) { IsBackground = true };
        thread.Start();
        await Assert.That(await completion.Task).IsTrue();
    }

    /// <summary>Runs both layouts on a fresh owner dispatcher and restores ambient state after shutdown.</summary>
    /// <param name="completion">The result published after cleanup.</param>
    /// <param name="keyboardTraversal">Whether to run the keyboard traversal fixture.</param>
    private static void RunScenario(TaskCompletionSource<bool> completion, bool keyboardTraversal)
    {
        var previousContext = SynchronizationContext.Current;
        var previousMeasurer = TextServices.Measurer;
        var dispatcher = Dispatcher.CurrentDispatcher;
        Exception? failure = null;
        var valid = false;
        try
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            TextServices.Measurer = null;
            var frame = new DispatcherFrame();
            _ = ExecuteScenario(dispatcher, frame, keyboardTraversal, value => valid = value, exception => failure = exception);
            Dispatcher.PushFrame(frame);
            var pumped = false;
            _ = dispatcher.BeginInvoke(() => pumped = true);
            dispatcher.Pump();
            valid &= pumped;
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }
        finally
        {
            try
            {
                dispatcher.InvokeShutdown();
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }
            finally
            {
                TextServices.Measurer = previousMeasurer;
                SynchronizationContext.SetSynchronizationContext(previousContext);
            }
        }

        if (failure is null)
        {
            completion.SetResult(valid);
        }
        else
        {
            completion.SetException(failure);
        }
    }

    /// <summary>Runs the real fixture before a successor with no text backend.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="frame">The frame that ends before the successor pumps queued work.</param>
    /// <param name="keyboardTraversal">Whether to run the keyboard traversal fixture.</param>
    /// <param name="observe">Records successor validity.</param>
    /// <param name="fail">Records any scenario failure.</param>
    /// <returns>The scenario task.</returns>
    private static async Task ExecuteScenario(Dispatcher dispatcher, DispatcherFrame frame, bool keyboardTraversal, Action<bool> observe, Action<Exception> fail)
    {
        try
        {
            var fixture = new BrowserOverlayInputTests();
            if (keyboardTraversal)
            {
                await RunPrecedingFixtures();
                await fixture.UncoveredBrowserAndOverlayTabTargetsRemainUsable();
                await new ComboBoxInputTests().PointerThroughExplicitVisualSelectsItemAndClosesPopup();
            }
            else
            {
                await fixture.OverlayTextAndGoRouteToControlsAboveBrowser();
            }

            dispatcher.VerifyAccess();
            await Assert.That(TextServices.Measurer).IsNull();
            var successor = new Border();
            successor.Measure(new(Extent, Extent));
            successor.Arrange(new(0, 0, Extent, Extent));
            successor.UpdateLayout();
            observe(successor.IsMeasureValid && successor.IsArrangeValid);
        }
        catch (Exception exception)
        {
            fail(exception);
        }
        finally
        {
            frame.Continue = false;
        }
    }

    /// <summary>Replays the browser fixtures preceding the failing dispatcher pump.</summary>
    /// <returns>The asynchronous fixture work.</returns>
    private static async Task RunPrecedingFixtures()
    {
        var activation = new BrowserActivationInputTests();
        await activation.NativeForwardingActivatesButtonOnce();
        await activation.DeactivationCancelsButton();
        await activation.HoverButtonReactivatesAfterExit();
        await activation.PressCallbackCanDeactivate();
        await activation.PressCallbackCanDetach();
        await activation.ThrowingPressCallbackCancelsCapture();
        await activation.ReentrantPressKeepsNewCapture();
        await activation.NonfocusableThumbReceivesCanceledDrag();
        var hover = new BrowserHoverInputTests();
        await hover.MotionRoutesIndependentViewsAndLeaveTransitions();
        await hover.MotionRejectsHiddenAndDisposedViews();
        await hover.HiddenPressedViewCancelsOnce();
        await hover.ChordedButtonsRemainCancelableUntilAllAreReleased();
        await new BrowserOverlayInputTests().OverlayTextAndGoRouteToControlsAboveBrowser();
    }
}
