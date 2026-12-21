// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies repeat-button timing, input cancellation, and dispatcher ownership without wall-clock sleeps.</summary>
[NotInParallel]
public sealed class RepeatButtonTests
{
    /// <summary>The explicitly configured initial delay in milliseconds.</summary>
    private const int InitialDelay = 100;

    /// <summary>The explicitly configured repeat interval in milliseconds.</summary>
    private const int RepeatInterval = 20;

    /// <summary>The arranged button extent.</summary>
    private const double Extent = 40;

    /// <summary>The expected count after two click deliveries.</summary>
    private const int TwoClicks = 2;

    /// <summary>The expected count after three click deliveries.</summary>
    private const int ThreeClicks = 3;

    /// <summary>The expected count after three immediate restart clicks and one repeat.</summary>
    private const int RestartedGestureClicks = 4;

    /// <summary>Milliseconds per keyboard delay step.</summary>
    private const int DelayStepMilliseconds = 250;

    /// <summary>The maximum keyboard delay setting.</summary>
    private const int MaximumDelay = 3;

    /// <summary>The highest keyboard speed in the WPF range.</summary>
    private const int MaximumSpeed = 31;

    /// <summary>The interval at the fastest keyboard speed in milliseconds.</summary>
    private const int MinimumInterval = 33;

    /// <summary>The interval at the slowest keyboard speed in milliseconds.</summary>
    private const int MaximumInterval = 400;

    /// <summary>The element-local point inside the button.</summary>
    private static readonly Point Inside = new(1, 1);

    /// <summary>The element-local point outside the button.</summary>
    private static readonly Point Outside = new(-1, -1);

