// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace RPF.Platform.Tests;

/// <summary>Verifies managed native-host packet dispatch with scoped synthetic activation and no OS input provenance.</summary>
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
    private static readonly Action<PlatformWpfWindow, NativePointerEvent> DispatchPointer = typeof(PlatformWpfWindow)
        .GetMethod(nameof(DispatchPointer), BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Action<PlatformWpfWindow, NativePointerEvent>>();

    /// <summary>Caches reflection used only while preparing a test host's deactivation path.</summary>
    private static readonly FieldInfo InputField = typeof(PlatformWpfWindow).GetField("_input", BindingFlags.Instance | BindingFlags.NonPublic)!;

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

    /// <summary>A genuinely closed unshown host ignores pointer activation and captured movement packets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosedNativeHostIgnoresPointerPackets()
    {
        var clicks = 0;
        var pressed = true;
        var focused = true;
        WithClock((_, _) =>
        {
            var button = new Button { ClickMode = ClickMode.Press };
            var (host, _) = CreateHost(button, false);
            using (host)
            {
                button.Click += (_, _) => clicks++;
                Send(host, PressKind, 1);
                Send(host, MoveKind, OutsideCoordinate);
                Send(host, ReleaseKind, 1);
                pressed = button.IsPressed;
                focused = button.IsKeyboardFocused;
            }
        });

        await Assert.That(clicks).IsEqualTo(0);
        await Assert.That(pressed).IsFalse();
        await Assert.That(focused).IsFalse();
    }

    /// <summary>Delivers a packet through the production host's managed input entry.</summary>
    /// <param name="host">The scoped synthetic host.</param>
    /// <param name="input">The ordered pointer packet.</param>
    internal static void SendManagedPointer(PlatformWpfWindow host, NativePointerEvent input) => DispatchPointer(host, input);

    /// <summary>Arranges a real Window and scopes a synthetic managed host lifetime without allocating a native surface.</summary>
    /// <param name="content">The input control to attach.</param>
    /// <param name="activate">Whether to satisfy the managed entry point's active-host gate.</param>
    /// <returns>The scoped unshown host and its actual native input dispatcher.</returns>
    private static (ManagedHostScope Host, WindowInputDispatcher Input) CreateHost(UIElement content, bool activate = true)
    {
        var window = new Window { Width = Extent, Height = Extent, Content = content, Visibility = Visibility.Visible };
        window.Measure(new(Extent, Extent));
        window.Arrange(new(0, 0, Extent, Extent));
        var host = new PlatformWpfWindow(window, InertWindowBackend.Instance);
        var input = (WindowInputDispatcher)InputField.GetValue(host)!;
        return (new(host, activate), input);
    }

    /// <summary>Delivers an ordered left-button packet through the cached typed host delegate.</summary>
    /// <param name="host">The scoped synthetic managed host.</param>
    /// <param name="kind">The pointer transition kind.</param>
    /// <param name="coordinate">The root-local X and Y coordinates.</param>
    private static void Send(ManagedHostScope host, int kind, float coordinate) =>
        DispatchPointer(host.Host, new() { Kind = kind, X = coordinate, Y = coordinate, Button = 1 });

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

    /// <summary>Scopes synthetic activation to managed packet tests and clears its opaque handle before every host disposal.</summary>
    /// <remarks>No Show, Pump, rendering or native methods may run while the sentinel handle is installed.</remarks>
    internal sealed class ManagedHostScope : IDisposable
    {
        /// <summary>The opaque nonzero token satisfying CanPump without representing any OS window.</summary>
        private const ulong SyntheticHandle = ulong.MaxValue;

        /// <summary>Caches reflection used only to set and clear synthetic handle state during setup and cleanup.</summary>
        private static readonly FieldInfo HandleField = typeof(PlatformWpfWindow).GetField("_handle", BindingFlags.Instance | BindingFlags.NonPublic)!;

        /// <summary>Caches the IsOpen setter used only to initialize the synthetic managed lifecycle.</summary>
        private static readonly PropertyInfo OpenProperty = typeof(PlatformWpfWindow).GetProperty(nameof(PlatformWpfWindow.IsOpen))!;

        /// <summary>Stores whether the managed lifetime has already been disposed.</summary>
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="ManagedHostScope"/> class.</summary>
        /// <param name="host">The real host that has never allocated a native window.</param>
        /// <param name="activate">Whether to install synthetic active state for managed packet dispatch.</param>
        internal ManagedHostScope(PlatformWpfWindow host, bool activate)
        {
            Host = host;
            try
            {
                if (activate)
                {
                    HandleField.SetValue(host, SyntheticHandle);
                    OpenProperty.SetValue(host, true);
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        /// <summary>Gets the real host used exclusively by the typed managed pointer delegate.</summary>
        internal PlatformWpfWindow Host { get; }

        /// <summary>Clears the synthetic handle before host cancellation so no fake handle can reach a native Close call.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            HandleField.SetValue(Host, 0UL);
            _disposed = true;
            Host.Dispose();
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
