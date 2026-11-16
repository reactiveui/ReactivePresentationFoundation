// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks <see cref="Button.IsDefaulted"/>, the access keys of default and cancel buttons, and the focus tracking that updates them.</summary>
[NotInParallel]
public sealed class ButtonIsDefaultedTests
{
    /// <summary>The access key of the default button.</summary>
    private const string EnterKey = "\x000D";

    /// <summary>The access key of the cancel button.</summary>
    private const string EscapeKey = "\x001B";

    /// <summary>The number of buttons of a probe panel and of access key events a probe collects.</summary>
    private const int Two = 2;

    /// <summary>A default button is defaulted while another element of the tree has the focus, and stops being defaulted when the focus leaves.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultButtonIsDefaultedWhileAnElementHasTheFocus()
    {
        var (_, button, other) = Create();
        await Assert.That(button.IsDefaulted).IsFalse();
        _ = Keyboard.Focus(other);
        await Assert.That(button.IsDefaulted).IsTrue();
        _ = Keyboard.Focus(null);
        await Assert.That(button.IsDefaulted).IsFalse();
        _ = Keyboard.Focus(other);
        await Assert.That(button.IsDefaulted).IsTrue();
        _ = Keyboard.Focus(button);
        await Assert.That(button.IsDefaulted).IsTrue();
        _ = Keyboard.Focus(null);
    }

    /// <summary>A button that is not the default button is never defaulted, and clearing IsDefault clears IsDefaulted.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OnlyTheDefaultButtonIsDefaulted()
    {
        var (_, button, other) = Create();
        _ = Keyboard.Focus(other);
        await Assert.That(button.IsDefaulted).IsTrue();
        button.IsDefault = false;
        await Assert.That(button.IsDefaulted).IsFalse();
        _ = Keyboard.Focus(null);
        _ = Keyboard.Focus(other);
        await Assert.That(button.IsDefaulted).IsFalse();
        _ = Keyboard.Focus(null);
    }

    /// <summary>A disabled default button is not defaulted, and enabling it defaults it again.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledDefaultButtonIsNotDefaulted()
    {
        var (_, button, other) = Create();
        _ = Keyboard.Focus(other);
        button.IsEnabled = false;
        await Assert.That(button.IsDefaulted).IsFalse();
        button.IsEnabled = true;
        await Assert.That(button.IsDefaulted).IsTrue();
        _ = Keyboard.Focus(null);
    }

    /// <summary>A focused element that accepts Return itself keeps the default button from being defaulted.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ElementThatAcceptsReturnKeepsTheButtonFromBeingDefaulted()
    {
        var (_, button, other) = Create();
        KeyboardNavigation.SetAcceptsReturn(other, true);
        _ = Keyboard.Focus(other);
        await Assert.That(button.IsDefaulted).IsFalse();
        KeyboardNavigation.SetAcceptsReturn(other, false);
        _ = Keyboard.Focus(null);
        _ = Keyboard.Focus(other);
        await Assert.That(button.IsDefaulted).IsTrue();
        _ = Keyboard.Focus(null);
    }

    /// <summary>A default button that is focused already when IsDefault is set is defaulted at once.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SettingIsDefaultReadsTheCurrentFocus()
    {
        var (_, button, other) = Create();
        button.IsDefault = false;
        _ = Keyboard.Focus(other);
        await Assert.That(button.IsDefaulted).IsFalse();
        button.IsDefault = true;
        await Assert.That(button.IsDefaulted).IsTrue();
        _ = Keyboard.Focus(null);
    }

    /// <summary>The template of the button reads IsDefaulted: the border takes the highlight brush of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateTriggerReactsToIsDefaulted()
    {
        var (_, button, other) = Create();
        _ = button.ApplyTemplate();
        var border = (Border)button.Template!.FindName("border", button)!;
        var before = border.BorderBrush;
        _ = Keyboard.Focus(other);
        await Assert.That(button.IsDefaulted).IsTrue();
        await Assert.That(border.BorderBrush).IsNotSameReferenceAs(before);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(SystemColors.HighlightBrush);
        _ = Keyboard.Focus(null);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(before);
    }

    /// <summary>The default button registers the Enter access key and the cancel button the Escape access key, until the property is cleared.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultAndCancelButtonsRegisterTheirAccessKeys()
    {
        var host = new StackPanel();
        var button = new Button();
        _ = host.Children.Add(button);
        button.IsDefault = true;
        button.IsCancel = true;
        var pressed = new List<string>();
        AccessKeyManager.AddAccessKeyPressedHandler(button, (_, e) => pressed.Add(e.Key ?? string.Empty));
        _ = AccessKeyManager.ProcessKey(host, EnterKey, false);
        _ = AccessKeyManager.ProcessKey(host, EscapeKey, false);
        await Assert.That(pressed.Count).IsEqualTo(Two);
        await Assert.That(pressed[0]).IsEqualTo(EnterKey);
        await Assert.That(pressed[1]).IsEqualTo(EscapeKey);
        button.IsDefault = false;
        button.IsCancel = false;
        _ = AccessKeyManager.ProcessKey(host, EnterKey, false);
        _ = AccessKeyManager.ProcessKey(host, EscapeKey, false);
        await Assert.That(pressed.Count).IsEqualTo(Two);
    }

    /// <summary>A button targets an access key event that nothing else claimed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ButtonIsTheTargetOfAnUnclaimedAccessKeyEvent()
    {
        var button = new Button();
        var args = new AccessKeyPressedEventArgs();
        button.RaiseEvent(args);
        await Assert.That(args.Target).IsSameReferenceAs(button);
        await Assert.That(args.Scope).IsNull();
    }

    /// <summary>Creates a panel with a default button and another focusable element.</summary>
    /// <returns>The panel, the default button and the other element.</returns>
    private static (StackPanel Host, Button Button, Button Other) Create()
    {
        var host = new StackPanel();
        var button = new Button();
        var other = new Button();
        _ = host.Children.Add(button);
        _ = host.Children.Add(other);
        button.IsDefault = true;
        return (host, button, other);
    }
}
#endif
