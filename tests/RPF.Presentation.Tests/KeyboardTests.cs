// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies keyboard focus, control hooks and routed input behavior.</summary>
public sealed class KeyboardTests
{
    /// <summary>Key enum members use the numeric identities exposed by WPF.</summary>
    /// <param name="name">The WPF member name.</param>
    /// <param name="expected">The Microsoft metadata value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("None", 0)]
    [Arguments("Back", 2)]
    [Arguments("Return", 6)]
    [Arguments("Enter", 6)]
    [Arguments("D0", 34)]
    [Arguments("D9", 43)]
    [Arguments("A", 44)]
    [Arguments("Z", 69)]
    [Arguments("F1", 90)]
    [Arguments("F24", 113)]
    [Arguments("LeftShift", 116)]
    [Arguments("RightShift", 117)]
    [Arguments("LeftCtrl", 118)]
    [Arguments("RightAlt", 121)]
    public async Task KeyValuesMatchWpfIdentifiers(string name, int expected)
    {
        await Assert.That((int)Enum.Parse<System.Windows.Input.Key>(name)).IsEqualTo(expected);
    }

    /// <summary>Focus updates dependency properties and delivers lost-focus bindings before new focus.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusTransitionsNotifyBothElements()
    {
        var first = new UIElement { Focusable = true };
        var second = new UIElement { Focusable = true };
        var notifications = new List<string>();
        first.LostFocus += (_, _) => notifications.Add("lost");
        second.GotFocus += (_, _) => notifications.Add("got");
        var accepted = first.Focus();
        var acceptedAgain = first.Focus();
        _ = second.Focus();
        var firstState = first.IsKeyboardFocused;
        var secondState = second.IsKeyboardFocused;
        var focused = System.Windows.Input.Keyboard.FocusedElement;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(accepted).IsTrue();
        await Assert.That(acceptedAgain).IsTrue();
        await Assert.That(firstState).IsFalse();
        await Assert.That(secondState).IsTrue();
        await Assert.That(focused).IsEqualTo(second);
        await Assert.That(string.Join(",", notifications)).IsEqualTo("lost,got");
    }

    /// <summary>Nonfocusable and disabled elements cannot replace the current focus.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusRejectsDisabledAndNonfocusableElements()
    {
        var accepted = new UIElement { Focusable = true };
        _ = accepted.Focus();
        var nonfocusable = new UIElement();
        var disabled = new UIElement { Focusable = true, IsEnabled = false };
        var disabledParent = new Grid { IsEnabled = false };
        var disabledDescendant = new UIElement { Focusable = true };
        disabledParent.Children.Add(disabledDescendant);
        var rejectedFirst = nonfocusable.Focus();
        var rejectedSecond = disabled.Focus();
        var rejectedDescendant = disabledDescendant.Focus();
        var current = System.Windows.Input.Keyboard.FocusedElement;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(rejectedFirst).IsFalse();
        await Assert.That(rejectedSecond).IsFalse();
        await Assert.That(rejectedDescendant).IsFalse();
        await Assert.That(current).IsEqualTo(accepted);
    }

    /// <summary>Control overrides run before typed and routed handlers; handled input stops bubbling.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlHookPrecedesHandlersAndStopsBubbling()
    {
        var root = new Grid();
        var target = new InputProbe();
        root.Children.Add(target);
        var order = new List<string>();
        target.Order = order;
        target.KeyDown += (_, _) => order.Add("typed");
        target.AddHandler(UIElement.KeyDownEvent, (_, _) => order.Add("routed"));
        root.KeyDown += (_, _) => order.Add("parent");
        target.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Back) { RoutedEvent = UIElement.KeyDownEvent });
        await Assert.That(string.Join(",", order)).IsEqualTo("hook,typed,routed");
    }

    /// <summary>Contains a control override used to verify hook routing.</summary>
    private sealed class InputProbe : UIElement
    {
        /// <summary>Gets or sets the observed invocation order.</summary>
        internal List<string> Order { get; set; } = [];

        /// <inheritdoc/>
        protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            Order.Add("hook");
            e.Handled = true;
        }
    }
}
