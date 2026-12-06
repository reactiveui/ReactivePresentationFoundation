// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using RPF.Presentation;
using RPF.Presentation.Tests;
using static RPF.Presentation.Tests.HwndHostFixtures;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies the activation states, the placement, the keys and the disposal of an <see cref="ActiveXHost"/> against a fake control.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<WindowsStaTestExecutor>]
public sealed class ActiveXHostTests
{
    /// <summary>The window handle of the parent.</summary>
    private const nint ParentWindow = 0x800;

    /// <summary>The window handle of the control.</summary>
    private const nint ControlWindow = 0x700;

    /// <summary>The verb that activates in place.</summary>
    private const int InPlaceVerb = -5;

    /// <summary>The verb that gives the user interface to the control.</summary>
    private const int UIVerb = -4;

    /// <summary>The width of the host in the window.</summary>
    private const double HostWidth = 50;

    /// <summary>The height of the host in the window.</summary>
    private const double HostHeight = 30;

    /// <summary>The offset of the host in its canvas.</summary>
    private const double HostOffset = 10;

    /// <summary>The size of the canvas.</summary>
    private const double CanvasSize = 200;

    /// <summary>The size of the window.</summary>
    private const double WindowSize = 300;

    /// <summary>The extent that the host asks for when it has no limit.</summary>
    private const double DefaultExtent = 150;

    /// <summary>The finite width of the measure test.</summary>
    private const double FiniteWidth = 40;

    /// <summary>The finite height of the measure test.</summary>
    private const double FiniteHeight = 30;

    /// <summary>The message WM_KEYDOWN.</summary>
    private const int KeyDown = 0x100;

    /// <summary>The key code of the letter A.</summary>
    private const int KeyA = 0x41;

    /// <summary>The left edge of the placement test, with a fraction.</summary>
    private const double PlacedLeft = 10.9;

    /// <summary>The top edge of the placement test, with a fraction.</summary>
    private const double PlacedTop = 20.9;

    /// <summary>The width of the placement test, with a fraction.</summary>
    private const double PlacedWidth = 100.6;

    /// <summary>The height of the placement test, with a fraction.</summary>
    private const double PlacedHeight = 50.6;

    /// <summary>The expected right edge of the placement test.</summary>
    private const int PlacedRight = 111;

    /// <summary>The expected bottom edge of the placement test.</summary>
    private const int PlacedBottom = 71;

    /// <summary>The expected left edge of the placement test.</summary>
    private const int ExpectedLeft = 10;

    /// <summary>The expected top edge of the placement test.</summary>
    private const int ExpectedTop = 20;

    /// <summary>The name of the call that starts the events of the control.</summary>
    private const string StartEventsCall = "StartEvents";

    /// <summary>The number of times that a repeated scenario happens.</summary>
    private const int CreatedTwice = 2;

    /// <summary>The first edge of the position that the owner sets.</summary>
    private const int Edge1 = 1;

    /// <summary>The second edge of the position that the owner sets.</summary>
    private const int Edge2 = 2;

    /// <summary>The third edge of the position that the owner sets.</summary>
    private const int Edge3 = 3;

    /// <summary>The fourth edge of the position that the owner sets.</summary>
    private const int Edge4 = 4;

    /// <summary>The class of the hosted control.</summary>
    private static readonly Guid TestClass = new("12345678-1234-1234-1234-123456789abc");

    /// <summary>Moving up to in-place activation creates the control, runs it and activates it, reporting each step.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TransitionUpPassesThroughEveryState()
    {
        using FakeActiveXProvider provider = new();
        using var scope = new ActiveXProviderScope(provider);
        var host = new TestActiveXHost(TestClass);
        host.TransitionUpTo(ActiveXHostState.InPlaceActive);
        await Assert.That(host.ActiveXState).IsEqualTo(ActiveXHostState.InPlaceActive);
        await Assert.That(provider.LastClass).IsEqualTo(TestClass);
        await Assert.That(provider.Control.Calls).IsEquivalentTo(["Run", StartEventsCall, $"DoVerb:{InPlaceVerb}"]);
        await Assert.That(host.Changes).IsEquivalentTo(Steps(ActiveXHostState.None, ActiveXHostState.Loaded, ActiveXHostState.Running, ActiveXHostState.InPlaceActive));
        await Assert.That(host.Attached).IsEqualTo(1);
        host.Dispose();
    }