    /// <summary>Locates the retained timer once for lifecycle and subscription assertions.</summary>
    private static readonly FieldInfo RepeatTimerField = typeof(RepeatButton).GetField("_timer", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Press mode clicks immediately, waits the complete delay, and then uses the repeat cadence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressUsesInitialDelayThenCadenceAndBubblesClick()
    {
        var counts = new List<int>();
        var sources = new List<object?>();
        bool stopped;
        bool pressedAfterRelease;
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            var parent = new Grid();
            _ = parent.Children.Add(button);
            parent.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, args) => sources.Add(args.Source)));
            var clicks = 0;
            button.Click += (_, _) => clicks++;
            button.DispatchPointerPressed(Inside);
            counts.Add(clicks);
            scope.Advance(InitialDelay - 1);
            counts.Add(clicks);
            scope.Advance(1);
            counts.Add(clicks);
            scope.Advance(RepeatInterval - 1);
            counts.Add(clicks);
            scope.Advance(1);
            counts.Add(clicks);
            button.DispatchPointerReleased(Inside);
            pressedAfterRelease = button.IsPressed;
            stopped = !GetTimer(button).IsEnabled;
            scope.Advance(InitialDelay);
            counts.Add(clicks);
        }

        await Assert.That(counts).IsEquivalentTo([1, 1, TwoClicks, TwoClicks, ThreeClicks, ThreeClicks], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(sources.Count).IsEqualTo(ThreeClicks);
        await Assert.That(HaveSameSource(sources)).IsTrue();
        await Assert.That(stopped).IsTrue();
        await Assert.That(pressedAfterRelease).IsFalse();
    }

    /// <summary>Leaving capture pauses repeating and reentry starts a complete new delay.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturedPointerPausesOutsideAndReentryRestartsDelay()
    {
        var counts = new List<int>();
        bool outsidePressed;
        bool sameTimer;
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            var clicks = 0;
            button.Click += (_, _) => clicks++;
            button.DispatchPointerPressed(Inside);
            var timer = GetTimer(button);
            scope.Advance(InitialDelay);
            counts.Add(clicks);
            button.DispatchPointerMoved(Outside);
            outsidePressed = button.IsPressed;
            scope.Advance(InitialDelay);
            counts.Add(clicks);
            button.DispatchPointerMoved(Inside);
            sameTimer = ReferenceEquals(timer, GetTimer(button));
            scope.Advance(InitialDelay - 1);
            counts.Add(clicks);
            scope.Advance(1);
            counts.Add(clicks);
            button.DispatchPointerReleased(Outside);
            scope.Advance(InitialDelay);
            counts.Add(clicks);
        }

        await Assert.That(counts).IsEquivalentTo([TwoClicks, TwoClicks, TwoClicks, ThreeClicks, ThreeClicks], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(outsidePressed).IsFalse();
        await Assert.That(sameTimer).IsTrue();
    }

    /// <summary>All cancellation paths remove the timer from its dispatcher and suppress subsequent clicks.</summary>
    /// <param name="cancellation">The cancellation path to exercise.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("release")]
    [Arguments("capture")]
    [Arguments("focus")]
    [Arguments("disabled")]
    [Arguments("hidden")]
    [Arguments("unloaded")]
    [Arguments("detached")]
    public async Task CancellationStopsAndUnregistersTimer(string cancellation)
    {
        int clicks;
        bool pressed;
        bool running;
        int registered;
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            var parent = new Grid();
            _ = parent.Children.Add(button);
            clicks = 0;
            button.Click += (_, _) => clicks++;
            button.DispatchPointerPressed(Inside);
            ApplyCancellation(button, parent, cancellation);

            pressed = button.IsPressed;
            running = GetTimer(button).IsEnabled;
            registered = ((System.Collections.ICollection)typeof(Dispatcher).GetField("_timers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scope.Dispatcher)!).Count;
            scope.Advance(InitialDelay + RepeatInterval);
        }

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(pressed).IsFalse();
        await Assert.That(running).IsFalse();
        await Assert.That(registered).IsEqualTo(0);
    }

    /// <summary>A queued repeat is aborted when higher-priority input cancels the gesture first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancellationAbortsAlreadyQueuedTick()
    {
        var clicks = 0;
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            button.Click += (_, _) => clicks++;
            button.DispatchPointerPressed(Inside);
            _ = scope.Dispatcher.BeginInvoke(button.DispatchPointerCanceled, DispatcherPriority.Send);
            scope.Advance(InitialDelay);
        }

        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>A click handler may cancel immediate activation without leaving a timer or phantom repeats.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImmediateClickCanDisableControlAndPreventRepeat()
    {
        var clicks = 0;
        bool running;
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            button.Click += (_, _) =>
            {
                clicks++;
                button.IsEnabled = false;
            };
            button.DispatchPointerPressed(Inside);
            running = GetTimer(button).IsEnabled;
            scope.Advance(InitialDelay);
        }

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(running).IsFalse();
    }

    /// <summary>Zero delay schedules one repeat per dispatcher pump and cancellation ends the cadence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroDelayRepeatsOnNextPumpWithoutSynchronousRecursion()
    {
        var counts = new List<int>();
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            button.Delay = 0;
            var clicks = 0;
            button.Click += (_, _) => clicks++;
            button.DispatchPointerPressed(Inside);
            counts.Add(clicks);
            scope.Advance(0);
            counts.Add(clicks);
            scope.Advance(0);
            counts.Add(clicks);
            scope.Advance(RepeatInterval);
            counts.Add(clicks);
            button.DispatchPointerCanceled();
        }

        await Assert.That(counts).IsEquivalentTo([1, TwoClicks, TwoClicks, ThreeClicks], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Shutdown removes the timer and prevents queued repeated activation from running.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DispatcherShutdownStopsTimerAndRejectsPendingRepeat()
    {
        var clicks = 0;
        bool running;
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            button.Click += (_, _) => clicks++;
            button.DispatchPointerPressed(Inside);
            _ = scope.Dispatcher.BeginInvoke(scope.Dispatcher.InvokeShutdown, DispatcherPriority.Send);
            scope.Advance(InitialDelay);
            running = GetTimer(button).IsEnabled;
        }

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(running).IsFalse();
    }

    /// <summary>Space repeats through the timer, native repeat packets cannot double-fire, and Enter remains a single activation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpaceUsesTimerAndEnterDoesNotStartRepeating()
    {
        var counts = new List<int>();
        bool runningAfterEnter;
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            var clicks = 0;
            button.Click += (_, _) => clicks++;
            _ = button.Focus();
            RaiseKey(button, System.Windows.Input.Key.Space, true);
            RaiseKey(button, System.Windows.Input.Key.Space, true, true);
            counts.Add(clicks);
            scope.Advance(InitialDelay);
            counts.Add(clicks);
            RaiseKey(button, System.Windows.Input.Key.Space, false);
            scope.Advance(InitialDelay);
            counts.Add(clicks);
            RaiseKey(button, System.Windows.Input.Key.Return, true);
            RaiseKey(button, System.Windows.Input.Key.Return, true, true);
            runningAfterEnter = GetTimer(button).IsEnabled;
            scope.Advance(InitialDelay);
            counts.Add(clicks);
        }

        await Assert.That(counts).IsEquivalentTo([1, TwoClicks, TwoClicks, ThreeClicks], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(runningAfterEnter).IsFalse();
    }

    /// <summary>Release mode waits for release and Hover mode activates once on entry and then repeats.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AlternateClickModesHaveDistinctActivationPoints()
    {
        var counts = new List<int>();
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            button.ClickMode = ClickMode.Release;
            var clicks = 0;
            button.Click += (_, _) => clicks++;
            button.DispatchPointerPressed(Inside);
            counts.Add(clicks);
            button.DispatchPointerReleased(Inside);
            counts.Add(clicks);
            button.ClickMode = ClickMode.Hover;
            button.DispatchPointerEntered(Inside);
            button.DispatchPointerMoved(Inside);
            counts.Add(clicks);
            scope.Advance(InitialDelay);
            counts.Add(clicks);
            button.DispatchPointerExited(Outside);
            scope.Advance(InitialDelay);
            counts.Add(clicks);
        }

        await Assert.That(counts).IsEquivalentTo([0, 1, TwoClicks, ThreeClicks, ThreeClicks], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Repeated gestures reuse the timer and do not accumulate tick subscriptions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RestartedGesturesReuseOneTimerAndOneCallback()
    {
        var clicks = 0;
        bool sameTimer;
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            button.Click += (_, _) => clicks++;
            button.DispatchPointerPressed(Inside);
            var timer = GetTimer(button);
            button.DispatchPointerCanceled();
            button.DispatchPointerPressed(Inside);
            button.DispatchPointerCanceled();
            button.DispatchPointerPressed(Inside);
            sameTimer = ReferenceEquals(timer, GetTimer(button));
            scope.Advance(InitialDelay);
            button.DispatchPointerCanceled();
        }

        await Assert.That(clicks).IsEqualTo(RestartedGestureClicks);
        await Assert.That(sameTimer).IsTrue();
    }

    /// <summary>Timing changes update the active delay and cadence without native repeat packets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TimingChangesRescheduleActivePhase()
    {
        var counts = new List<int>();
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            var clicks = 0;
            button.Click += (_, _) => clicks++;
            button.DispatchPointerPressed(Inside);
            scope.Advance(RepeatInterval);
            button.Delay = RepeatInterval;
            scope.Advance(RepeatInterval - 1);
            counts.Add(clicks);
            scope.Advance(1);
            counts.Add(clicks);
            button.Interval = InitialDelay;
            scope.Advance(RepeatInterval);
            counts.Add(clicks);
            scope.Advance(InitialDelay - RepeatInterval);
            counts.Add(clicks);
        }

        await Assert.That(counts).IsEquivalentTo([1, TwoClicks, TwoClicks, ThreeClicks], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Repeat clicks run on the creating UI dispatcher and cross-thread input or timing mutations are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TimerUsesOwningDispatcherAndRejectsForeignThreadMutations()
    {
        bool correctDispatcher;
        var clickOnOwner = true;
        Exception? inputError = null;
        Exception? propertyError = null;
        using (var scope = new ClockScope())
        {
            var button = CreateButton();
            button.Click += (_, _) => clickOnOwner &= button.Dispatcher.CheckAccess();
            button.DispatchPointerPressed(Inside);
            var timerDispatcher = GetTimer(button).Dispatcher;
            correctDispatcher = ReferenceEquals(timerDispatcher, button.Dispatcher) && ReferenceEquals(button.Dispatcher, scope.Dispatcher);
            var worker = new Thread(() =>
            {
                try
                {
                    button.DispatchPointerCanceled();
                }
                catch (InvalidOperationException exception)
                {
                    inputError = exception;
                }

                try
                {
                    button.Interval = InitialDelay;
                }
                catch (InvalidOperationException exception)
                {
                    propertyError = exception;
                }
            });
            worker.Start();
            worker.Join();
            scope.Advance(InitialDelay);
            button.DispatchPointerCanceled();
        }

        await Assert.That(correctDispatcher).IsTrue();
        await Assert.That(clickOnOwner).IsTrue();
        await Assert.That(inputError).IsTypeOf<InvalidOperationException>();
        await Assert.That(propertyError).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Zero delay is legal, invalid durations and click modes are rejected, and pressed state is read-only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndValidationMatchPublicContract()
    {
        var button = new RepeatButton();
        var mode = button.ClickMode;
        var defaultDelay = button.Delay;
        var defaultInterval = button.Interval;
        button.Delay = 0;
        var invalidDelay = CaptureMutationError(() => button.Delay = -1);
        var zeroInterval = CaptureMutationError(() => button.Interval = 0);
        var invalidInterval = CaptureMutationError(() => button.Interval = -1);
        var invalidMode = CaptureMutationError(() => button.ClickMode = (ClickMode)(-1));
        var pressedWrite = CaptureMutationError(() => button.SetValue(ButtonBase.IsPressedProperty, true));
        await Assert.That(mode).IsEqualTo(ClickMode.Press);
        var delay = SystemParameters.KeyboardDelay;
        var speed = SystemParameters.KeyboardSpeed;
        await Assert.That(delay).IsBetween(0, MaximumDelay);
        await Assert.That(speed).IsBetween(0, MaximumSpeed);
        await Assert.That(defaultDelay).IsEqualTo((delay + 1) * DelayStepMilliseconds);
        var remaining = MaximumSpeed - speed;
        await Assert.That(defaultInterval).IsEqualTo(MinimumInterval + (remaining * (MaximumInterval - MinimumInterval) / MaximumSpeed));
        await Assert.That(invalidDelay).IsTypeOf<ArgumentException>();
        await Assert.That(zeroInterval).IsTypeOf<ArgumentException>();
        await Assert.That(invalidInterval).IsTypeOf<ArgumentException>();
        await Assert.That(invalidMode).IsTypeOf<ArgumentException>();
        await Assert.That(pressedWrite).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Creates an arranged button with deterministic explicit timing.</summary>
    /// <returns>The button to exercise.</returns>
    private static RepeatButton CreateButton()
    {
        var button = new RepeatButton { Delay = InitialDelay, Interval = RepeatInterval };
        button.Measure(new(Extent, Extent));
        button.Arrange(new(0, 0, Extent, Extent));
        return button;
    }

    /// <summary>Reads the private timer to verify cleanup without exposing implementation hooks publicly.</summary>
    /// <param name="button">The button with an active or previously active timer.</param>
    /// <returns>The retained dispatcher timer.</returns>
    private static DispatcherTimer GetTimer(RepeatButton button) => (DispatcherTimer)RepeatTimerField.GetValue(button)!;

    /// <summary>Checks that all bubbling deliveries preserve one event source without a LINQ pipeline.</summary>
    /// <param name="sources">The observed routed-event sources.</param>
    /// <returns>Whether at least one delivery exists and every source has identical reference identity.</returns>
    private static bool HaveSameSource(List<object?> sources)
    {
        if (sources.Count == 0)
        {
            return false;
        }

        foreach (var source in sources)
        {
            if (!ReferenceEquals(source, sources[0]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Exercises one explicit cancellation path without ambiguous switch-section brace rules.</summary>
    /// <param name="button">The pressed button.</param>
    /// <param name="parent">The button's visual parent.</param>
    /// <param name="cancellation">The cancellation path.</param>
    private static void ApplyCancellation(RepeatButton button, Grid parent, string cancellation)
    {
        if (cancellation == "release")
        {
            button.DispatchPointerReleased(Inside);
            return;
        }

        if (cancellation == "capture")
        {
            button.DispatchPointerCanceled();
            return;
        }

        if (cancellation == "focus")
        {
            _ = System.Windows.Input.Keyboard.Focus(null);
            return;
        }

        if (cancellation == "disabled")
        {
            button.IsEnabled = false;
            return;
        }

        if (cancellation == "hidden")
        {
            button.Visibility = Visibility.Hidden;
            return;
        }

        if (cancellation == "unloaded")
        {
            button.RaiseEvent(new(FrameworkElement.UnloadedEvent));
            return;
        }

        if (cancellation == "detached")
        {
            parent.Children.Remove(button);
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(cancellation), cancellation, "Unknown cancellation test scenario.");
    }

    /// <summary>Captures invalid dependency-property assignments before assertions can switch threads.</summary>
    /// <param name="mutation">The invalid property assignment.</param>
    /// <returns>The validation exception, if raised.</returns>
    private static Exception? CaptureMutationError(Action mutation)
    {
        try
        {
            mutation();
            return null;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return exception;
        }
    }

    /// <summary>Routes one physical key transition.</summary>
    /// <param name="button">The input target.</param>
    /// <param name="key">The key identity.</param>
    /// <param name="down">Whether the key is pressed.</param>
    /// <param name="repeat">Whether the packet is a native repeat.</param>
    private static void RaiseKey(RepeatButton button, System.Windows.Input.Key key, bool down, bool repeat = false) => button.RaiseEvent(
        new System.Windows.Input.KeyEventArgs(key, System.Windows.Input.ModifierKeys.None, repeat) { RoutedEvent = down ? UIElement.KeyDownEvent : UIElement.KeyUpEvent });

    /// <summary>Installs an explicitly advanced clock only on the current test thread, restoring it before asynchronous assertions.</summary>
    private sealed class ClockScope : IDisposable
    {
        /// <summary>Locates the dispatcher's thread-local identity.</summary>
        private static readonly FieldInfo CurrentField = typeof(Dispatcher).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;

        /// <summary>Preserves the test thread's previous dispatcher.</summary>
        private readonly Dispatcher _previous = System.Windows.Threading.Dispatcher.CurrentDispatcher;

        /// <summary>Provides a monotonic manual clock.</summary>
        private readonly ManualClock _clock = new();

        /// <summary>Initializes a new instance of the <see cref="ClockScope"/> class.</summary>
        public ClockScope()
        {
            Dispatcher = new(_clock);
            CurrentField.SetValue(null, Dispatcher);
        }

        /// <summary>Gets the dispatcher installed for the synchronous input operations.</summary>
        public Dispatcher Dispatcher { get; }

        /// <summary>Advances virtual time and pumps UI work.</summary>
        /// <param name="milliseconds">The amount of elapsed time.</param>
        public void Advance(int milliseconds)
        {
            _clock.Advance(milliseconds);
            Dispatcher.Pump();
        }

        /// <summary>Cancels retained timers and restores the previous dispatcher before any await.</summary>
        public void Dispose()
        {
            _ = System.Windows.Input.Keyboard.Focus(null);
            Dispatcher.InvokeShutdown();
            CurrentField.SetValue(null, _previous);
        }
    }

    /// <summary>Provides the timer's deterministic monotonic timestamps.</summary>
    private sealed class ManualClock : TimeProvider
    {
        /// <summary>Stores elapsed ticks.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances monotonic virtual time.</summary>
        /// <param name="milliseconds">The elapsed milliseconds.</param>
        public void Advance(int milliseconds) => _ticks += TimeSpan.FromMilliseconds(milliseconds).Ticks;
    }
}
