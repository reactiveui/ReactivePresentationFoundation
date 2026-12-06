// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;
using static RPF.Presentation.Tests.UIElement3DSceneFixtures;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that three-dimensional input elements of a viewport are stops of the Tab and arrow key navigation, as in WPF.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class UIElement3DNavigationTests
{
    /// <summary>The number of stops that a walk over three elements and a control behind them visits.</summary>
    private const int FourStops = 4;

    /// <summary>The number of stops that a walk visits.</summary>
    private const int ThreeStops = 3;

    /// <summary>The tab index that puts an element in front of the others.</summary>
    private const int FirstIndex = 0;

    /// <summary>The tab index of an element after the first one.</summary>
    private const int SecondIndex = 1;

    /// <summary>The tab index of an element after the second one.</summary>
    private const int ThirdIndex = 2;

    /// <summary>The side of a button that a surface hosts.</summary>
    private const double HostedSize = 20;

    /// <summary>Clears keyboard focus before a test.</summary>
    [Before(Test)]
    public void BeforeTest() => _ = Keyboard.Focus(null);

    /// <summary>Clears keyboard focus after a test.</summary>
    [After(Test)]
    public void AfterTest() => BeforeTest();

    /// <summary>Tab walks the buttons and the elements of the viewport in tree order and marks the keys handled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabVisitsTheElementsOfAViewportInTreeOrder()
    {
        var first = CreateElement(-1, 0);
        var second = CreateElement(0, 0);
        var third = CreateElement(1, 0);
        var (_, before, _, after) = CreateRow(first, second, third);
        _ = before.Focus();

        var stops = new List<IInputElement?>();
        var handled = true;
        for (var count = 0; count < FourStops; count++)
        {
            handled &= Press(Key.Tab).Handled;
            stops.Add(Keyboard.FocusedElement);
        }

        await Assert.That(stops[0]).IsSameReferenceAs(first);
        await Assert.That(stops[1]).IsSameReferenceAs(second);
        await Assert.That(stops[2]).IsSameReferenceAs(third);
        await Assert.That(stops[3]).IsSameReferenceAs(after);
        await Assert.That(handled).IsTrue();
    }

    /// <summary>Shift+Tab walks the same stops backwards, entering the viewport at its last element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftTabVisitsTheElementsOfAViewportBackwards()
    {
        var first = CreateElement(-1, 0);
        var second = CreateElement(0, 0);
        var third = CreateElement(1, 0);
        var (_, before, _, after) = CreateRow(first, second, third);
        _ = after.Focus();

        var stops = new List<IInputElement?>();
        for (var count = 0; count < FourStops; count++)
        {
            _ = Press(Key.Tab, ModifierKeys.Shift);
            stops.Add(Keyboard.FocusedElement);
        }

        await Assert.That(stops[0]).IsSameReferenceAs(third);
        await Assert.That(stops[1]).IsSameReferenceAs(second);
        await Assert.That(stops[2]).IsSameReferenceAs(first);
        await Assert.That(stops[3]).IsSameReferenceAs(before);
    }

    /// <summary>The attached TabIndex orders the elements of the viewport, ahead of those that keep the default index.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabIndexOrdersTheElementsOfAViewport()
    {
        var first = CreateElement(-1, 0);
        var second = CreateElement(0, 0);
        var third = CreateElement(1, 0);
        KeyboardNavigation.SetTabIndex(third, FirstIndex);
        KeyboardNavigation.SetTabIndex(first, SecondIndex);
        KeyboardNavigation.SetTabIndex(second, ThirdIndex);
        var (_, before, _, _) = CreateRow(first, second, third);
        _ = third.Focus();

        var stops = new List<IInputElement?>();
        for (var count = 0; count < ThreeStops; count++)
        {
            _ = Press(Key.Tab);
            stops.Add(Keyboard.FocusedElement);
        }

        await Assert.That(stops[0]).IsSameReferenceAs(first);
        await Assert.That(stops[1]).IsSameReferenceAs(second);
        await Assert.That(stops[2]).IsSameReferenceAs(before);
    }

    /// <summary>An element that is not a tab stop, cannot take focus, is disabled or is not visible is skipped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementsThatAreNotStopsAreSkipped()
    {
        var first = CreateElement(-1, 0);
        var notStop = CreateElement(0, 0);
        KeyboardNavigation.SetIsTabStop(notStop, false);
        var plain = CreateElement(0, 1, focusable: false);
        var disabled = CreateElement(0, -1);
        disabled.IsEnabled = false;
        var hidden = CreateElement(1, 1);
        hidden.Visibility = Visibility.Hidden;
        var last = CreateElement(1, 0);
        _ = CreateRow(first, notStop, plain, disabled, hidden, last);
        _ = first.Focus();

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(last);
    }

    /// <summary>A container whose TabNavigation is Once is entered at one element and left by the next Tab.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnceContainerOfAViewportIsVisitedOnce()
    {
        var inner = CreateElement(-1, 0);
        var innerSecond = CreateElement(0, 0);
        var container = new ContainerUIElement3D();
        container.Children.Add(inner);
        container.Children.Add(innerSecond);
        KeyboardNavigation.SetTabNavigation(container, KeyboardNavigationMode.Once);
        var (_, before, _, after) = CreateRow(container);
        _ = before.Focus();

        _ = Press(Key.Tab);
        var entered = Keyboard.FocusedElement;
        _ = Press(Key.Tab);

        await Assert.That(entered).IsSameReferenceAs(inner);
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(after);
        await Assert.That(innerSecond.IsKeyboardFocused).IsFalse();
    }

    /// <summary>A Once container remembers the element that had focus and is entered at it again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnceContainerIsEnteredAtTheElementThatHadFocus()
    {
        var inner = CreateElement(-1, 0);
        var innerSecond = CreateElement(0, 0);
        var container = new ContainerUIElement3D();
        container.Children.Add(inner);
        container.Children.Add(innerSecond);
        KeyboardNavigation.SetTabNavigation(container, KeyboardNavigationMode.Once);
        var (_, before, _, _) = CreateRow(container);
        _ = innerSecond.Focus();
        _ = before.Focus();

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(innerSecond);
    }

    /// <summary>A Cycle container wraps from its last element to its first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CycleContainerWrapsToItsFirstElement()
    {
        var inner = CreateElement(-1, 0);
        var innerSecond = CreateElement(0, 0);
        var container = new ContainerUIElement3D();
        container.Children.Add(inner);
        container.Children.Add(innerSecond);
        KeyboardNavigation.SetTabNavigation(container, KeyboardNavigationMode.Cycle);
        _ = CreateRow(container);
        _ = innerSecond.Focus();

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(inner);
    }

    /// <summary>The visual that a surface hosts is a stop between the elements around it, in tree order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedVisualAndElementsKeepTreeOrder()
    {
        var first = CreateElement(-1, 0);
        var hosted = new Button { Width = HostedSize, Height = HostedSize };
        var surface = CreateSurface(hosted, 0, -1);
        var last = CreateElement(1, 0);
        var (_, _, _, after) = CreateRow(first, surface, last);
        _ = first.Focus();

        var stops = new List<IInputElement?>();
        for (var count = 0; count < ThreeStops; count++)
        {
            _ = Press(Key.Tab);
            stops.Add(Keyboard.FocusedElement);
        }

        await Assert.That(stops[0]).IsSameReferenceAs(hosted);
        await Assert.That(stops[1]).IsSameReferenceAs(last);
        await Assert.That(stops[2]).IsSameReferenceAs(after);
    }

    /// <summary>The arrow keys move focus between elements of a viewport by the bounds that their models project to.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrowKeysMoveBetweenElementsByTheirProjectedBounds()
    {
        var left = CreateElement(-1, 0);
        var middle = CreateElement(0, 0);
        var right = CreateElement(1, 0);
        var below = CreateElement(0, -1);
        _ = CreateRow(left, middle, right, below);
        _ = left.Focus();

        _ = Press(Key.Right);
        var afterRight = Keyboard.FocusedElement;
        _ = Press(Key.Down);
        var afterDown = Keyboard.FocusedElement;
        _ = Press(Key.Up);
        _ = Press(Key.Right);
        var afterSecondRight = Keyboard.FocusedElement;
        _ = Press(Key.Left);
        _ = Press(Key.Left);
        var afterLeft = Keyboard.FocusedElement;

        await Assert.That(afterRight).IsSameReferenceAs(middle);
        await Assert.That(afterDown).IsSameReferenceAs(below);
        await Assert.That(afterSecondRight).IsSameReferenceAs(right);
        await Assert.That(afterLeft).IsSameReferenceAs(left);
    }

    /// <summary>An arrow key leaves the viewport for the control beside it, and enters it again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrowKeysLeaveAndEnterTheViewport()
    {
        var left = CreateElement(-1, 0);
        var right = CreateElement(1, 0);
        var (_, before, _, after) = CreateRow(left, right);
        _ = left.Focus();

        _ = Press(Key.Left);
        var leftOut = Keyboard.FocusedElement;
        _ = Press(Key.Right);
        var backIn = Keyboard.FocusedElement;
        _ = Press(Key.Right);
        _ = Press(Key.Right);
        var rightOut = Keyboard.FocusedElement;

        await Assert.That(leftOut).IsSameReferenceAs(before);
        await Assert.That(backIn).IsSameReferenceAs(left);
        await Assert.That(rightOut).IsSameReferenceAs(after);
    }
}
