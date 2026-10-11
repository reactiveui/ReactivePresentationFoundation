// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Globalization;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks that key gestures spell their display text through the key converters and that menu items take it from their command.</summary>
[NotInParallel]
public sealed class KeyGestureDisplayStringTests
{
    /// <summary>The text of the copy gesture of the application command.</summary>
    private const string CopyText = "Ctrl+C";

    /// <summary>Keys use the names of the key converter: digits and letters as characters, Backspace, Esc and the defined names.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task KeysUseTheNamesOfTheKeyConverter()
    {
        var culture = CultureInfo.InvariantCulture;

        await Assert.That(new KeyGesture(Key.D1, ModifierKeys.Control).GetDisplayStringForCulture(culture)).IsEqualTo("Ctrl+1");
        await Assert.That(new KeyGesture(Key.Back).GetDisplayStringForCulture(culture)).IsEqualTo("Backspace");
        await Assert.That(new KeyGesture(Key.Escape).GetDisplayStringForCulture(culture)).IsEqualTo("Esc");
        await Assert.That(new KeyGesture(Key.F5, ModifierKeys.Shift).GetDisplayStringForCulture(culture)).IsEqualTo("Shift+F5");
        await Assert.That(new KeyGesture(Key.End, ModifierKeys.Alt).GetDisplayStringForCulture(culture)).IsEqualTo("Alt+End");
    }

    /// <summary>The modifiers come in the order of WPF, joined with a plus sign.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ModifiersComeInTheOrderOfWpf()
    {
        var gesture = new KeyGesture(Key.F2, ModifierKeys.Windows | ModifierKeys.Shift | ModifierKeys.Alt | ModifierKeys.Control);

        await Assert.That(gesture.GetDisplayStringForCulture(CultureInfo.InvariantCulture)).IsEqualTo("Ctrl+Alt+Windows+Shift+F2");
    }

    /// <summary>An explicit display string wins over the converter text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExplicitDisplayStringWins()
    {
        var gesture = new KeyGesture(Key.F2, ModifierKeys.None, "Rename");

        await Assert.That(gesture.GetDisplayStringForCulture(CultureInfo.InvariantCulture)).IsEqualTo("Rename");
    }

    /// <summary>The converter writes the display string after a comma and reads it back.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ConverterWritesAndReadsTheDisplayString()
    {
        var converter = new KeyGestureConverter();
        var gesture = new KeyGesture(Key.Back, ModifierKeys.Control, "Erase");

        var text = converter.ConvertToString(gesture);
        var parsed = (KeyGesture)converter.ConvertFromString(text!)!;

        await Assert.That(text).IsEqualTo("Ctrl+Backspace,Erase");
        await Assert.That((parsed.Key, parsed.Modifiers, parsed.DisplayString)).IsEqualTo((Key.Back, ModifierKeys.Control, "Erase"));
    }

    /// <summary>A menu item without gesture text shows the first key gesture of its routed command.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MenuItemTakesGestureTextFromTheCommand()
    {
        var item = new MenuItem { Command = ApplicationCommands.Copy };

        await Assert.That(item.InputGestureText).IsEqualTo(CopyText);
    }

    /// <summary>Explicit gesture text, even an empty one, and an item without a routed command keep their value.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExplicitGestureTextIsKept()
    {
        var explicitText = new MenuItem { InputGestureText = "Custom", Command = ApplicationCommands.Copy };
        var explicitEmpty = new MenuItem { InputGestureText = string.Empty, Command = ApplicationCommands.Copy };
        var plain = new MenuItem();

        await Assert.That(explicitText.InputGestureText).IsEqualTo("Custom");
        await Assert.That(explicitEmpty.InputGestureText).IsEqualTo(string.Empty);
        await Assert.That(plain.InputGestureText).IsEqualTo(string.Empty);
    }

    /// <summary>Changing the command updates the default text, and removing it restores the empty default.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChangingTheCommandUpdatesTheDefaultText()
    {
        var item = new MenuItem { Command = ApplicationCommands.Copy };
        var first = item.InputGestureText;
        item.Command = ApplicationCommands.Paste;
        var second = item.InputGestureText;
        item.Command = null;

        await Assert.That((first, second, item.InputGestureText)).IsEqualTo((CopyText, "Ctrl+V", string.Empty));
    }
}
#endif
