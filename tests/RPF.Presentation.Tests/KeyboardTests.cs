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
        first.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) => notifications.Add("lost"));
        second.AddHandler(UIElement.GotKeyboardFocusEvent, (_, _) => notifications.Add("got"));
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

    /// <summary>CLR keyboard-focus events expose WPF-compatible typed old and new targets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task KeyboardFocusEventsExposeTypedTransitionData()
    {
        _ = System.Windows.Input.Keyboard.Focus(null);
        var first = new UIElement { Focusable = true };
        var second = new UIElement { Focusable = true };
        System.Windows.Input.KeyboardFocusChangedEventArgs? lost = null;
        System.Windows.Input.KeyboardFocusChangedEventArgs? got = null;
        first.LostKeyboardFocus += (_, args) => lost = args;
        second.GotKeyboardFocus += (_, args) => got = args;

        _ = first.Focus();
        _ = second.Focus();
        _ = System.Windows.Input.Keyboard.Focus(null);

        await Assert.That(UIElement.GotKeyboardFocusEvent.HandlerType).IsEqualTo(typeof(System.Windows.Input.KeyboardFocusChangedEventHandler));
        await Assert.That(lost).IsNotNull();
        await Assert.That(lost!.OldFocus).IsEqualTo(first);
        await Assert.That(lost.NewFocus).IsEqualTo(second);
        await Assert.That(got).IsNotNull();
        await Assert.That(got!.OldFocus).IsEqualTo(first);
        await Assert.That(got.NewFocus).IsEqualTo(second);
        await Assert.That(got.KeyboardDevice).IsEqualTo(System.Windows.Input.Keyboard.PrimaryDevice);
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
        _ = disabledParent.Children.Add(disabledDescendant);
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

    /// <summary>Visual and nonvisual content targets share one focus manager and reject disabled content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContentElementSharesVisualFocusManager()
    {
        var visual = new UIElement { Focusable = true };
        var content = new ContentElement { Focusable = true };
        _ = visual.Focus();
        var contentAccepted = content.Focus();
        var contentSelected = content.IsKeyboardFocused && !visual.IsKeyboardFocused && ReferenceEquals(System.Windows.Input.Keyboard.FocusedElement, content);
        var visualSelected = ReferenceEquals(System.Windows.Input.Keyboard.Focus(visual), visual) && visual.IsKeyboardFocused && !content.IsKeyboardFocused;
        content.IsEnabled = false;
        var disabledAccepted = content.Focus();
        var retained = ReferenceEquals(System.Windows.Input.Keyboard.FocusedElement, visual);
        _ = System.Windows.Input.Keyboard.Focus(null);

        await Assert.That(contentAccepted).IsTrue();
        await Assert.That(contentSelected).IsTrue();
        await Assert.That(visualSelected).IsTrue();
        await Assert.That(disabledAccepted).IsFalse();
        await Assert.That(retained).IsTrue();
    }

    /// <summary>Handled control overrides suppress typed and routed handlers and stop bubbling.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandledControlHookSuppressesHandlersAndStopsBubbling()
    {
        var root = new Grid();
        var target = new InputProbe();
        _ = root.Children.Add(target);
        var order = new List<string>();
        target.Order = order;
        target.KeyDown += (_, _) => order.Add("typed");
        target.AddHandler(UIElement.KeyDownEvent, (_, _) => order.Add("routed"));
        root.KeyDown += (_, _) => order.Add("parent");
        target.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Back) { RoutedEvent = UIElement.KeyDownEvent });
        await Assert.That(string.Join(",", order)).IsEqualTo("hook");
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
