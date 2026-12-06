// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Media.Media3D;
using static RPF.Presentation.Tests.UIElement3DSceneFixtures;

namespace RPF.Presentation.Tests;

/// <summary>Verifies keyboard focus and focus scopes of three-dimensional input elements inside a viewport, as WPF has them.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class UIElement3DFocusTests
{
    /// <summary>The number of focus changes of a container, one for each time focus enters it.</summary>
    private const int FocusChanges = 2;

    /// <summary>Clears keyboard focus before a test.</summary>
    [Before(Test)]
    public void BeforeTest() => _ = Keyboard.Focus(null);

    /// <summary>Clears keyboard focus after a test.</summary>
    [After(Test)]
    public void AfterTest() => BeforeTest();

    /// <summary>Keyboard.Focus gives a focusable element keyboard focus, and the viewport control reports focus within it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyboardFocusMovesToAFocusableElementAndTheViewportReportsFocusWithin()
    {
        var element = CreateElement(0, 0);
        var (_, _, viewport, _) = CreateRow(element);

        var result = Keyboard.Focus(element);

        await Assert.That(result).IsSameReferenceAs(element);
        await Assert.That(element.IsKeyboardFocused).IsTrue();
        await Assert.That(element.IsKeyboardFocusWithin).IsTrue();
        await Assert.That(element.IsFocused).IsTrue();
        await Assert.That(viewport.IsKeyboardFocusWithin).IsTrue();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(element);
    }

    /// <summary>Focus() of the element returns true and takes keyboard focus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusMethodTakesKeyboardFocus()
    {
        var element = CreateElement(0, 0);
        _ = CreateRow(element);

        var focused = element.Focus();

        await Assert.That(focused).IsTrue();
        await Assert.That(element.IsKeyboardFocused).IsTrue();
    }

    /// <summary>An element that cannot be focused, is disabled or is not visible does not take keyboard focus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementsThatCannotTakeFocusAreRefused()
    {
        var plain = CreateElement(-1, 0, focusable: false);
        var disabled = CreateElement(0, 0);
        disabled.IsEnabled = false;
        var hidden = CreateElement(1, 0);
        hidden.Visibility = Visibility.Hidden;
        _ = CreateRow(plain, disabled, hidden);

        var results = (plain.Focus(), disabled.Focus(), hidden.Focus());

        await Assert.That(results).IsEqualTo((false, false, false));
        await Assert.That(Keyboard.FocusedElement).IsNull();
    }

    /// <summary>Gaining and losing keyboard focus raise the routed events on the element, and they bubble to the viewport control.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyboardFocusEventsAreRaisedOnTheElementAndBubbleToTheViewport()
    {
        var first = CreateElement(-1, 0);
        var second = CreateElement(1, 0);
        var (_, _, viewport, _) = CreateRow(first, second);
        List<string> log = [];
        first.GotKeyboardFocus += (_, _) => log.Add("first got");
        first.LostKeyboardFocus += (_, _) => log.Add("first lost");
        second.GotKeyboardFocus += (_, _) => log.Add("second got");
        viewport.GotKeyboardFocus += (_, e) => log.Add(ReferenceEquals(e.OriginalSource, first) ? "viewport saw first" : "viewport saw other");

        _ = first.Focus();
        _ = second.Focus();

        await Assert.That(string.Join(", ", log)).IsEqualTo("first got, viewport saw first, first lost, second got, viewport saw other");
    }

    /// <summary>IsKeyboardFocusWithin of a container follows the focus between its children, and its changed event is raised for each change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyboardFocusWithinOfAContainerFollowsTheFocusOfItsChildren()
    {
        var first = CreateElement(-1, 0);
        var second = CreateElement(1, 0);
        var container = new ContainerUIElement3D();
        container.Children.Add(first);
        container.Children.Add(second);
        _ = CreateRow(container);
        var changes = 0;
        container.IsKeyboardFocusWithinChanged += (_, _) => changes++;

        _ = first.Focus();
        var afterFirst = container.IsKeyboardFocusWithin;
        _ = second.Focus();
        var afterSecond = container.IsKeyboardFocusWithin;
        _ = Keyboard.Focus(null);

        await Assert.That(afterFirst).IsTrue();
        await Assert.That(afterSecond).IsTrue();
        await Assert.That(container.IsKeyboardFocusWithin).IsFalse();
        await Assert.That(changes).IsEqualTo(FocusChanges);
    }

    /// <summary>A container that is a focus scope remembers the focused element of its scope, and the element finds its scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContainerThatIsAFocusScopeRemembersTheLogicalFocusOfItsElements()
    {
        var first = CreateElement(-1, 0);
        var second = CreateElement(1, 0);
        var container = new ContainerUIElement3D();
        container.Children.Add(first);
        container.Children.Add(second);
        FocusManager.SetIsFocusScope(container, true);
        var (_, before, _, _) = CreateRow(container);

        _ = first.Focus();
        var scope = FocusManager.GetFocusScope(first);
        var focusedInScope = FocusManager.GetFocusedElement(container);
        _ = before.Focus();
        var rememberedAfterLeaving = FocusManager.GetFocusedElement(container);
        _ = second.Focus();

        await Assert.That(scope).IsSameReferenceAs(container);
        await Assert.That(focusedInScope).IsSameReferenceAs(first);
        await Assert.That(rememberedAfterLeaving).IsSameReferenceAs(first);
        await Assert.That(FocusManager.GetFocusedElement(container)).IsSameReferenceAs(second);
        await Assert.That(first.IsFocused).IsFalse();
        await Assert.That(second.IsFocused).IsTrue();
    }

    /// <summary>The focus scope of an element outside any scope container is the root of its tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementOutsideAScopeContainerUsesTheScopeOfTheRoot()
    {
        var element = CreateElement(0, 0);
        var (row, _, _, _) = CreateRow(element);
        FocusManager.SetIsFocusScope(row, true);

        _ = element.Focus();

        await Assert.That(FocusManager.GetFocusScope(element)).IsSameReferenceAs(row);
        await Assert.That(FocusManager.GetFocusedElement(row)).IsSameReferenceAs(element);
    }

    /// <summary>MoveFocus and PredictFocus of a three-dimensional element do nothing, as in WPF; the keyboard navigation moves focus from it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MoveFocusAndPredictFocusOfTheElementDoNothing()
    {
        var first = CreateElement(-1, 0);
        var second = CreateElement(1, 0);
        _ = CreateRow(first, second);
        _ = first.Focus();

        var moved = first.MoveFocus(new(FocusNavigationDirection.Next));
        var predicted = first.PredictFocus(FocusNavigationDirection.Right);

        await Assert.That(moved).IsFalse();
        await Assert.That(predicted).IsNull();
        await Assert.That(first.IsKeyboardFocused).IsTrue();
    }
}
