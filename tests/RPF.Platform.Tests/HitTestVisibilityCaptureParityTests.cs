// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Checks deferred pointer capture reevaluation after hit-test visibility changes.</summary>
[NotInParallel]
public sealed class HitTestVisibilityCaptureParityTests
{
    /// <summary>The square viewport and button extent.</summary>
    private const int Extent = 100;

    /// <summary>The root-local coordinate within both buttons.</summary>
    private const int InsideCoordinate = 10;

    /// <summary>The number of expected clicks for one successful release.</summary>
    private const int SingleClick = 1;

    /// <summary>The maximum time allowed for an isolated dispatcher scenario.</summary>
    private const int WorkerJoinSeconds = 30;

    /// <summary>Target or ancestor hit-test invisibility cancels capture after dispatcher reevaluation.</summary>
    /// <param name="ancestor">Whether to change the containing element instead of the target.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HitTestInvisibilityCancelsPressedGestureAfterPump(bool ancestor)
    {
        var result = RunOnOwner(() =>
        {
            var (root, _, upper, input) = CreateOverlappingButtons();
            var clicks = 0;
            upper.Click += (_, _) => clicks++;
            var point = new Point(InsideCoordinate, InsideCoordinate);
            try
            {
                input.PointerPressed(point);
                var pressedBefore = upper.IsPressed;
                var focusedBefore = ReferenceEquals(Keyboard.FocusedElement, upper);
                UIElement changed = ancestor ? root : upper;
                changed.IsHitTestVisible = false;
                root.Dispatcher.Pump();
                var pressedAfter = upper.IsPressed;
                var focusedAfter = ReferenceEquals(Keyboard.FocusedElement, upper);
                input.PointerReleased(point);
                return (pressedBefore, focusedBefore, pressedAfter, focusedAfter, clicks);
            }
            finally
            {
                input.Deactivate();
            }
        });

        await Assert.That(result.pressedBefore).IsTrue();
        await Assert.That(result.focusedBefore).IsTrue();
        await Assert.That(result.pressedAfter).IsFalse();
        await Assert.That(result.focusedAfter).IsTrue();
        await Assert.That(result.clicks).IsEqualTo(0);
    }

    /// <summary>Restoring hit-test visibility before the queued check retains capture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RestoreBeforePumpRetainsPressedGesture()
    {
        var result = RunOnOwner(() =>
        {
            var (root, _, upper, input) = CreateOverlappingButtons();
            var clicks = 0;
            upper.Click += (_, _) => clicks++;
            var point = new Point(InsideCoordinate, InsideCoordinate);
            try
            {
                input.PointerPressed(point);
                upper.IsHitTestVisible = false;
                upper.IsHitTestVisible = true;
                root.Dispatcher.Pump();
                var pressedAfter = upper.IsPressed;
                var focusedAfter = ReferenceEquals(Keyboard.FocusedElement, upper);
                input.PointerReleased(point);
                return (pressedAfter, focusedAfter, clicks);
            }
            finally
            {
                input.Deactivate();
            }
        });

        await Assert.That(result.pressedAfter).IsTrue();
        await Assert.That(result.focusedAfter).IsTrue();
        await Assert.That(result.clicks).IsEqualTo(SingleClick);
    }

    /// <summary>Capture reevaluation runs at input priority between normal and background callbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CaptureReevaluationRunsAtInputPriority()
    {
        var result = RunOnOwner(() =>
        {
            var (root, _, upper, input) = CreateOverlappingButtons();
            var point = new Point(InsideCoordinate, InsideCoordinate);
            var normalObserved = false;
            var normalPressed = false;
            var backgroundObserved = false;
            var backgroundPressed = true;
            try
            {
                input.PointerPressed(point);
                upper.IsHitTestVisible = false;
                var immediatelyPressed = upper.IsPressed;
                _ = root.Dispatcher.BeginInvoke(
                    () =>
                    {
                        normalObserved = true;
                        normalPressed = upper.IsPressed;
                    },
                    System.Windows.Threading.DispatcherPriority.Normal);
                _ = root.Dispatcher.BeginInvoke(
                    () =>
                    {
                        backgroundObserved = true;
                        backgroundPressed = upper.IsPressed;
                    },
                    System.Windows.Threading.DispatcherPriority.Background);
                root.Dispatcher.Pump();
                return (immediatelyPressed, normalObserved, normalPressed, backgroundObserved, backgroundPressed);
            }
            finally
            {
                input.Deactivate();
            }
        });

        await Assert.That(result.immediatelyPressed).IsTrue();
        await Assert.That(result.normalObserved).IsTrue();
        await Assert.That(result.normalPressed).IsTrue();
        await Assert.That(result.backgroundObserved).IsTrue();
        await Assert.That(result.backgroundPressed).IsFalse();
    }

