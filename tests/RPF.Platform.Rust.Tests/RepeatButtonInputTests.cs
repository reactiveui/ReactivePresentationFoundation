// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies native pointer and keyboard routing drives repeat gestures without duplicate activation.</summary>
[NotInParallel]
public sealed class RepeatButtonInputTests
{
    /// <summary>The explicit initial repeat delay.</summary>
    private const int DelayMilliseconds = 100;

    /// <summary>The explicit repeated-click cadence.</summary>
    private const int IntervalMilliseconds = 20;

    /// <summary>The click count after initial activation and the first timed repeat.</summary>
    private const int ClicksAfterFirstRepeat = 2;

    /// <summary>The root and button extent.</summary>
    private const double Extent = 40;

    /// <summary>The native Space key code.</summary>
    private const uint SpaceCode = 5;

    /// <summary>The native released-key packet kind.</summary>
    private const uint ReleasedKind = 2;

    /// <summary>The point within the button and its nonfocusable content.</summary>
    private static readonly Point Inside = new(1, 1);

    /// <summary>The point outside the window's hit-test bounds.</summary>
    private static readonly Point Outside = new(-1, -1);

    /// <summary>A pointer press through nonfocusable content activates its repeat-button ancestor once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerThroughContentRepeatsAndReleaseOutsideCancels()
    {
        var counts = new List<int>();
        var focused = false;
        var released = false;
        WithClock((dispatcher, clock) =>
        {
            var button = CreateButton();
            button.Content = new Border { Width = Extent, Height = Extent, Focusable = false };
            var input = CreateInput(button);
            var clicks = 0;
            button.Click += (_, _) => clicks++;
            input.PointerPressed(Inside);
            focused = button.IsKeyboardFocused;
            counts.Add(clicks);
            clock.Advance(dispatcher, DelayMilliseconds);
            counts.Add(clicks);
            input.PointerReleased(Outside);
            released = !button.IsPressed;
            clock.Advance(dispatcher, DelayMilliseconds);
            counts.Add(clicks);
            input.Deactivate();
        });

        await Assert.That(counts).IsEquivalentTo([1, ClicksAfterFirstRepeat, ClicksAfterFirstRepeat], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(focused).IsTrue();
        await Assert.That(released).IsTrue();
    }

    /// <summary>Native Space repeat packets do not add clicks to the dispatcher timer's cadence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeSpaceRepeatPacketsDoNotDoubleActivate()
    {
        var counts = new List<int>();
        var released = false;
        WithClock((dispatcher, clock) =>
        {
            var button = CreateButton();
            var input = CreateInput(button);
            var clicks = 0;
            button.Click += (_, _) => clicks++;
            _ = button.Focus();
            input.Dispatch(new() { Version = 1, Kind = 1, Key = SpaceCode });
            input.Dispatch(new() { Version = 1, Kind = 1, Key = SpaceCode, Repeat = 1 });
            counts.Add(clicks);
            clock.Advance(dispatcher, DelayMilliseconds);
            counts.Add(clicks);
            input.Dispatch(new() { Version = 1, Kind = ReleasedKind, Key = SpaceCode });
            released = !button.IsPressed;
            clock.Advance(dispatcher, DelayMilliseconds);
            counts.Add(clicks);
            input.Deactivate();
        });

        await Assert.That(counts).IsEquivalentTo([1, ClicksAfterFirstRepeat, ClicksAfterFirstRepeat], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(released).IsTrue();
    }

    /// <summary>Deactivation cancels capture without treating a synthetic origin position as a release click.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeactivationCancelsReleaseModeWithoutClicking()
    {
        var clicks = 0;
        var pressed = true;
        WithClock((dispatcher, clock) =>
        {
            var button = CreateButton();
            button.ClickMode = ClickMode.Release;
            var input = CreateInput(button);
            button.Click += (_, _) => clicks++;
            input.PointerPressed(Inside);
            input.Deactivate();
            pressed = button.IsPressed;
            clock.Advance(dispatcher, DelayMilliseconds);
        });

        await Assert.That(clicks).IsEqualTo(0);
        await Assert.That(pressed).IsFalse();
    }

    /// <summary>Unpressed native pointer motion enters Hover mode, repeats, and cancels on exit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeHoverEntryRepeatsAndExitCancels()
    {
        var counts = new List<int>();
        var pressed = true;
        WithClock((dispatcher, clock) =>
        {
            var button = CreateButton();
            button.ClickMode = ClickMode.Hover;
            var input = CreateInput(button);
            var clicks = 0;
            button.Click += (_, _) => clicks++;
            input.PointerMoved(Inside);
            input.PointerMoved(Inside);
            counts.Add(clicks);
            clock.Advance(dispatcher, DelayMilliseconds);
            counts.Add(clicks);
            input.PointerMoved(Outside);
            pressed = button.IsPressed;
            clock.Advance(dispatcher, DelayMilliseconds);
            counts.Add(clicks);
            input.Deactivate();
        });

        await Assert.That(counts).IsEquivalentTo([1, ClicksAfterFirstRepeat, ClicksAfterFirstRepeat], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(pressed).IsFalse();
    }

    /// <summary>A replacement pointer press cancels previous capture and cannot leave the old timer running.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementPressOutsideCancelsOriginalRepeatGesture()
    {
        var clicks = 0;
        var pressed = true;
        WithClock((dispatcher, clock) =>
        {
            var button = CreateButton();
            var input = CreateInput(button);
            button.Click += (_, _) => clicks++;
            input.PointerPressed(Inside);
            input.PointerPressed(Outside);
            pressed = button.IsPressed;
            clock.Advance(dispatcher, DelayMilliseconds);
            input.Deactivate();
        });

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(pressed).IsFalse();
    }

    /// <summary>Creates a repeat button with explicit timer settings.</summary>
    /// <returns>The button to route native input to.</returns>
    private static RepeatButton CreateButton() => new() { Delay = DelayMilliseconds, Interval = IntervalMilliseconds };

    /// <summary>Arranges a visual root and connects its native input router.</summary>
    /// <param name="button">The button to attach to the root.</param>
    /// <returns>The root's input dispatcher.</returns>
    private static WindowInputDispatcher CreateInput(RepeatButton button)
    {
        var root = new Grid();
        _ = root.Children.Add(button);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        return new(root);
    }

    /// <summary>Installs a deterministic UI dispatcher only for synchronous input work and restores it before assertions await.</summary>
    /// <param name="action">The native-input scenario.</param>
    private static void WithClock(Action<Dispatcher, ManualClock> action)
    {
        var current = typeof(Dispatcher).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previous = Dispatcher.CurrentDispatcher;
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        current.SetValue(null, dispatcher);
        try
        {
            action(dispatcher, clock);
        }
        finally
        {
            _ = Keyboard.Focus(null);
            dispatcher.InvokeShutdown();
            current.SetValue(null, previous);
        }
    }

    /// <summary>Advances the dispatcher's monotonic clock without waiting for real time.</summary>
    private sealed class ManualClock : TimeProvider
    {
        /// <summary>Stores monotonic elapsed ticks.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances virtual time and executes due UI operations.</summary>
        /// <param name="dispatcher">The owning UI dispatcher.</param>
        /// <param name="milliseconds">The elapsed milliseconds.</param>
        public void Advance(Dispatcher dispatcher, int milliseconds)
        {
            _ticks += TimeSpan.FromMilliseconds(milliseconds).Ticks;
            dispatcher.Pump();
        }
    }
}