    /// <summary>A control that asks for its site first gets it before it runs.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheSiteIsSetFirstWhenTheControlAsksForIt()
    {
        using FakeActiveXProvider provider = new();
        provider.Control.NeedsClientSiteFirst = true;
        using var scope = new ActiveXProviderScope(provider);
        var host = new TestActiveXHost(TestClass);
        host.TransitionUpTo(ActiveXHostState.Running);
        await Assert.That(provider.Control.Calls).IsEquivalentTo(["SetClientSite:True", "Run", StartEventsCall]);
        host.Dispose();
    }

    /// <summary>Moving to the user interface state asks the control to activate it, and moving back down releases everything in the reverse order.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TransitionDownUndoesEveryStep()
    {
        using FakeActiveXProvider provider = new();
        using var scope = new ActiveXProviderScope(provider);
        var host = new TestActiveXHost(TestClass);
        host.TransitionUpTo(ActiveXHostState.UIActive);
        provider.Control.Calls.Clear();
        host.Changes.Clear();
        host.TransitionDownTo(ActiveXHostState.None);
        await Assert.That(host.ActiveXState).IsEqualTo(ActiveXHostState.None);
        await Assert.That(provider.Control.Calls).IsEquivalentTo(["UIDeactivate", "InPlaceDeactivate", "StopEvents", "SetClientSite:False", "Dispose"]);
        await Assert.That(host.Changes).IsEquivalentTo(Steps(ActiveXHostState.UIActive, ActiveXHostState.InPlaceActive, ActiveXHostState.Running, ActiveXHostState.Loaded, ActiveXHostState.None));
        await Assert.That(host.Detached).IsEqualTo(1);
        await Assert.That(host.ActiveXControl).IsNull();
        host.TransitionUpTo(ActiveXHostState.Loaded);
        await Assert.That(provider.CreateCount).IsEqualTo(CreatedTwice);
        host.Dispose();
    }

    /// <summary>The verb of the user interface goes to the control after the in-place verb.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task UserInterfaceActivationUsesTheUiVerb()
    {
        using FakeActiveXProvider provider = new();
        using var scope = new ActiveXProviderScope(provider);
        var host = new TestActiveXHost(TestClass);
        host.TransitionUpTo(ActiveXHostState.UIActive);
        await Assert.That(provider.Control.Calls).IsEquivalentTo(["Run", StartEventsCall, $"DoVerb:{InPlaceVerb}", $"DoVerb:{UIVerb}"]);
        await Assert.That(host.ActiveXState).IsEqualTo(ActiveXHostState.UIActive);
        host.Dispose();
    }

    /// <summary>A transition that is asked for during a transition does nothing.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ATransitionDuringATransitionIsIgnored()
    {
        using FakeActiveXProvider provider = new();
        using var scope = new ActiveXProviderScope(provider);
        var host = new TestActiveXHost(TestClass);
        host.Observer = () => host.TransitionDownTo(ActiveXHostState.None);
        host.TransitionUpTo(ActiveXHostState.Running);
        await Assert.That(host.ActiveXState).IsEqualTo(ActiveXHostState.Running);
        await Assert.That(host.Changes).IsEquivalentTo(Steps(ActiveXHostState.None, ActiveXHostState.Loaded, ActiveXHostState.Running));
        host.Observer = null;
        host.Dispose();
    }

    /// <summary>Without a provider, hosting a control throws with the message that ActiveX controls exist only on Windows.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task WithoutAProviderTheHostRequiresWindows()
    {
        using var scope = new ActiveXProviderScope(null);
        var host = new TestActiveXHost(TestClass);
        var error = await Assert.That(() => host.Build(ParentWindow)).ThrowsExactly<PlatformNotSupportedException>();
        await Assert.That(error!.Message).Contains("only on Windows");
        await Assert.That(host.ActiveXState).IsEqualTo(ActiveXHostState.None);
        host.Dispose();
    }

    /// <summary>Building the window activates the control in place for the parent window, reparents its window and returns it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task BuildingTheWindowReturnsTheWindowOfTheControl()
    {
        using FakeActiveXProvider provider = new();
        provider.Control.Window = ControlWindow;
        using var scope = new ActiveXProviderScope(provider);
        var host = new TestActiveXHost(TestClass);
        var window = host.Build(ParentWindow);
        await Assert.That(window).IsEqualTo(ControlWindow);
        await Assert.That(host.ControlHandle).IsEqualTo(ControlWindow);
        await Assert.That(host.ParentHandle).IsEqualTo(ParentWindow);
        await Assert.That(provider.Control.VerbParent).IsEqualTo(ParentWindow);
        await Assert.That(provider.Control.ReparentedWindow).IsEqualTo(ControlWindow);
        await Assert.That(provider.Control.ReparentedTo).IsEqualTo(ParentWindow);
        await Assert.That(host.ActiveXState).IsEqualTo(ActiveXHostState.InPlaceActive);
        host.Dispose();
    }

