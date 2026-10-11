// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how the capture modes route mouse moves, buttons and wheel turns, and the events raised for input outside the captured element.</summary>
[NotInParallel]
public sealed class MouseCaptureModeRoutingTests
{
    /// <summary>The name of the element that takes the capture.</summary>
    private const string InsideName = "inside";

    /// <summary>The name of the element inside the capture element.</summary>
    private const string ChildName = "child";

    /// <summary>The name of the element beside the capture element.</summary>
    private const string OutsideName = "outside";

    /// <summary>The wheel delta of a turn.</summary>
    private const int WheelDelta = 120;

    /// <summary>The capture element is the target of the input wherever the pointer is with element capture, and the pointer is over it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementCaptureSendsMovesToTheCaptureElement()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            _ = Mouse.Capture(scene.Inside, CaptureMode.Element);
            scene.Window.DispatchPointerMoved(scene.OverOutside);
            var outsideOver = (Mouse.DirectlyOver, scene.Inside.IsMouseOver, scene.Outside.IsMouseOver);
            scene.Window.DispatchPointerMoved(scene.OverChild);
            var childOver = Mouse.DirectlyOver;
            var log = string.Join(',', scene.Log);
            scene.Release();
            return (outsideOver, childOver, log, scene.Inside, scene.Child);
        });

        await Assert.That(result.outsideOver.DirectlyOver).IsSameReferenceAs(result.Inside);
        await Assert.That(result.outsideOver.Item2).IsTrue();
        await Assert.That(result.outsideOver.Item3).IsFalse();
        await Assert.That(result.childOver).IsSameReferenceAs(result.Inside);
        await Assert.That(result.log).IsEqualTo($"PreviewMouseMove:{InsideName},MouseMove:{InsideName},PreviewMouseMove:{InsideName},MouseMove:{InsideName}");
    }

    /// <summary>With sub tree capture the element under the pointer inside the sub tree receives the input, and the capture element receives it elsewhere.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubTreeCaptureSendsMovesToTheElementUnderThePointerInsideTheSubTree()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            _ = Mouse.Capture(scene.Inside, CaptureMode.SubTree);
            scene.Window.DispatchPointerMoved(scene.OverChild);
            var childOver = Mouse.DirectlyOver;
            var childFlags = (scene.Child.IsMouseOver, scene.Inside.IsMouseOver);
            scene.Window.DispatchPointerMoved(scene.OverOutside);
            var outsideOver = Mouse.DirectlyOver;
            var flagsOutside = (scene.Child.IsMouseOver, scene.Inside.IsMouseOver);
            var log = string.Join(',', scene.Log);
            scene.Release();
            return (childOver, childFlags, outsideOver, flagsOutside, log, scene.Inside, scene.Child);
        });

        await Assert.That(result.childOver).IsSameReferenceAs(result.Child);
        await Assert.That(result.childFlags).IsEqualTo((true, true));
        await Assert.That(result.outsideOver).IsSameReferenceAs(result.Inside);
        await Assert.That(result.flagsOutside).IsEqualTo((false, true));
        await Assert.That(result.log).IsEqualTo($"PreviewMouseMove:{ChildName},MouseMove:{ChildName},PreviewMouseMove:{InsideName},MouseMove:{InsideName}");
    }

    /// <summary>Without capture the element under the pointer receives the input, and releasing the capture returns the pointer to it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoCaptureSendsMovesToTheElementUnderThePointer()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            _ = Mouse.Capture(scene.Inside, CaptureMode.Element);
            scene.Window.DispatchPointerMoved(scene.OverOutside);
            var captured = Mouse.DirectlyOver;
            _ = Mouse.Capture(scene.Inside, CaptureMode.None);
            var released = (Mouse.Captured, Mouse.DirectlyOver);
            scene.Log.Clear();
            scene.Window.DispatchPointerMoved(scene.OverOutside);
            var log = string.Join(',', scene.Log);
            scene.Release();
            return (captured, released, log, scene.Inside, scene.Outside);
        });

        await Assert.That(result.captured).IsSameReferenceAs(result.Inside);
        await Assert.That(result.released.Captured).IsNull();
        await Assert.That(result.released.DirectlyOver).IsSameReferenceAs(result.Outside);
        await Assert.That(result.log).IsEqualTo($"PreviewMouseMove:{OutsideName},MouseMove:{OutsideName}");
    }

    /// <summary>A press and a release outside the captured element raise the outside events on the capture element before the button events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonsOutsideTheCapturedElementRaiseTheOutsideEventsFirst()
    {
        var log = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            _ = Mouse.Capture(scene.Inside, CaptureMode.SubTree);
            scene.Window.DispatchPointerMoved(scene.OverOutside);
            scene.Log.Clear();
            scene.Window.DispatchPointerPressed(scene.OverOutside, MouseButton.Right);
            scene.Window.DispatchPointerReleased(scene.OverOutside, MouseButton.Right);
            var result = string.Join(',', scene.Log);
            scene.Release();
            return result;
        });

        await Assert.That(log).IsEqualTo(
            $"PreviewMouseDownOutsideCapturedElement:{InsideName},PreviewMouseDown:{InsideName},MouseDown:{InsideName}," +
            $"PreviewMouseUpOutsideCapturedElement:{InsideName},PreviewMouseUp:{InsideName},MouseUp:{InsideName}");
    }

    /// <summary>A button inside the captured sub tree goes to the element under the pointer, and raises no outside event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonsInsideTheSubTreeGoToTheElementUnderThePointer()
    {
        var log = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            _ = Mouse.Capture(scene.Inside, CaptureMode.SubTree);
            scene.Window.DispatchPointerMoved(scene.OverChild);
            scene.Log.Clear();
            scene.Window.DispatchPointerPressed(scene.OverChild, MouseButton.Right);
            scene.Window.DispatchPointerReleased(scene.OverChild, MouseButton.Right);
            var result = string.Join(',', scene.Log);
            scene.Release();
            return result;
        });

        await Assert.That(log).IsEqualTo(
            $"PreviewMouseDown:{ChildName},MouseDown:{ChildName},PreviewMouseUp:{ChildName},MouseUp:{ChildName}");
    }

    /// <summary>With element capture a button over a child of the capture element counts as outside, as in WPF, because only the capture element itself is the hit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementCaptureTreatsAChildAsOutside()
    {
        var log = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            _ = Mouse.Capture(scene.Inside, CaptureMode.Element);
            scene.Window.DispatchPointerMoved(scene.OverChild);
            scene.Log.Clear();
            scene.Window.DispatchPointerPressed(scene.OverChild, MouseButton.Right);
            scene.Window.DispatchPointerReleased(scene.OverChild, MouseButton.Right);
            scene.Window.DispatchPointerPressed(scene.OverInside, MouseButton.Right);
            scene.Window.DispatchPointerReleased(scene.OverInside, MouseButton.Right);
            var result = string.Join(',', scene.Log);
            scene.Release();
            return result;
        });

        await Assert.That(log).IsEqualTo(
            $"PreviewMouseDownOutsideCapturedElement:{InsideName},PreviewMouseDown:{InsideName},MouseDown:{InsideName}," +
            $"PreviewMouseUpOutsideCapturedElement:{InsideName},PreviewMouseUp:{InsideName},MouseUp:{InsideName}," +
            $"PreviewMouseDown:{InsideName},MouseDown:{InsideName},PreviewMouseUp:{InsideName},MouseUp:{InsideName}");
    }

    /// <summary>Wheel turns go to the capture element with element capture, and to the element under the pointer inside a captured sub tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WheelFollowsTheCaptureMode()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            _ = Mouse.Capture(scene.Inside, CaptureMode.Element);
            scene.Window.DispatchMouseWheel(scene.OverChild, WheelDelta);
            var element = string.Join(',', scene.Log);
            scene.Log.Clear();
            _ = Mouse.Capture(scene.Inside, CaptureMode.None);
            _ = Mouse.Capture(scene.Inside, CaptureMode.SubTree);
            scene.Window.DispatchMouseWheel(scene.OverChild, WheelDelta);
            var childLog = string.Join(',', scene.Log);
            scene.Log.Clear();
            scene.Window.DispatchMouseWheel(scene.OverOutside, WheelDelta);
            var outsideLog = string.Join(',', scene.Log);
            scene.Release();
            return (element, childLog, outsideLog);
        });

        await Assert.That(result.element).IsEqualTo($"PreviewMouseWheel:{InsideName},MouseWheel:{InsideName}");
        await Assert.That(result.childLog).IsEqualTo($"PreviewMouseWheel:{ChildName},MouseWheel:{ChildName}");
        await Assert.That(result.outsideLog).IsEqualTo($"PreviewMouseWheel:{InsideName},MouseWheel:{InsideName}");
    }

    /// <summary>The capture mode of a capture stays until the owner changes, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturingTheSameElementAgainKeepsItsMode()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            _ = Mouse.Capture(scene.Inside, CaptureMode.SubTree);
            _ = Mouse.Capture(scene.Inside, CaptureMode.Element);
            scene.Window.DispatchPointerMoved(scene.OverChild);
            var over = Mouse.DirectlyOver;
            scene.Release();
            return (over, scene.Child);
        });

        await Assert.That(result.over).IsSameReferenceAs(result.Child);
    }

    /// <summary>A capture mode outside the enumeration is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndefinedCaptureModeIsRejected()
    {
        var thrown = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            try
            {
                _ = Mouse.Capture(scene.Inside, (CaptureMode)WheelDelta);
                return false;
            }
            catch (InvalidEnumArgumentException)
            {
                return true;
            }
            finally
            {
                scene.Release();
            }
        });

        await Assert.That(thrown).IsTrue();
    }

    /// <summary>The capture is released when the captured element becomes invisible, disabled or leaves the tree, once the queued work ran, and the capture element is told.</summary>
    /// <param name="change">The change that makes the capture element ineligible.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("collapse")]
    [Arguments("disable")]
    [Arguments("remove")]
    public async Task CaptureIsReleasedWhenTheOwnerIsNoLongerEligible(string change)
    {
        var result = await PopupTests.OnUiThread(factory =>
        {
            var scene = Scene.Create();
            var lost = 0;
            scene.Inside.LostMouseCapture += (_, _) => lost++;
            _ = Mouse.Capture(scene.Inside, CaptureMode.SubTree);
            var before = (ReferenceEquals(Mouse.Captured, scene.Inside), scene.Window.IsMouseCaptureWithin);
            if (change == "collapse")
            {
                scene.Inside.Visibility = Visibility.Collapsed;
            }
            else if (change == "disable")
            {
                scene.Inside.IsEnabled = false;
            }
            else
            {
                scene.Canvas.Children.Remove(scene.Inside);
            }

            var immediate = Mouse.Captured is not null;
            Pump();
            var after = (Mouse.Captured is null, scene.Inside.IsMouseCaptured, scene.Window.IsMouseCaptureWithin, lost);
            scene.Release();
            return (before, immediate, after);
        });

        await Assert.That(result.before).IsEqualTo((true, true));
        await Assert.That(result.immediate).IsTrue();
        await Assert.That(result.after).IsEqualTo((true, false, false, 1));
    }

    /// <summary>Runs the work the dispatcher has queued at input priority and below.</summary>
    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);

    /// <summary>A window with an element that takes the capture, a child of it and an element beside it, and a log of the mouse events the window sees.</summary>
    private sealed class Scene
    {
        /// <summary>The size of the capture element.</summary>
        private const double InsideSize = 100;

        /// <summary>The margin that places the child inside the capture element.</summary>
        private const double ChildMargin = 30;

        /// <summary>The horizontal position of the element beside the capture element.</summary>
        private const double OutsideLeft = 200;

        /// <summary>The offset of the probe point in an element.</summary>
        private const double ProbeOffset = 5;

        /// <summary>The size of the window.</summary>
        private const double WindowSize = 400;

        /// <summary>Initializes a new instance of the <see cref="Scene"/> class.</summary>
        /// <param name="window">The window.</param>
        private Scene(Window window)
        {
            Window = window;
            Canvas = (Canvas)window.Content;
            Inside = (Border)Canvas.Children[0];
            Child = (Border)Inside.Child;
            Outside = (Border)Canvas.Children[1];
            OverChild = Child.TranslatePoint(new(ProbeOffset, ProbeOffset), window);
            OverInside = Inside.TranslatePoint(new(ProbeOffset, ProbeOffset), window);
            OverOutside = Outside.TranslatePoint(new(ProbeOffset, ProbeOffset), window);
            Observe(Mouse.PreviewMouseMoveEvent);
            Observe(Mouse.MouseMoveEvent);
            Observe(Mouse.PreviewMouseDownEvent);
            Observe(Mouse.MouseDownEvent);
            Observe(Mouse.PreviewMouseUpEvent);
            Observe(Mouse.MouseUpEvent);
            Observe(Mouse.PreviewMouseDownOutsideCapturedElementEvent);
            Observe(Mouse.PreviewMouseUpOutsideCapturedElementEvent);
            Observe(Mouse.PreviewMouseWheelEvent);
            Observe(Mouse.MouseWheelEvent);
        }

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Gets the canvas that holds the elements.</summary>
        public Canvas Canvas { get; }

        /// <summary>Gets the element that takes the capture.</summary>
        public Border Inside { get; }

        /// <summary>Gets the element inside the capture element.</summary>
        public Border Child { get; }

        /// <summary>Gets the element beside the capture element.</summary>
        public Border Outside { get; }

        /// <summary>Gets the point over the child.</summary>
        public Point OverChild { get; }

        /// <summary>Gets the point over the capture element and not over its child.</summary>
        public Point OverInside { get; }

        /// <summary>Gets the point over the element beside the capture element.</summary>
        public Point OverOutside { get; }

        /// <summary>Gets the events the window saw.</summary>
        public List<string> Log { get; } = [];

        /// <summary>Creates a shown window with the elements.</summary>
        /// <returns>The scene.</returns>
        public static Scene Create()
        {
            var child = new Border { Background = Brushes.Blue, Name = ChildName };
            var inside = new Border { Width = InsideSize, Height = InsideSize, Background = Brushes.Red, Name = InsideName, Child = child };
            child.Margin = new(ChildMargin);
            var outside = new Border { Width = InsideSize, Height = InsideSize, Background = Brushes.Green, Name = OutsideName };
            var canvas = new Canvas();
            _ = canvas.Children.Add(inside);
            _ = canvas.Children.Add(outside);
            Canvas.SetLeft(outside, OutsideLeft);
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = canvas };
            window.Show();
            window.UpdateLayout();
            return new(window);
        }

        /// <summary>Releases the capture and the buttons, and closes the window.</summary>
        public void Release()
        {
            _ = Mouse.Capture(null);
            Window.Close();
        }

        /// <summary>Names the element an event was raised on.</summary>
        /// <param name="e">The event data.</param>
        /// <returns>The name of the original source.</returns>
        private static string SourceName(RoutedEventArgs e) => (e.OriginalSource as FrameworkElement)?.Name ?? string.Empty;

        /// <summary>Logs every raise of an event once, as seen at the window.</summary>
        /// <param name="routedEvent">The event.</param>
        private void Observe(RoutedEvent routedEvent) =>
            Window.AddHandler(routedEvent, new RoutedEventHandler((_, e) => Log.Add($"{routedEvent.Name}:{SourceName(e)}")));
    }
}
#endif
