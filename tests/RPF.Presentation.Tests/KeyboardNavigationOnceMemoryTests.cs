// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that a group that navigates Once remembers the element that had focus on every focus change, as UpdateActiveElement of WPF
/// does, so that Tab enters the group at that element however focus got there.
/// </summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class KeyboardNavigationOnceMemoryTests
{
    /// <summary>Clears focus before and after a test, which share the keyboard state of the thread.</summary>
    [Before(Test)]
    [After(Test)]
    public void ClearFocus() => _ = Keyboard.Focus(null);

    /// <summary>UpdateActiveElement of WPF: an element focused by code is the one that Tab enters the group at, going forward.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabEntersAOnceGroupAtTheElementThatCodeFocusedLast()
    {
        var fixture = new Fixture(isControlTab: false);
        _ = fixture.GroupMiddle.Focus();
        _ = fixture.Before.Focus();

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(fixture.GroupMiddle);
    }

    /// <summary>UpdateActiveElement of WPF: Shift+Tab enters the group at the same remembered element, not at its last element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftTabEntersAOnceGroupAtTheElementThatCodeFocusedLast()
    {
        var fixture = new Fixture(isControlTab: false);
        _ = fixture.GroupMiddle.Focus();
        _ = fixture.After.Focus();

        _ = Press(Key.Tab, ModifierKeys.Shift);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(fixture.GroupMiddle);
    }

    /// <summary>UpdateActiveElement of WPF: an element focused by the mouse is remembered like any other.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabEntersAOnceGroupAtTheElementThatTheMouseFocusedLast()
    {
        var fixture = new Fixture(isControlTab: false);
        fixture.GroupLast.DispatchPointerPressed(new(1, 1));
        _ = fixture.Before.Focus();

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(fixture.GroupLast);
    }

    /// <summary>GetControlTabOnceActiveElement of WPF: the memory of Ctrl+Tab is kept apart, so a Once group of ControlTabNavigation is entered at its remembered element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ControlTabEntersAControlTabOnceGroupAtTheElementThatCodeFocusedLast()
    {
        var fixture = new Fixture(isControlTab: true);
        _ = fixture.GroupMiddle.Focus();
        _ = fixture.Before.Focus();

        _ = Press(Key.Tab, ModifierKeys.Control);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(fixture.GroupMiddle);
    }

    /// <summary>UpdateActiveElement of WPF: only a group that navigates Once remembers, a group of the other property is entered at its first element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyTheModeOfTheKeyDecidesWhichGroupsRemember()
    {
        var fixture = new Fixture(isControlTab: true);
        _ = fixture.GroupMiddle.Focus();
        _ = fixture.Before.Focus();

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(fixture.GroupFirst);
    }

    /// <summary>GetTabOnceActiveElement of WPF: a remembered element that left the tree of the group is forgotten and the group is entered at its first element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARememberedElementThatLeftTheGroupIsForgotten()
    {
        var fixture = new Fixture(isControlTab: false);
        _ = fixture.GroupMiddle.Focus();
        _ = fixture.Before.Focus();
        fixture.Group.Children.Remove(fixture.GroupMiddle);

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(fixture.GroupFirst);
    }

    /// <summary>Arranges a button, a group of three buttons that navigates Once, and a button.</summary>
    private sealed class Fixture
    {
        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="isControlTab">Whether the group navigates Once for Ctrl+Tab instead of Tab.</param>
        internal Fixture(bool isControlTab)
        {
            var root = new StackPanel();
            Before = Stack(root);
            Group = new();
            GroupFirst = Stack(Group);
            GroupMiddle = Stack(Group);
            GroupLast = Stack(Group);
            if (isControlTab)
            {
                KeyboardNavigation.SetControlTabNavigation(Group, KeyboardNavigationMode.Once);
            }
            else
            {
                KeyboardNavigation.SetTabNavigation(Group, KeyboardNavigationMode.Once);
            }

            _ = root.Children.Add(Group);
            After = Stack(root);
            _ = Arrange(root);
        }

        /// <summary>Gets the button before the group.</summary>
        internal Button Before { get; }

        /// <summary>Gets the group.</summary>
        internal StackPanel Group { get; }

        /// <summary>Gets the first button of the group.</summary>
        internal Button GroupFirst { get; }

        /// <summary>Gets the middle button of the group.</summary>
        internal Button GroupMiddle { get; }

        /// <summary>Gets the last button of the group.</summary>
        internal Button GroupLast { get; }

        /// <summary>Gets the button after the group.</summary>
        internal Button After { get; }
    }
}