    /// <summary>A control that gives no window leaves the handle at zero.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AControlWithoutAWindowReturnsNone()
    {
        using FakeActiveXProvider provider = new();
        provider.Control.WindowResult = -1;
        using var scope = new ActiveXProviderScope(provider);
        var host = new TestActiveXHost(TestClass);
        var window = host.Build(ParentWindow);
        await Assert.That(window).IsEqualTo(IntPtr.Zero);
        await Assert.That(provider.Control.Calls).DoesNotContain("SetWindowParent");
        host.Dispose();
    }

    /// <summary>The owner that the site calls reads and changes the state, the position and the window of the host.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheOwnerExposesTheHostToTheSite()
    {
        using FakeActiveXProvider provider = new();
        using var scope = new ActiveXProviderScope(provider);
        var host = new TestActiveXHost(TestClass);
        _ = host.Build(ParentWindow);
        var owner = provider.Owner!;
        owner.State = ActiveXHostState.UIActive;
        owner.Bounds = new(Edge1, Edge2, Edge3, Edge4);
        owner.AttachWindow(ControlWindow);
        await Assert.That(owner.ParentHandle).IsEqualTo(ParentWindow);
        await Assert.That(host.ActiveXState).IsEqualTo(ActiveXHostState.UIActive);
        await Assert.That(host.ControlBounds).IsEqualTo(new(Edge1, Edge2, Edge3, Edge4));
        await Assert.That(owner.ControlHandle).IsEqualTo(ControlWindow);
        await Assert.That(provider.Control.ReparentedWindow).IsEqualTo(ControlWindow);
        host.Dispose();
    }

    /// <summary>A new bounding box becomes the rectangle of the control, truncated to whole pixels, and the host remembers it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ThePositionBecomesTheObjectRectangle()
    {
        using FakeActiveXProvider provider = new();
        using var scope = new ActiveXProviderScope(provider);
        var host = new TestActiveXHost(TestClass);
        host.Position(new(PlacedLeft, PlacedTop, PlacedWidth, PlacedHeight));
        await Assert.That(provider.Control.Rects).IsEmpty();
        _ = host.Build(ParentWindow);
        host.Position(new(PlacedLeft, PlacedTop, PlacedWidth, PlacedHeight));
        var expected = new ActiveXBounds(ExpectedLeft, ExpectedTop, PlacedRight, PlacedBottom);
        await Assert.That(provider.Control.Rects).IsEquivalentTo([expected]);
        await Assert.That(host.ControlBounds).IsEqualTo(expected);
        await Assert.That(host.BoundRect).IsEqualTo(new(PlacedLeft, PlacedTop, PlacedWidth, PlacedHeight));
        host.Dispose();
    }

    /// <summary>The size of the host is the available size, or 150 units where it is not limited.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task MeasureUsesTheAvailableSizeOrTheDefault()
    {
        var result = await OnUiThread(static () =>
        {
            var host = new TestActiveXHost(TestClass);
            host.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            var unlimited = host.DesiredSize;
            host.Measure(new(FiniteWidth, FiniteHeight));
            var limited = host.DesiredSize;
            host.Dispose();
            return (unlimited, limited);
        });
        await Assert.That(result.unlimited).IsEqualTo(new(DefaultExtent, DefaultExtent));
        await Assert.That(result.limited).IsEqualTo(new(FiniteWidth, FiniteHeight));
    }

    /// <summary>The browser keeps the size of a host without a native window: nothing where nothing is available.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheBrowserKeepsItsMeasure()
    {
        var result = await OnUiThread(static () =>
        {
            var browser = new WebBrowser();
            browser.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            var unlimited = browser.DesiredSize;
            browser.Measure(new(FiniteWidth, FiniteHeight));
            var limited = browser.DesiredSize;
            browser.Dispose();
            return (unlimited, limited);
        });
        await Assert.That(result.unlimited).IsEqualTo(new(0, 0));
        await Assert.That(result.limited).IsEqualTo(new(FiniteWidth, FiniteHeight));
    }

