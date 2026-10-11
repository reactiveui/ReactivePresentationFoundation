// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the focus notifications of the keyboard navigation service of WPF: <c>FocusChanged</c> for every focus change, and
/// <c>FocusEnterMainFocusScope</c> when focus enters the scope of the root, which selectors and tree views follow to end their active selection.
/// </summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class KeyboardNavigationScopeTests
{
    /// <summary>The number of focus changes of the test that moves focus twice.</summary>
    private const int TwoChanges = 2;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics, which the item of the list needs, and clears focus.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
        _ = Keyboard.Focus(null);
    }

    /// <summary>Restores the text metrics and clears focus.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previous;
    }

    /// <summary>FocusChanged of WPF: the navigation service tells its observers each time focus moves to an element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusChangedIsRaisedWhenFocusMoves()
    {
        var (root, _, _) = CreateScopes();
        var first = (Button)root.Children[0];
        var second = (Button)root.Children[1];
        var count = 0;
        using var subscription = Subscribe("FocusChanged", new EventHandler<KeyboardFocusChangedEventArgs>((_, _) => count++));

        _ = first.Focus();
        var afterFirst = count;
        _ = second.Focus();

        await Assert.That(afterFirst).IsEqualTo(1);
        await Assert.That(count).IsEqualTo(TwoChanges);
    }

    /// <summary>NotifyFocusEnterMainFocusScope of WPF: focus that enters the focus scope of the root is announced, focus in a nested scope is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusEnterMainFocusScopeIsRaisedForTheScopeOfTheRootOnly()
    {
        var (root, nested, _) = CreateScopes();
        var count = 0;
        using var subscription = Subscribe("FocusEnterMainFocusScope", new EventHandler((_, _) => count++));

        _ = ((Button)nested.Children[0]).Focus();
        var inNested = count;
        _ = ((Button)root.Children[0]).Focus();

        await Assert.That(inNested).IsEqualTo(0);
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>OnFocusEnterMainFocusScope of WPF: the selection of a list box that has no focus within ends when focus returns to the main focus scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectionEndsBeingActiveWhenFocusReturnsToTheMainFocusScope()
    {
        var (root, nested, list) = CreateScopes();
        var item = (ListBoxItem)list.Items[0]!;
        _ = item.Focus();
        var active = Selector.GetIsSelectionActive(list);

        _ = ((Button)nested.Children[0]).Focus();
        var activeInNested = Selector.GetIsSelectionActive(list);
        _ = ((Button)root.Children[0]).Focus();

        await Assert.That(active).IsTrue();
        await Assert.That(activeInNested).IsTrue();
        await Assert.That(Selector.GetIsSelectionActive(list)).IsFalse();
    }

    /// <summary>UpdateFocusedElement of WPF: Tab that moves focus within the window records the element as the focused element of the main focus scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabRecordsTheFocusedElementOfTheMainFocusScope()
    {
        var (root, _, _) = CreateScopes();
        var first = (Button)root.Children[0];
        var second = (Button)root.Children[1];
        _ = first.Focus();

        _ = Press(first, Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(second);
        await Assert.That(FocusManager.GetFocusedElement(root)).IsSameReferenceAs(second);
    }

    /// <summary>Subscribes to an internal event of the navigation service of the current thread.</summary>
    /// <param name="name">The name of the event.</param>
    /// <param name="handler">The handler.</param>
    /// <returns>The subscription, which removes the handler when it is disposed.</returns>
    private static Subscription Subscribe(string name, Delegate handler)
    {
        var current = typeof(KeyboardNavigation).GetProperty("Current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        var navigationEvent = typeof(KeyboardNavigation).GetEvent(name, BindingFlags.Instance | BindingFlags.NonPublic)!;
        _ = navigationEvent.GetAddMethod(nonPublic: true)!.Invoke(current, [handler]);
        return new(current, navigationEvent, handler);
    }

    /// <summary>Creates a root with two buttons, a nested scope with a button and a list box with one item, and lays it out.</summary>
    /// <returns>The root that is a focus scope, the nested panel that is a focus scope, and the list box.</returns>
    private static (StackPanel Root, StackPanel Nested, ListBox List) CreateScopes()
    {
        var root = new StackPanel();
        FocusManager.SetIsFocusScope(root, true);
        _ = Stack(root);
        _ = Stack(root);
        var nested = new StackPanel();
        FocusManager.SetIsFocusScope(nested, true);
        _ = Stack(nested);
        _ = root.Children.Add(nested);
        var list = new ListBox();
        _ = list.Items.Add(new ListBoxItem { Content = "item" });
        _ = root.Children.Add(list);
        _ = list.ApplyTemplate();
        _ = Arrange(root);
        root.UpdateLayout();
        return (root, nested, list);
    }

    /// <summary>Removes a handler from an event of the navigation service when it is disposed.</summary>
    /// <param name="target">The navigation service.</param>
    /// <param name="navigationEvent">The event.</param>
    /// <param name="handler">The handler.</param>
    private sealed class Subscription(object target, EventInfo navigationEvent, Delegate handler) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => _ = navigationEvent.GetRemoveMethod(nonPublic: true)!.Invoke(target, [handler]);
    }
}
