// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies cancellation, hover, focus, and reentrant native pointer dispatch.</summary>
[NotInParallel]
public sealed class PointerLifecycleTests
{
    /// <summary>The test window width.</summary>
    private const double WindowWidth = 200;

    /// <summary>The test window and control height.</summary>
    private const double WindowHeight = 40;

    /// <summary>The width of each column in a two-control test.</summary>
    private const double ColumnWidth = 100;

    /// <summary>The pointer movement used to verify capture ownership.</summary>
    private const double Movement = 20;

    /// <summary>The expected hover actions across two entries.</summary>
    private const int ExpectedHoverClicks = 2;

    /// <summary>The point within the first control.</summary>
    private static readonly Point Inside = new(1, 1);

    /// <summary>A canceled gesture can start a different thumb without an outer press overwriting it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedPressFromCancellationPreservesInnerCapture()
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new());
        root.ColumnDefinitions.Add(new());
        var first = new Thumb();
        var second = new Thumb();
        Grid.SetColumn(second, 1);
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        var secondPoint = new Point(ColumnWidth + Inside.X, Inside.Y);
        var starts = 0;
        var distance = 0D;
        var completed = false;
        first.DragCompleted += (_, e) =>
        {
            if (!e.Canceled)
            {
                return;
            }

            input.PointerPressed(secondPoint);
        };
        second.DragStarted += (_, _) => starts++;
        second.DragDelta += (_, e) => distance += e.HorizontalChange;
        second.DragCompleted += (_, e) => completed = !e.Canceled;
        input.PointerPressed(Inside);
        input.PointerPressed(Inside);
        var firstActive = first.IsDragging;
        var secondActive = second.IsDragging;
        var moved = new Point(secondPoint.X + Movement, secondPoint.Y);
        input.PointerMoved(moved);
        input.PointerReleased(moved);
        var secondReleased = !second.IsDragging;
        input.Deactivate();
        await Assert.That(firstActive).IsFalse();
        await Assert.That(secondActive).IsTrue();
        await Assert.That(starts).IsEqualTo(1);
        await Assert.That(distance).IsEqualTo(Movement);
        await Assert.That(completed).IsTrue();
        await Assert.That(secondReleased).IsTrue();
    }

    /// <summary>Reentrant focus callbacks transfer pointer capture without starting the abandoned outer thumb.</summary>
    /// <param name="lostFocus">Whether the callback runs when the previous thumb loses focus.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FocusCallbackNestedPressStartsOnlyInnerGesture(bool lostFocus)
    {
        _ = Keyboard.Focus(null);
        var root = new Grid();
        root.ColumnDefinitions.Add(new());
        root.ColumnDefinitions.Add(new());
        var first = new Thumb { Focusable = true };
        var second = new Thumb { Focusable = true };
        Grid.SetColumn(second, 1);
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        var secondPoint = new Point(ColumnWidth + Inside.X, Inside.Y);
        var nested = false;
        if (lostFocus)
        {
            _ = second.Focus();
            second.AddHandler(UIElement.LostKeyboardFocusEvent, new RoutedEventHandler((_, _) => StartInner(ref nested, input, secondPoint)));
        }
        else
        {
            first.AddHandler(UIElement.GotKeyboardFocusEvent, new RoutedEventHandler((_, _) => StartInner(ref nested, input, secondPoint)));
        }

        var firstStarts = 0;
        var secondStarts = 0;
        var distance = 0D;
        var completed = false;
        first.DragStarted += (_, _) => firstStarts++;
        second.DragStarted += (_, _) => secondStarts++;
        second.DragDelta += (_, e) => distance += e.HorizontalChange;
        second.DragCompleted += (_, e) => completed = !e.Canceled;
        input.PointerPressed(Inside);
        var firstActive = first.IsDragging;
        var secondActive = second.IsDragging;
        var moved = new Point(secondPoint.X + Movement, secondPoint.Y);
        input.PointerMoved(moved);
        input.PointerReleased(moved);
        var secondReleased = !second.IsDragging;
        input.Deactivate();
        await Assert.That(nested).IsTrue();
        await Assert.That(firstStarts).IsEqualTo(0);
        await Assert.That(secondStarts).IsEqualTo(1);
        await Assert.That(firstActive).IsFalse();
        await Assert.That(secondActive).IsTrue();
        await Assert.That(distance).IsEqualTo(Movement);
        await Assert.That(completed).IsTrue();
        await Assert.That(secondReleased).IsTrue();
    }

    /// <summary>A focus callback invalidating the interaction target prevents its outer drag from starting.</summary>
    /// <param name="detach">Whether the callback removes the target rather than disabling its ancestor.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FocusCallbackInvalidatingTargetSkipsOuterGesture(bool detach)
    {
        _ = Keyboard.Focus(null);
        var root = new Grid();
        var thumb = new Thumb { Focusable = true };
        _ = root.Children.Add(thumb);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        var callbacks = 0;
        var starts = 0;
        thumb.DragStarted += (_, _) => starts++;
        thumb.AddHandler(UIElement.GotKeyboardFocusEvent, new RoutedEventHandler((_, _) =>
        {
            callbacks++;
            if (detach)
            {
                _ = root.Children.Remove(thumb);
            }
            else
            {
                root.IsEnabled = false;
            }
        }));
        input.PointerPressed(Inside);
        var active = thumb.IsDragging;
        input.PointerReleased(Inside);
        input.Deactivate();
        _ = Keyboard.Focus(null);
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(starts).IsEqualTo(0);
        await Assert.That(active).IsFalse();
    }

    /// <summary>A hover click invalidating its target suppresses the outer pointer press.</summary>
    /// <param name="detach">Whether the click removes the button rather than disabling its ancestor.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HoverCallbackInvalidatingTargetSkipsOuterPress(bool detach)
    {
        var root = new Grid();
        var button = new PointerProbeButton { ClickMode = ClickMode.Hover };
        _ = root.Children.Add(button);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        var clicks = 0;
        button.Click += (_, _) =>
        {
            clicks++;
            if (detach)
            {
                _ = root.Children.Remove(button);
            }
            else
            {
                root.IsEnabled = false;
            }
        };
        input.PointerPressed(Inside);
        var presses = button.Presses;
        var pressed = button.IsPressed;
        input.Deactivate();
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(presses).IsEqualTo(0);
        await Assert.That(pressed).IsFalse();
    }

    /// <summary>Native exit clears hover directly and a subsequent entry activates hover again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeExitClearsHoverWithoutSyntheticMotion()
    {
        var root = new Grid();
        var button = new PointerProbeButton { ClickMode = ClickMode.Hover };
        _ = root.Children.Add(button);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        input.PointerMoved(Inside);
        var motionBeforeExit = button.Moves;
        input.PointerExited();
        var motionAfterExit = button.Moves;
        var pressedAfterExit = button.IsPressed;
        var exits = button.Exits;
        input.PointerMoved(Inside);
        var pressedAfterEntry = button.IsPressed;
        input.Deactivate();
        await Assert.That(motionAfterExit).IsEqualTo(motionBeforeExit);
        await Assert.That(pressedAfterExit).IsFalse();
        await Assert.That(exits).IsEqualTo(1);
        await Assert.That(pressedAfterEntry).IsTrue();
        await Assert.That(clicks).IsEqualTo(ExpectedHoverClicks);
    }

    /// <summary>Native exit preserves drag capture until its ordinary release.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeExitPreservesCapturedThumb()
    {
        var root = new Grid();
        var thumb = new Thumb();
        _ = root.Children.Add(thumb);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        var distance = 0D;
        var completed = false;
        thumb.DragDelta += (_, e) => distance += e.HorizontalChange;
        thumb.DragCompleted += (_, e) => completed = !e.Canceled;
        input.PointerPressed(Inside);
        input.PointerExited();
        var activeAfterExit = thumb.IsDragging;
        var outside = new Point(WindowWidth + Movement, Inside.Y);
        input.PointerMoved(outside);
        input.PointerReleased(outside);
        var released = !thumb.IsDragging;
        input.Deactivate();
        await Assert.That(activeAfterExit).IsTrue();
        await Assert.That(distance).IsEqualTo(outside.X - Inside.X);
        await Assert.That(completed).IsTrue();
        await Assert.That(released).IsTrue();
    }

    /// <summary>Deactivation clears this window's keyboard focus after its root becomes disabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledWindowDeactivationClearsKeyboardFocus()
    {
        var root = new Grid();
        var button = new Button();
        _ = root.Children.Add(button);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        _ = button.Focus();
        root.IsEnabled = false;
        input.Deactivate();
        var focused = Keyboard.FocusedElement;
        var buttonFocused = button.IsKeyboardFocused;
        await Assert.That(focused).IsNull();
        await Assert.That(buttonFocused).IsFalse();
    }

    /// <summary>Pointer entry points reject the wrong thread before invoking control hooks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PointerOperationsRejectWrongThread()
    {
        var root = new Grid();
        var thumb = new Thumb();
        _ = root.Children.Add(thumb);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        Action[] operations =
        [
            () => input.PointerPressed(Inside),
            () => input.PointerMoved(Inside),
            () => input.PointerReleased(Inside),
            input.PointerExited,
            input.Deactivate,
        ];
        var failures = new List<Exception>();
        var thread = new Thread(() =>
        {
            foreach (var operation in operations)
            {
                try
                {
                    operation();
                }
                catch (InvalidOperationException error)
                {
                    failures.Add(error);
                }
            }
        });
        thread.Start();
        thread.Join();
        var active = thumb.IsDragging;
        await Assert.That(failures.Count).IsEqualTo(operations.Length);
        await Assert.That(active).IsFalse();
    }

    /// <summary>Invalid coordinates do not replace capture or deliver drag motion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidCoordinatesRejectBeforeChangingCapture()
    {
        var root = new Grid();
        var thumb = new Thumb();
        _ = root.Children.Add(thumb);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        var notifications = 0;
        thumb.DragDelta += (_, _) => notifications++;
        input.PointerPressed(Inside);
        Action[] operations =
        [
            () => input.PointerPressed(new(double.NaN, 0)),
            () => input.PointerMoved(new(0, double.NaN)),
            () => input.PointerReleased(new(double.PositiveInfinity, 0)),
        ];
        var failures = 0;
        foreach (var operation in operations)
        {
            try
            {
                operation();
            }
            catch (InvalidOperationException)
            {
                failures++;
            }
        }

        var active = thumb.IsDragging;
        input.PointerReleased(Inside);
        var released = !thumb.IsDragging;
        input.Deactivate();
        await Assert.That(failures).IsEqualTo(operations.Length);
        await Assert.That(notifications).IsEqualTo(0);
        await Assert.That(active).IsTrue();
        await Assert.That(released).IsTrue();
    }

    /// <summary>Starts one nested press without recursively replacing its capture.</summary>
    /// <param name="nested">Whether the nested press already started.</param>
    /// <param name="input">The owner-thread input dispatcher.</param>
    /// <param name="position">The nested target coordinate.</param>
    private static void StartInner(ref bool nested, WindowInputDispatcher input, Point position)
    {
        if (nested)
        {
            return;
        }

        nested = true;
        input.PointerPressed(position);
    }

    /// <summary>Arranges controls within the test window.</summary>
    /// <param name="root">The visual root.</param>
    private static void Arrange(Grid root)
    {
        root.Measure(new(WindowWidth, WindowHeight));
        root.Arrange(new(0, 0, WindowWidth, WindowHeight));
    }

    /// <summary>Records pointer hooks while retaining the ordinary button behavior.</summary>
    private sealed class PointerProbeButton : Button
    {
        /// <summary>Gets the number of delivered pointer presses.</summary>
        public int Presses { get; private set; }

        /// <summary>Gets the number of delivered pointer moves.</summary>
        public int Moves { get; private set; }

        /// <summary>Gets the number of delivered pointer exits.</summary>
        public int Exits { get; private set; }

        /// <inheritdoc/>
        protected override void OnPointerPressed(Point position)
        {
            Presses++;
            base.OnPointerPressed(position);
        }

        /// <inheritdoc/>
        protected override void OnPointerMoved(Point position)
        {
            Moves++;
            base.OnPointerMoved(position);
        }

        /// <inheritdoc/>
        protected override void OnPointerExited(Point position)
        {
            Exits++;
            base.OnPointerExited(position);
        }
    }
}