    /// <summary>A key is offered to the active control once, while the control cannot offer it back, and an inactive host does not offer it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task KeysGoToTheActiveControl()
    {
        using FakeActiveXProvider provider = new();
        using var scope = new ActiveXProviderScope(provider);
        var host = new TestActiveXHost(TestClass);
        var sink = (IKeyboardInputSink)host;
        var message = new MSG { hwnd = ControlWindow, message = KeyDown, wParam = KeyA };
        var passive = sink.TranslateAccelerator(ref message, ModifierKeys.None);
        _ = host.Build(ParentWindow);
        provider.Control.AcceleratorHandled = true;
        var nested = false;
        provider.Control.OnAccelerator = () =>
        {
            var inner = new MSG { message = KeyDown };
            nested = sink.TranslateAccelerator(ref inner, ModifierKeys.None);
        };
        var handled = sink.TranslateAccelerator(ref message, ModifierKeys.None);
        provider.Control.AcceleratorHandled = false;
        provider.Control.OnAccelerator = null;
        var ignored = sink.TranslateAccelerator(ref message, ModifierKeys.None);
        await Assert.That(passive).IsFalse();
        await Assert.That(handled).IsTrue();
        await Assert.That(nested).IsFalse();
        await Assert.That(ignored).IsFalse();
        await Assert.That(provider.Control.LastMessage.wParam).IsEqualTo((nint)KeyA);
        await Assert.That(provider.Control.Calls.FindAll(static c => c == "TranslateAccelerator").Count).IsEqualTo(CreatedTwice);
        host.Dispose();
    }

    /// <summary>Disposing moves the control down to passive, releases it and may be repeated.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DisposeReleasesTheControl()
    {
        using FakeActiveXProvider provider = new();
        using var scope = new ActiveXProviderScope(provider);
        var host = new TestActiveXHost(TestClass);
        _ = host.Build(ParentWindow);
        await Assert.That(host.Disposed).IsFalse();
        host.Dispose();
        host.Dispose();
        await Assert.That(host.Disposed).IsTrue();
        await Assert.That(host.ActiveXState).IsEqualTo(ActiveXHostState.None);
        await Assert.That(provider.Control.IsDisposed).IsTrue();
        await Assert.That(provider.Control.Calls.FindAll(static c => c == "Dispose").Count).IsEqualTo(1);
    }

    /// <summary>In a window, the host builds the control for the native parent, the native host attaches its window, layout gives it its rectangle, and focus moves the interface state.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AHostInAWindowActivatesPlacesAndFocusesTheControl()
    {
        using FakeActiveXProvider provider = new();
        provider.Control.Window = ControlWindow;
        using var scope = new ActiveXProviderScope(provider);
        var result = await OnUiThread(factory =>
        {
            var host = new TestActiveXHost(TestClass) { Width = HostWidth, Height = HostHeight };
            Canvas.SetLeft(host, HostOffset);
            Canvas.SetTop(host, HostOffset);
            var other = new Border { Focusable = true, Width = HostOffset, Height = HostOffset };
            var canvas = new Canvas { Width = CanvasSize, Height = CanvasSize, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            _ = canvas.Children.Add(host);
            _ = canvas.Children.Add(other);
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = canvas };
            window.Show();
            window.UpdateLayout();
            var attaches = factory.Hosts[0].Calls.FindAll(static c => c.StartsWith("attach", StringComparison.Ordinal));
            var placed = (provider.Control.Rects.Count > 0 ? provider.Control.Rects[^1] : default, factory.Hosts[0].LastBounds);
            var afterLayout = host.ActiveXState;
            _ = host.Focus();
            var focused = host.ActiveXState;
            _ = other.Focus();
            var unfocused = host.ActiveXState;
            window.Close();
            return (attaches, placed, afterLayout, focused, unfocused, parent: provider.Control.VerbParent);
        });
        await Assert.That(result.attaches).IsEquivalentTo([$"attach:{ControlWindow}:{ChildHost.ParentStep}"]);
        await Assert.That(result.parent).IsEqualTo((nint)ChildHost.ParentStep);
        await Assert.That(result.afterLayout).IsEqualTo(ActiveXHostState.InPlaceActive);
        await Assert.That(result.placed.Item1).IsEqualTo(new((int)HostOffset, (int)HostOffset, (int)(HostOffset + HostWidth), (int)(HostOffset + HostHeight)));
        await Assert.That(result.focused).IsEqualTo(ActiveXHostState.UIActive);
        await Assert.That(result.unfocused).IsEqualTo(ActiveXHostState.InPlaceActive);
    }

    /// <summary>Describes the state changes of a walk through states, as pairs of the old and the new state.</summary>
    /// <param name="states">The states in the order they are visited.</param>
    /// <returns>The pairs that the host reports.</returns>
    private static (int Old, int New)[] Steps(params ActiveXHostState[] states)
    {
        var steps = new (int Old, int New)[states.Length - 1];
        for (var i = 1; i < states.Length; i++)
        {
            steps[i - 1] = ((int)states[i - 1], (int)states[i]);
        }

        return steps;
    }
}
