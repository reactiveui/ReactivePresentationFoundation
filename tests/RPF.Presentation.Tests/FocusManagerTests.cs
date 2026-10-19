// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible logical focus scopes independently from keyboard focus.</summary>
[NotInParallel]
public sealed class FocusManagerTests
{
    /// <summary>Scope properties and event owners expose the native WPF identities and defaults.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusContractsExposeSharedIdentitiesAndDefaults()
    {
        var element = new UIElement();
        var content = new ContentElement();
        var window = new Window();

        await Assert.That(UIElement.GotFocusEvent).IsSameReferenceAs(FocusManager.GotFocusEvent);
        await Assert.That(UIElement.LostFocusEvent).IsSameReferenceAs(FocusManager.LostFocusEvent);
        await Assert.That(ContentElement.GotFocusEvent).IsSameReferenceAs(FocusManager.GotFocusEvent);
        await Assert.That(ContentElement.LostFocusEvent).IsSameReferenceAs(FocusManager.LostFocusEvent);
        await Assert.That(ContentElement.IsFocusedProperty).IsSameReferenceAs(UIElement.IsFocusedProperty);
        await Assert.That(FocusManager.GetIsFocusScope(element)).IsFalse();
        await Assert.That(FocusManager.GetFocusedElement(element)).IsNull();
        await Assert.That(FocusManager.GetIsFocusScope(window)).IsTrue();
        await Assert.That(element.IsFocused).IsFalse();
        await Assert.That(content.IsFocused).IsFalse();
    }

    /// <summary>Nested scopes retain independent targets while only one element holds keyboard focus.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NestedScopesRememberAndRestoreIndependentTargets()
    {
        var outer = new Grid { Focusable = true };
        var outerTarget = new Button { Content = "outer" };
        var inner = new Grid { Focusable = true };
        var innerTarget = new Button { Content = "inner" };
        FocusManager.SetIsFocusScope(outer, true);
        FocusManager.SetIsFocusScope(inner, true);
        _ = outer.Children.Add(outerTarget);
        _ = outer.Children.Add(inner);
        _ = inner.Children.Add(innerTarget);

        _ = outerTarget.Focus();
        _ = innerTarget.Focus();
        var retainedOuter = FocusManager.GetFocusedElement(outer);
        var retainedInner = FocusManager.GetFocusedElement(inner);
        var restoredOuterResult = outer.Focus();
        var restoredOuter = Keyboard.FocusedElement;
        var restoredInnerResult = inner.Focus();
        var restoredInner = Keyboard.FocusedElement;
        _ = Keyboard.Focus(null);

        await Assert.That(FocusManager.GetFocusScope(outerTarget)).IsSameReferenceAs(outer);
        await Assert.That(FocusManager.GetFocusScope(innerTarget)).IsSameReferenceAs(inner);
        await Assert.That(retainedOuter).IsSameReferenceAs(outerTarget);
        await Assert.That(retainedInner).IsSameReferenceAs(innerTarget);
        await Assert.That(outerTarget.IsFocused).IsTrue();
        await Assert.That(innerTarget.IsFocused).IsTrue();
        await Assert.That(restoredOuterResult).IsFalse();
        await Assert.That(restoredOuter).IsSameReferenceAs(outerTarget);
        await Assert.That(restoredInnerResult).IsFalse();
        await Assert.That(restoredInner).IsSameReferenceAs(innerTarget);
    }

    /// <summary>Changing logical selection raises logical events without conflating keyboard loss.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LogicalSelectionEventsAreDistinctFromKeyboardEvents()
    {
        var scope = new Grid();
        var first = new Button { Content = "first" };
        var second = new Button { Content = "second" };
        FocusManager.SetIsFocusScope(scope, true);
        _ = scope.Children.Add(first);
        _ = scope.Children.Add(second);
        var events = new List<string>();
        first.LostFocus += (_, _) => events.Add("logical-lost");
        second.GotFocus += (_, _) => events.Add("logical-got");
        first.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) => events.Add("keyboard-lost"));
        second.AddHandler(UIElement.GotKeyboardFocusEvent, (_, _) => events.Add("keyboard-got"));

        _ = first.Focus();
        events.Clear();
        FocusManager.SetFocusedElement(scope, second);
        var focused = Keyboard.FocusedElement;
        FocusManager.SetFocusedElement(scope, null!);
        var keyboardAfterClear = Keyboard.FocusedElement;
        _ = Keyboard.Focus(null);

        await Assert.That(string.Join(",", events)).IsEqualTo("logical-lost,logical-got,keyboard-lost,keyboard-got");
        await Assert.That(focused).IsSameReferenceAs(second);
        await Assert.That(keyboardAfterClear).IsSameReferenceAs(second);
        await Assert.That(first.IsFocused).IsFalse();
        await Assert.That(second.IsFocused).IsFalse();
    }

    /// <summary>A callback that clears an accepted focus request must not trigger a fallback retry.</summary>
    /// <param name="content">Whether to exercise nonvisual content focus.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallbackCanceledFocusDoesNotRetry(bool content)
    {
        _ = Keyboard.Focus(null);
        IInputElement target = content
            ? new ContentElement { Focusable = true }
            : new UIElement { Focusable = true };
        var callbacks = 0;
        target.AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) =>
        {
            callbacks++;
            _ = Keyboard.Focus(null);
        }));

        var acquired = target is ContentElement contentTarget ? contentTarget.Focus() : ((UIElement)target).Focus();
        var focused = Keyboard.FocusedElement;
        _ = Keyboard.Focus(null);

        await Assert.That(acquired).IsFalse();
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(focused).IsNull();
        await Assert.That(target.IsKeyboardFocused).IsFalse();
        await Assert.That(FocusManager.GetFocusedElement((DependencyObject)target)).IsNull();
    }

    /// <summary>An implicit root can retain logical focus even when keyboard eligibility rejects it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnacquiredFocusPopulatesAnEmptyImplicitScope()
    {
        var target = new UIElement { Focusable = true, IsEnabled = false };
        var accepted = target.Focus();

        await Assert.That(accepted).IsFalse();
        await Assert.That(FocusManager.GetFocusScope(target)).IsSameReferenceAs(target);
        await Assert.That(FocusManager.GetFocusedElement(target)).IsSameReferenceAs(target);
        await Assert.That(target.IsFocused).IsTrue();
        await Assert.That(target.IsKeyboardFocused).IsFalse();
    }
}
