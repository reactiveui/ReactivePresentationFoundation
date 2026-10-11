// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the mouse capture of popups that do not stay open and of menus in menu mode, and that input outside them closes them.</summary>
[NotInParallel]
public sealed class PopupAndMenuCaptureTests
{
    /// <summary>The size of the popup children.</summary>
    private const double ChildSize = 50;

    /// <summary>The size of the placement target of the popups: small enough to leave room for a child beside it on the screen of the test host.</summary>
    private const double TargetSize = 20;

    /// <summary>The offset of a probe point inside an element.</summary>
    private const double Probe = 5;

    /// <summary>The offset of a probe point far outside a popup surface.</summary>
    private const double Far = -500;

    /// <summary>Stores the previous global text measurement provider.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions and clears the focus.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
        _ = Keyboard.Focus(null);
    }

    /// <summary>Releases the capture and restores the previous text measurement provider.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Mouse.Capture(null);
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>A popup that does not stay open captures the mouse for its surface while it is open, and releases the capture when it closes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PopupThatDoesNotStayOpenCapturesItsSurface()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var (owner, popup, _) = CreatePopup(false);
            var surface = owner.OwnedWindows[0];
            var open = (ReferenceEquals(Mouse.Captured, surface), surface.IsMouseCaptured);
            popup.IsOpen = false;
            var closed = Mouse.Captured is null;
            owner.Close();
            return (open, closed);
        });

        await Assert.That(result.open).IsEqualTo((true, true));
        await Assert.That(result.closed).IsTrue();
    }

    /// <summary>A popup that stays open takes no capture, and gains and loses it when StaysOpen changes while it is open.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StaysOpenChangesTheCaptureOfAnOpenPopup()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var (owner, popup, _) = CreatePopup(true);
            var staying = Mouse.Captured is null;
            popup.StaysOpen = false;
            var transient = Mouse.Captured is Window;
            popup.StaysOpen = true;
            var staysAgain = Mouse.Captured is null;
            owner.Close();
            return (staying, transient, staysAgain);
        });

        await Assert.That(result).IsEqualTo((true, true, true));
    }

    /// <summary>A press outside the surface closes the popup, a press on its content does not, and a release outside closes it as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputOutsideTheSurfaceClosesThePopup()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var (owner, popup, child) = CreatePopup(false);
            var surface = owner.OwnedWindows[0];
            var inside = child.TranslatePoint(new(Probe, Probe), surface);
            surface.DispatchPointerMoved(inside);
            surface.DispatchPointerPressed(inside, MouseButton.Right);
            surface.DispatchPointerReleased(inside, MouseButton.Right);
            var stillOpen = popup.IsOpen;
            surface.DispatchPointerPressed(new(Far, Far), MouseButton.Right);
            var afterPress = popup.IsOpen;
            popup.IsOpen = true;
            var surfaceAgain = owner.OwnedWindows[0];
            surfaceAgain.DispatchPointerReleased(new(Far, Far), MouseButton.Right);
            var afterRelease = popup.IsOpen;
            var released = Mouse.Captured is null;
            owner.Close();
            return (stillOpen, afterPress, afterRelease, released);
        });

        await Assert.That(result).IsEqualTo((true, false, false, true));
    }

    /// <summary>A capture that moves out of the popup closes it, and a capture taken by an element inside it, and given back, does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptureMovingOutOfThePopupClosesIt()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var (owner, popup, child) = CreatePopup(false);
            var surface = owner.OwnedWindows[0];
            _ = Mouse.Capture(child, CaptureMode.Element);
            var insideOpen = popup.IsOpen;
            _ = Mouse.Capture(null);
            var recaptured = ReferenceEquals(Mouse.Captured, surface);
            var stillOpen = popup.IsOpen;
            var content = (Border)owner.Content;
            _ = Mouse.Capture(content, CaptureMode.Element);
            var closed = !popup.IsOpen;
            _ = Mouse.Capture(null);
            owner.Close();
            return (insideOpen, recaptured, stillOpen, closed);
        });

        await Assert.That(result).IsEqualTo((true, true, true, true));
    }

    /// <summary>A drag and drop in progress keeps the popup open when the capture leaves it, and the capture is taken back when the operation ends.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DragAndDropInProgressKeepsThePopupOpen()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var (owner, popup, child) = CreatePopup(false);
            var surface = owner.OwnedWindows[0];
            var started = RaiseDragEvent(child, "DragDropStartedEvent");
            var content = (Border)owner.Content;
            _ = Mouse.Capture(content, CaptureMode.Element);
            var duringDrag = popup.IsOpen;
            _ = Mouse.Capture(null);
            var completed = RaiseDragEvent(child, "DragDropCompletedEvent");
            var recaptured = ReferenceEquals(Mouse.Captured, surface);
            _ = Mouse.Capture(content, CaptureMode.Element);
            var closedAfterDrag = !popup.IsOpen;
            _ = Mouse.Capture(null);
            owner.Close();
            return (started, duringDrag, completed, recaptured, closedAfterDrag);
        });

        await Assert.That(result).IsEqualTo((true, true, true, true, true));
    }

    /// <summary>A nested popup takes the capture from the popup it was opened from, gives it back when it closes, and ignores the buttons that are down.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedPopupGivesTheCaptureBack()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var (owner, parent, child) = CreatePopup(false);
            var parentSurface = owner.OwnedWindows[0];
            var nested = new Popup { PlacementTarget = child, Child = new Border { Width = ChildSize, Height = ChildSize, Background = Brushes.Blue }, StaysOpen = false, IsOpen = true };
            var nestedSurface = parentSurface.OwnedWindows[0];
            var nestedCaptured = ReferenceEquals(Mouse.Captured, nestedSurface);
            nested.IsOpen = false;
            var back = (ReferenceEquals(Mouse.Captured, parentSurface), parent.IsOpen);
            owner.Close();
            return (nestedCaptured, back);
        });

        await Assert.That(result.nestedCaptured).IsTrue();
        await Assert.That(result.back).IsEqualTo((true, true));
    }

    /// <summary>A menu takes sub tree capture when it enters menu mode, and releases it when it leaves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuModeCapturesTheMouse()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            _ = scene.Outside.Focus();
            _ = scene.File.Focus();
            var entered = (IsMenuMode(scene.Menu), ReferenceEquals(Mouse.Captured, scene.Menu), scene.Menu.IsMouseCaptured);
            SetMenuMode(scene.Menu, false);
            var left = (IsMenuMode(scene.Menu), Mouse.Captured is null);
            scene.Window.Close();
            return (entered, left);
        });

        await Assert.That(result.entered).IsEqualTo((true, true, true));
        await Assert.That(result.left).IsEqualTo((false, true));
    }

    /// <summary>A press outside the menu leaves menu mode, a press on its item does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressOutsideTheMenuLeavesMenuMode()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            _ = scene.File.Focus();
            var onItem = scene.File.TranslatePoint(new(Probe, Probe), scene.Window);
            scene.Window.DispatchPointerMoved(onItem);
            scene.Window.DispatchPointerPressed(onItem, MouseButton.Right);
            var afterItem = IsMenuMode(scene.Menu);
            scene.Window.DispatchPointerReleased(onItem, MouseButton.Right);
            var outside = scene.Outside.TranslatePoint(new(Probe, Probe), scene.Window);
            scene.Window.DispatchPointerMoved(outside);
            scene.Window.DispatchPointerPressed(outside, MouseButton.Right);
            var afterOutside = (IsMenuMode(scene.Menu), Mouse.Captured is null);
            scene.Window.DispatchPointerReleased(outside, MouseButton.Right);
            scene.Window.Close();
            return (afterItem, afterOutside);
        });

        await Assert.That(result.afterItem).IsTrue();
        await Assert.That(result.afterOutside).IsEqualTo((false, true));
    }

    /// <summary>A capture that moves to an element outside the menu leaves menu mode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptureMovingOutOfTheMenuLeavesMenuMode()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var scene = Scene.Create();
            _ = scene.File.Focus();
            _ = Mouse.Capture(scene.Outside, CaptureMode.Element);
            var left = IsMenuMode(scene.Menu);
            _ = Mouse.Capture(null);
            scene.Window.Close();
            return left;
        });

        await Assert.That(result).IsFalse();
    }

    /// <summary>Reads the internal menu mode flag of a menu.</summary>
    /// <param name="menu">The menu.</param>
    /// <returns>Whether the menu is in menu mode.</returns>
    private static bool IsMenuMode(MenuBase menu) =>
        (bool)typeof(MenuBase).GetProperty(nameof(IsMenuMode), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(menu)!;

    /// <summary>Sets the internal menu mode flag of a menu.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="value">The new value.</param>
    private static void SetMenuMode(MenuBase menu, bool value) =>
        typeof(MenuBase).GetProperty(nameof(IsMenuMode), BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(menu, value);

    /// <summary>Raises one of the internal drag and drop routed events on an element.</summary>
    /// <param name="source">The element.</param>
    /// <param name="name">The name of the static field that holds the event.</param>
    /// <returns>Whether the event was found and raised.</returns>
    private static bool RaiseDragEvent(UIElement source, string name)
    {
        var field = typeof(DragDrop).GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
        if (field?.GetValue(null) is not RoutedEvent routed)
        {
            return false;
        }

        source.RaiseEvent(new(routed, source));
        return true;
    }

    /// <summary>Opens a popup over a window.</summary>
    /// <param name="staysOpen">Whether the popup stays open.</param>
    /// <returns>The owner window, the popup and its child.</returns>
    private static (Window Owner, Popup Popup, Border Child) CreatePopup(bool staysOpen)
    {
        var content = new Border { Background = Brushes.Gray, Width = TargetSize, Height = TargetSize };
        var owner = new Window { Content = content };
        owner.Show();
        var child = new Border { Width = ChildSize, Height = ChildSize, Background = Brushes.Red };
        var popup = new Popup { PlacementTarget = content, Child = child, StaysOpen = staysOpen, IsOpen = true };
        return (owner, popup, child);
    }

    /// <summary>A window with a menu of one header and an element below it.</summary>
    private sealed class Scene
    {
        /// <summary>The size of the menu strip.</summary>
        private const double MenuSize = 100;

        /// <summary>Initializes a new instance of the <see cref="Scene"/> class.</summary>
        /// <param name="window">The window.</param>
        /// <param name="menu">The menu.</param>
        /// <param name="file">The header.</param>
        /// <param name="outside">The element below the menu.</param>
        private Scene(Window window, Menu menu, MenuItem file, Border outside)
        {
            Window = window;
            Menu = menu;
            File = file;
            Outside = outside;
        }

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Gets the menu.</summary>
        public Menu Menu { get; }

        /// <summary>Gets the header.</summary>
        public MenuItem File { get; }

        /// <summary>Gets the element below the menu.</summary>
        public Border Outside { get; }

        /// <summary>Creates a shown window with the menu.</summary>
        /// <returns>The scene.</returns>
        public static Scene Create()
        {
            var menu = new Menu();
            var file = new MenuItem { Header = "File" };
            _ = file.Items.Add(new MenuItem { Header = "Open" });
            _ = menu.Items.Add(file);
            var outside = new Border { Focusable = true, Height = MenuSize, Background = Brushes.Gray };
            var panel = new StackPanel();
            _ = panel.Children.Add(menu);
            _ = panel.Children.Add(outside);
            var window = new Window { Content = panel };
            window.Show();
            window.UpdateLayout();
            Pump();
            return new(window, menu, file, outside);
        }

        /// <summary>Runs the work the dispatcher has queued at input priority and below.</summary>
        private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
    }

    /// <summary>Supplies fixed text dimensions.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
#endif
