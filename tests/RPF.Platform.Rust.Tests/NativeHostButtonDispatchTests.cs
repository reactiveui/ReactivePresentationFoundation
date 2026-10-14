// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies the native host pointer path delegates activation and cancellation to its controls.</summary>
[NotInParallel]
public sealed class NativeHostButtonDispatchTests
{
    /// <summary>The ordered native pointer-press packet kind.</summary>
    private const int PressKind = 4;

    /// <summary>The ordered native pointer-release packet kind.</summary>
    private const int ReleaseKind = 5;

    /// <summary>The ordered native pointer-motion packet kind.</summary>
    private const int MoveKind = 3;

    /// <summary>The arranged test window and control extent.</summary>
    private const float Extent = 40;

    /// <summary>The captured pointer coordinate outside the arranged window.</summary>
    private const float OutsideCoordinate = 50;

    /// <summary>The deterministic initial repeat delay in milliseconds.</summary>
    private const int RepeatDelayMilliseconds = 100;

    /// <summary>The deterministic repeat cadence in milliseconds.</summary>
    private const int RepeatIntervalMilliseconds = 20;

    /// <summary>The expected click count after initial activation and one timed repeat.</summary>
    private const int ClicksAfterFirstRepeat = 2;

    /// <summary>Caches a typed open delegate to the actual host entry point before dispatching any packets.</summary>
    private static readonly Action<RustWpfWindow, NativePointerEvent> DispatchPointer = typeof(RustWpfWindow)
        .GetMethod(nameof(DispatchPointer), BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Action<RustWpfWindow, NativePointerEvent>>();

    /// <summary>Caches reflection used only while preparing a test host's deactivation path.</summary>
    private static readonly FieldInfo InputField = typeof(RustWpfWindow).GetField("_input", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Caches the thread-local dispatcher override used only around synchronous scenarios.</summary>
    private static readonly FieldInfo CurrentDispatcherField = typeof(Dispatcher).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;

    /// <summary>Press and release modes each raise exactly one click through the real private host path.</summary>
    /// <param name="mode">The control-owned activation mode.</param>
    /// <param name="focusable">Whether keyboard focus is allowed on the clicked button.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ClickMode.Release, true)]
    [Arguments(ClickMode.Press, true)]
    [Arguments(ClickMode.Release, false)]
    [Arguments(ClickMode.Press, false)]
    public async Task NativeHostActivatesButtonExactlyOnce(ClickMode mode, bool focusable)
    {
        var clicks = 0;
        var afterPress = -1;
        var pressed = false;
        var released = false;
        var focused = true;
        WithClock((_, _) =>
        {
            var button = new Button
            {
                ClickMode = mode,
                Focusable = focusable,
                Content = new Border { Width = Extent, Height = Extent, Focusable = false },
            };
            var (host, _) = CreateHost(button);
            using (host)
            {
                button.Click += (_, _) => clicks++;
                Send(host, PressKind, 1);
                afterPress = clicks;
                pressed = button.IsPressed;
                focused = button.IsKeyboardFocused;
                Send(host, ReleaseKind, 1);
                released = !button.IsPressed;
            }
        });

        await Assert.That(afterPress).IsEqualTo(mode == ClickMode.Press ? 1 : 0);
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(pressed).IsTrue();
        await Assert.That(released).IsTrue();
        await Assert.That(focused).IsEqualTo(focusable);
    }

    /// <summary>Releasing outside the captured control never adds a release click.</summary>
    /// <param name="mode">The button activation mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ClickMode.Release)]
    [Arguments(ClickMode.Press)]
    public async Task NativeHostReleaseOutsideDoesNotActivate(ClickMode mode)
    {
        var clicks = 0;
        var pressed = true;
        WithClock((_, _) =>
        {
            var button = new Button { ClickMode = mode };
            var (host, _) = CreateHost(button);
            using (host)
            {
                button.Click += (_, _) => clicks++;
                Send(host, PressKind, 1);
                Send(host, MoveKind, OutsideCoordinate);
                Send(host, ReleaseKind, OutsideCoordinate);
                pressed = button.IsPressed;
            }
        });

        await Assert.That(clicks).IsEqualTo(mode == ClickMode.Press ? 1 : 0);
        await Assert.That(pressed).IsFalse();
    }

    /// <summary>Native deactivation cancels a release-mode gesture without synthesizing a click at the origin.</summary>
    /// <param name="disposeHost">Whether host disposal drives the same cancellation path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeDeactivationAndDisposalNeverRaiseReleaseClick(bool disposeHost)
    {
        var clicks = 0;
        var pressed = true;
        var focused = true;
        WithClock((_, _) =>
        {
            var button = new Button { ClickMode = ClickMode.Release };
            var (host, input) = CreateHost(button);
            using (host)
            {
                button.Click += (_, _) => clicks++;
                Send(host, PressKind, 1);
                if (disposeHost)
                {
                    host.Dispose();
                }
                else
                {
                    input.Deactivate();
                    Send(host, ReleaseKind, 1);
                }

                pressed = button.IsPressed;
                focused = button.IsKeyboardFocused;
            }
        });

        await Assert.That(clicks).IsEqualTo(0);
        await Assert.That(pressed).IsFalse();
        await Assert.That(focused).IsFalse();
    }

    /// <summary>A nonfocusable Thumb captures real host input and distinguishes completion from deactivation cancellation.</summary>
    /// <param name="deactivate">Whether to cancel instead of release the drag.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeHostCapturesNonfocusableThumb(bool deactivate)
    {
        var started = 0;
        var completed = 0;
        var moved = false;
        var draggingAfterPress = false;
        var draggingAfterEnd = true;
        var canceled = !deactivate;
        WithClock((_, _) =>
        {
            var thumb = new Thumb { Focusable = false };
            var (host, input) = CreateHost(thumb);
            using (host)
            {
                thumb.DragStarted += (_, _) => started++;
                thumb.DragDelta += (_, args) => moved |= args.HorizontalChange > 0 && args.VerticalChange > 0;
                thumb.DragCompleted += (_, args) =>
                {
                    completed++;
                    canceled = args.Canceled;
                };
                Send(host, PressKind, 1);
                draggingAfterPress = thumb.IsDragging;
                Send(host, MoveKind, OutsideCoordinate);
                if (deactivate)
                {
                    input.Deactivate();
                }
                else
                {
                    Send(host, ReleaseKind, OutsideCoordinate);
                }

                draggingAfterEnd = thumb.IsDragging;
            }
        });

        await Assert.That(started).IsEqualTo(1);
        await Assert.That(completed).IsEqualTo(1);
        await Assert.That(moved).IsTrue();
        await Assert.That(draggingAfterPress).IsTrue();
        await Assert.That(draggingAfterEnd).IsFalse();
        await Assert.That(canceled).IsEqualTo(deactivate);
    }

    /// <summary>Real host press starts repetition, while outside release or deactivation stops its retained timer.</summary>
    /// <param name="deactivate">Whether native deactivation ends the repeating gesture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeHostStopsRepeatingAfterGestureEnds(bool deactivate)
    {
        var counts = new List<int>();
        var pressed = true;
        WithClock((dispatcher, clock) =>
        {
            var button = new RepeatButton { Delay = RepeatDelayMilliseconds, Interval = RepeatIntervalMilliseconds, Focusable = false };
            var (host, input) = CreateHost(button);
            using (host)
            {
                var clicks = 0;
                button.Click += (_, _) => clicks++;
                Send(host, PressKind, 1);
                counts.Add(clicks);
                clock.Advance(dispatcher, RepeatDelayMilliseconds);
                counts.Add(clicks);
                if (deactivate)
                {
                    input.Deactivate();
                }
                else
                {
                    Send(host, ReleaseKind, OutsideCoordinate);
                }

                pressed = button.IsPressed;
                clock.Advance(dispatcher, RepeatDelayMilliseconds);
                counts.Add(clicks);
            }
        });

        await Assert.That(counts).IsEquivalentTo([1, ClicksAfterFirstRepeat, ClicksAfterFirstRepeat], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(pressed).IsFalse();
    }

    /// <summary>Arranges a real Window and constructs its host without opening or allocating a native surface.</summary>
    /// <param name="content">The input control to attach.</param>
    /// <returns>The unshown host and its actual native input dispatcher.</returns>
    private static (RustWpfWindow Host, WindowInputDispatcher Input) CreateHost(UIElement content)
    {
        var window = new Window { Width = Extent, Height = Extent, Content = content };
        window.Measure(new(Extent, Extent));
        window.Arrange(new(0, 0, Extent, Extent));
        var host = new RustWpfWindow(window);
        return (host, (WindowInputDispatcher)InputField.GetValue(host)!);
    }

    /// <summary>Delivers an ordered left-button packet through the cached typed host delegate.</summary>
    /// <param name="host">The real unshown window host.</param>
    /// <param name="kind">The pointer transition kind.</param>
    /// <param name="coordinate">The root-local X and Y coordinates.</param>
    private static void Send(RustWpfWindow host, int kind, float coordinate) =>
        DispatchPointer(host, new() { Kind = kind, X = coordinate, Y = coordinate, Button = 1 });

    /// <summary>Scopes deterministic timer time to synchronous input work and completes cleanup before assertions await.</summary>
    /// <param name="action">The scenario observing native host input.</param>
    private static void WithClock(Action<Dispatcher, ManualClock> action)
    {
        var previous = Dispatcher.CurrentDispatcher;
        var clock = new ManualClock();
        var dispatcher = new Dispatcher(clock);
        CurrentDispatcherField.SetValue(null, dispatcher);
        try
        {
            action(dispatcher, clock);
        }
        finally
        {
            try
            {
                _ = Keyboard.Focus(null);
            }
            finally
            {
                try
                {
                    dispatcher.InvokeShutdown();
                }
                finally
                {
                    CurrentDispatcherField.SetValue(null, previous);
                }
            }
        }
    }

    /// <summary>Provides deterministic monotonic time for native-host repeat cancellation tests.</summary>
    private sealed class ManualClock : TimeProvider
    {
        /// <summary>Stores elapsed monotonic ticks.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances virtual time and executes due dispatcher work.</summary>
        /// <param name="dispatcher">The dispatcher owning the repeating button.</param>
        /// <param name="milliseconds">The elapsed milliseconds.</param>
        internal void Advance(Dispatcher dispatcher, int milliseconds)
        {
            _ticks += TimeSpan.FromMilliseconds(milliseconds).Ticks;
            dispatcher.Pump();
        }
    }
}