    /// <summary>Queued or removed old-target subscriptions cannot cancel a newer gesture.</summary>
    /// <param name="releaseOld">Whether to release the original target before changing it.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OldTargetChangeDoesNotCancelNewGesture(bool releaseOld)
    {
        var result = RunOnOwner(() =>
        {
            var (root, lower, upper, input) = CreateOverlappingButtons();
            var lowerClicks = 0;
            var upperClicks = 0;
            lower.Click += (_, _) => lowerClicks++;
            upper.Click += (_, _) => upperClicks++;
            var point = new Point(InsideCoordinate, InsideCoordinate);
            try
            {
                input.PointerPressed(point);
                if (releaseOld)
                {
                    input.PointerReleased(point);
                }

                upper.IsHitTestVisible = false;
                input.PointerPressed(point);
                root.Dispatcher.Pump();
                var lowerPressed = lower.IsPressed;
                input.PointerReleased(point);
                return (lowerPressed, lowerClicks, upperClicks);
            }
            finally
            {
                input.Deactivate();
            }
        });

        await Assert.That(result.lowerPressed).IsTrue();
        await Assert.That(result.lowerClicks).IsEqualTo(SingleClick);
        await Assert.That(result.upperClicks).IsEqualTo(releaseOld ? SingleClick : 0);
    }

    /// <summary>A queued reevaluation checks a newer captured target's current eligibility.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingReevaluationCancelsIneligibleReplacement()
    {
        var result = RunOnOwner(() =>
        {
            var (root, lower, upper, input) = CreateOverlappingButtons();
            var lowerClicks = 0;
            lower.Click += (_, _) => lowerClicks++;
            var point = new Point(InsideCoordinate, InsideCoordinate);
            try
            {
                input.PointerPressed(point);
                upper.IsHitTestVisible = false;
                input.PointerPressed(point);
                var replacementPressed = lower.IsPressed;
                lower.IsHitTestVisible = false;
                root.Dispatcher.Pump();
                var pressedAfterPump = lower.IsPressed;
                input.PointerReleased(point);
                return (replacementPressed, pressedAfterPump, lowerClicks);
            }
            finally
            {
                input.Deactivate();
            }
        });

        await Assert.That(result.replacementPressed).IsTrue();
        await Assert.That(result.pressedAfterPump).IsFalse();
        await Assert.That(result.lowerClicks).IsEqualTo(0);
    }

    /// <summary>Runs a scenario on a fresh owner thread and shuts down its dispatcher.</summary>
    /// <typeparam name="T">The immutable scenario result type.</typeparam>
    /// <param name="scenario">The complete owner-thread scenario.</param>
    /// <returns>The captured scenario result.</returns>
    private static T RunOnOwner<T>(Func<T> scenario)
    {
        T result = default!;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            try
            {
                result = scenario();
            }
            catch (Exception exception)
            {
                failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                try
                {
                    dispatcher.InvokeShutdown();
                }
                catch (Exception exception)
                {
                    failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(WorkerJoinSeconds)))
        {
            throw new TimeoutException("The isolated input scenario did not finish.");
        }

        failure?.Throw();
        return result;
    }

    /// <summary>Builds an arranged root with a later-drawn button covering an earlier button.</summary>
    /// <returns>The root, lower button, upper button and input dispatcher.</returns>
    private static (Grid Root, Button Lower, Button Upper, WindowInputDispatcher Input) CreateOverlappingButtons()
    {
        var root = new Grid();
        var lower = new Button { Width = Extent, Height = Extent, ClickMode = ClickMode.Release };
        var upper = new Button { Width = Extent, Height = Extent, ClickMode = ClickMode.Release };
        _ = root.Children.Add(lower);
        _ = root.Children.Add(upper);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        return (root, lower, upper, new(root));
    }
}
