// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the preview, right-button, capture, hover and focus-within events and state of input elements.</summary>
[NotInParallel]
public sealed class InputEventParityTests
{
    /// <summary>The viewport used to lay out a focusable child.</summary>
    private const double ViewportSize = 200;

    /// <summary>The number of routed events a right button press raises on one element.</summary>
    private const int RightButtonEventCount = 2;

    /// <summary>The element-local position used by every pointer move.</summary>
    private static readonly Point MovePosition = new(1, 1);

    /// <summary>Preview keyboard events tunnel from the root of the route to the target.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PreviewKeyDownTunnelsFromTheRootToTheTarget()
    {
        var parent = new Border();
        var child = new Border();
        parent.Child = child;
        var order = new List<string>();
        parent.PreviewKeyDown += (_, _) => order.Add("parent");
        child.PreviewKeyDown += (_, _) => order.Add("child");
        child.KeyDown += (_, _) => order.Add("bubble");

        child.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.PreviewKeyDownEvent });

        await Assert.That(string.Join(",", order)).IsEqualTo("parent,child");
    }

    /// <summary>The preview key hook runs for the preview route only, before the bubbling key hook would run.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PreviewKeyHookRunsForThePreviewRouteOnly()
    {
        var element = new HookBorder();

        element.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.PreviewKeyDownEvent });

        await Assert.That(string.Join(",", element.Calls)).IsEqualTo("preview key down");
    }

    /// <summary>Preview text input tunnels before the committed text reaches the target.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PreviewTextInputTunnelsBeforeTextInput()
    {
        var parent = new Border();
        var child = new Border();
        parent.Child = child;
        var order = new List<string>();
        parent.PreviewTextInput += (_, _) => order.Add("parent preview");
        child.TextInput += (_, _) => order.Add("text");

        child.RaiseEvent(new TextCompositionEventArgs("a") { RoutedEvent = UIElement.PreviewTextInputEvent });
        child.RaiseEvent(new TextCompositionEventArgs("a") { RoutedEvent = UIElement.TextInputEvent });

        await Assert.That(string.Join(",", order)).IsEqualTo("parent preview,text");
    }

    /// <summary>The right button raises its own preview and bubbling routed events.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RightButtonRaisesItsOwnRoutedEvents()
    {
        var element = new Border();
        var routed = new List<RoutedEvent>();
        element.PreviewMouseRightButtonDown += (_, e) => routed.Add(e.RoutedEvent);
        element.MouseRightButtonDown += (_, e) => routed.Add(e.RoutedEvent);

        element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Right) { RoutedEvent = UIElement.PreviewMouseRightButtonDownEvent });
        element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Right) { RoutedEvent = UIElement.MouseRightButtonDownEvent });

        await Assert.That(routed.Count).IsEqualTo(RightButtonEventCount);
        await Assert.That(routed[0]).IsSameReferenceAs(UIElement.PreviewMouseRightButtonDownEvent);
        await Assert.That(routed[1]).IsSameReferenceAs(UIElement.MouseRightButtonDownEvent);
    }

    /// <summary>Pointer over state is true for the element under the pointer and its ancestors, and clears when the pointer leaves.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task IsMouseOverFollowsThePointerAlongTheVisualChain()
    {
        var parent = new Border();
        var child = new Border();
        var other = new Border();
        parent.Child = child;

        child.DispatchPointerMoved(MovePosition);

        await Assert.That(parent.IsMouseOver).IsTrue();
        await Assert.That(child.IsMouseOver).IsTrue();
        await Assert.That(child.IsMouseDirectlyOver).IsTrue();
        await Assert.That(parent.IsMouseDirectlyOver).IsFalse();

        other.DispatchPointerMoved(MovePosition);

        await Assert.That(parent.IsMouseOver).IsFalse();
        await Assert.That(child.IsMouseOver).IsFalse();
        await Assert.That(child.IsMouseDirectlyOver).IsFalse();
    }

    /// <summary>Capturing the mouse sets the captured state on the element and the capture-within state on its ancestors.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task CaptureMouseSetsCaptureStateOnTheVisualChain()
    {
        var parent = new Border();
        var child = new Border();
        parent.Child = child;

        try
        {
            await Assert.That(child.CaptureMouse()).IsTrue();

            await Assert.That(child.IsMouseCaptured).IsTrue();
            await Assert.That(parent.IsMouseCaptureWithin).IsTrue();
            await Assert.That(parent.IsMouseCaptured).IsFalse();
        }
        finally
        {
            child.ReleaseMouseCapture();
        }

        await Assert.That(child.IsMouseCaptured).IsFalse();
        await Assert.That(parent.IsMouseCaptureWithin).IsFalse();
    }

    /// <summary>Gaining and losing the mouse capture raises the capture events on the captured element.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GotAndLostMouseCaptureAreRaisedOnTheCapturedElement()
    {
        var element = new Border();
        var order = new List<string>();
        element.GotMouseCapture += (_, _) => order.Add("got");
        element.LostMouseCapture += (_, _) => order.Add("lost");

        try
        {
            _ = element.CaptureMouse();
        }
        finally
        {
            element.ReleaseMouseCapture();
        }

        await Assert.That(string.Join(",", order)).IsEqualTo("got,lost");
    }

    /// <summary>Keyboard focus within is true for the focused element's ancestors and clears when focus is removed.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task IsKeyboardFocusWithinFollowsTheFocusedDescendant()
    {
        var panel = new StackPanel();
        var target = new Button();
        _ = panel.Children.Add(target);
        panel.Measure(new(ViewportSize, ViewportSize));
        panel.Arrange(new(0, 0, ViewportSize, ViewportSize));

        try
        {
            await Assert.That(target.Focus()).IsTrue();

            await Assert.That(panel.IsKeyboardFocusWithin).IsTrue();
            await Assert.That(target.IsKeyboardFocusWithin).IsTrue();
        }
        finally
        {
            _ = Keyboard.Focus(null!);
        }

        await Assert.That(panel.IsKeyboardFocusWithin).IsFalse();
    }

    /// <summary>Content elements capture and release the mouse through the same state as visual elements.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ContentElementCapturesAndReleasesTheMouse()
    {
        var content = new ContentElement();

        try
        {
            await Assert.That(content.CaptureMouse()).IsTrue();
            await Assert.That(content.IsMouseCaptured).IsTrue();
        }
        finally
        {
            content.ReleaseMouseCapture();
        }

        await Assert.That(content.IsMouseCaptured).IsFalse();
    }

    /// <summary>The input contract exposes the keyboard, mouse and capture members that WPF's input interface defines.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task InputInterfaceExposesTheKeyboardMouseAndCaptureMembers()
    {
        await Assert.That(typeof(IInputElement).GetEvent("PreviewKeyDown")).IsNotNull();
        await Assert.That(typeof(IInputElement).GetEvent("PreviewTextInput")).IsNotNull();
        await Assert.That(typeof(IInputElement).GetEvent("GotKeyboardFocus")).IsNotNull();
        await Assert.That(typeof(IInputElement).GetEvent("PreviewMouseRightButtonUp")).IsNotNull();
        await Assert.That(typeof(IInputElement).GetEvent("LostMouseCapture")).IsNotNull();
        await Assert.That(typeof(IInputElement).GetProperty("IsMouseOver")).IsNotNull();
        await Assert.That(typeof(IInputElement).GetProperty("IsKeyboardFocusWithin")).IsNotNull();
        await Assert.That(typeof(IInputElement).GetMethod("CaptureMouse")).IsNotNull();
        await Assert.That(typeof(IInputElement).GetMethod("ReleaseMouseCapture")).IsNotNull();
    }

    /// <summary>The drag routed events are owned by the element as well as by the drag-drop type.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DragRoutedEventsAreSharedWithTheElementOwner()
    {
        await Assert.That(UIElement.DragEnterEvent).IsSameReferenceAs(DragDrop.DragEnterEvent);
        await Assert.That(UIElement.PreviewQueryContinueDragEvent).IsSameReferenceAs(DragDrop.PreviewQueryContinueDragEvent);
        await Assert.That(typeof(UIElement).GetEvent("PreviewDragEnter")).IsNotNull();
    }

    /// <summary>An element that records the hooks it receives.</summary>
    private sealed class HookBorder : Border
    {
        /// <summary>Gets the hooks that ran, in order.</summary>
        public List<string> Calls { get; } = new();

        /// <inheritdoc />
        protected override void OnPreviewKeyDown(KeyEventArgs e) => Calls.Add("preview key down");

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e) => Calls.Add("key down");
    }
}
