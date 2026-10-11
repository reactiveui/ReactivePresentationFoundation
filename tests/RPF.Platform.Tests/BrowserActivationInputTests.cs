// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Verifies native forwarding and cancellation of managed overlay gestures.</summary>
[NotInParallel]
public sealed class BrowserActivationInputTests
{
    /// <summary>The arranged viewport dimension.</summary>
    private const double ViewSize = 100;

    /// <summary>The side-by-side browser overlay count.</summary>
    private const int PaneCount = 2;

    /// <summary>The interior pointer coordinate.</summary>
    private const float PointerPosition = 20;

    /// <summary>The native button press kind.</summary>
    private const int PressKind = 4;

    /// <summary>The native button release kind.</summary>
    private const int ReleaseKind = 5;

    /// <summary>The native forwarding path activates a button exactly once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeForwardingActivatesButtonOnce()
    {
        var command = new CountingCommand();
        var button = new Button { Command = command };
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        var window = new Window { Content = button, Visibility = Visibility.Visible };
        window.Measure(new(ViewSize, ViewSize));
        window.Arrange(new(0, 0, ViewSize, ViewSize));
        using var scope = new NativeHostButtonDispatchTests.ManagedHostScope(new(window, InertWindowBackend.Instance), true);
        NativeHostButtonDispatchTests.SendManagedPointer(scope.Host, new() { Kind = PressKind, X = PointerPosition, Y = PointerPosition, Button = 1 });
        NativeHostButtonDispatchTests.SendManagedPointer(scope.Host, new() { Kind = ReleaseKind, X = PointerPosition, Y = PointerPosition, Button = 1 });
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(command.Executions).IsEqualTo(1);
    }

    /// <summary>Deactivation cancels a pressed button without activating it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeactivationCancelsButton()
    {
        var button = new Button();
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        var dispatcher = new WindowInputDispatcher(Arrange(button));
        dispatcher.PointerPressed(new(PointerPosition, PointerPosition));
        dispatcher.Deactivate();
        dispatcher.PointerReleased(new(PointerPosition, PointerPosition));
        await Assert.That(clicks).IsEqualTo(0);
        await Assert.That(button.IsPressed).IsFalse();
    }

    /// <summary>Nonfocusable drag handles receive capture and canceled completion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonfocusableThumbReceivesCanceledDrag()
    {
        var thumb = new System.Windows.Controls.Primitives.Thumb();
        var canceled = false;
        thumb.DragCompleted += (_, args) => canceled = args.Canceled;
        var dispatcher = new WindowInputDispatcher(Arrange(thumb));
        dispatcher.PointerPressed(new(PointerPosition, PointerPosition));
        var dragging = thumb.IsDragging;
        dispatcher.Deactivate();
        await Assert.That(dragging).IsTrue();
        await Assert.That(canceled).IsTrue();
        await Assert.That(thumb.IsDragging).IsFalse();
    }

    /// <summary>Hover buttons activate on each entry and reset when leaving.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HoverButtonReactivatesAfterExit()
    {
        var button = new Button { ClickMode = ClickMode.Hover };
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        var dispatcher = new WindowInputDispatcher(Arrange(button));
        dispatcher.PointerMoved(new(PointerPosition, PointerPosition));
        dispatcher.PointerMoved(new(ViewSize + PointerPosition, PointerPosition));
        dispatcher.PointerMoved(new(PointerPosition, PointerPosition));
        dispatcher.Deactivate();
        const int ExpectedHoverActivations = 2;
        await Assert.That(clicks).IsEqualTo(ExpectedHoverActivations);
        await Assert.That(button.IsPressed).IsFalse();
    }

    /// <summary>A press callback can deactivate capture before the press returns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressCallbackCanDeactivate()
    {
        var thumb = new System.Windows.Controls.Primitives.Thumb();
        var dispatcher = new WindowInputDispatcher(Arrange(thumb));
        thumb.DragStarted += (_, _) => dispatcher.Deactivate();
        dispatcher.PointerPressed(new(PointerPosition, PointerPosition));
        dispatcher.PointerReleased(new(PointerPosition, PointerPosition));
        await Assert.That(thumb.IsDragging).IsFalse();
    }

    /// <summary>Detached capture is canceled before any later release can activate it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressCallbackCanDetach()
    {
        var button = new Button { ClickMode = ClickMode.Press };
        var root = Arrange(button);
        var clicks = 0;
        button.Click += (_, _) =>
        {
            clicks++;
            root.Children.Remove(button);
        };
        var dispatcher = new WindowInputDispatcher(root);
        dispatcher.PointerPressed(new(PointerPosition, PointerPosition));
        dispatcher.PointerReleased(new(PointerPosition, PointerPosition));
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(button.IsPressed).IsFalse();
    }

    /// <summary>Throwing press callbacks clear capture and button activation state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingPressCallbackCancelsCapture()
    {
        var button = new Button { ClickMode = ClickMode.Press };
        button.Click += static (_, _) => throw new InvalidOperationException("Press callback failed.");
        var dispatcher = new WindowInputDispatcher(Arrange(button));
        var failed = false;
        try
        {
            dispatcher.PointerPressed(new(PointerPosition, PointerPosition));
        }
        catch (InvalidOperationException exception) when (exception.Message == "Press callback failed.")
        {
            failed = true;
        }

        dispatcher.PointerReleased(new(PointerPosition, PointerPosition));
        await Assert.That(failed).IsTrue();
        await Assert.That(button.IsPressed).IsFalse();
    }

    /// <summary>Old press cleanup preserves capture created by a reentrant press callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantPressKeepsNewCapture()
    {
        var first = new Button { ClickMode = ClickMode.Press };
        var second = new Button();
        var root = new Grid();
        root.ColumnDefinitions.Add(new() { Width = new(ViewSize) });
        root.ColumnDefinitions.Add(new() { Width = new(ViewSize) });
        Grid.SetColumn(second, 1);
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        root.Measure(new(ViewSize * PaneCount, ViewSize));
        root.Arrange(new(0, 0, ViewSize * PaneCount, ViewSize));
        var dispatcher = new WindowInputDispatcher(root);
        var clicks = 0;
        first.Click += (_, _) => dispatcher.PointerPressed(new(ViewSize + PointerPosition, PointerPosition));
        second.Click += (_, _) => clicks++;
        dispatcher.PointerPressed(new(PointerPosition, PointerPosition));
        dispatcher.PointerReleased(new(ViewSize + PointerPosition, PointerPosition));
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(first.IsPressed).IsFalse();
        await Assert.That(second.IsPressed).IsFalse();
    }

    /// <summary>Arranges an overlay in a deterministic visual root.</summary>
    /// <param name="element">The overlay.</param>
    /// <returns>The visual root.</returns>
    private static Grid Arrange(UIElement element)
    {
        var root = new Grid();
        _ = root.Children.Add(element);
        root.Measure(new(ViewSize, ViewSize));
        root.Arrange(new(0, 0, ViewSize, ViewSize));
        return root;
    }

    /// <summary>Counts command activation through the native forwarding path.</summary>
    private sealed class CountingCommand : ICommand
    {
        /// <inheritdoc/>
        public event EventHandler? CanExecuteChanged { add { } remove { } }

        /// <summary>Gets the number of command executions.</summary>
        public int Executions { get; private set; }

        /// <inheritdoc/>
        public bool CanExecute(object? parameter) => true;

        /// <inheritdoc/>
        public void Execute(object? parameter) => Executions++;
    }
}
