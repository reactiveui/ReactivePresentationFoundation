// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Input;

/// <summary>Matches a physical key and an exact modifier combination.</summary>
[TypeConverter(typeof(KeyGestureConverter))]
[ValueSerializer(typeof(KeyGestureValueSerializer))]
public class KeyGesture : InputGesture
{
    /// <summary>Allocates space for four modifiers and one key.</summary>
    private const int ExpectedPartCapacity = 5;

    /// <summary>Initializes a new instance of the <see cref="KeyGesture"/> class.</summary>
    /// <param name="key">The key to match.</param>
    public KeyGesture(Key key)
        : this(key, ModifierKeys.None)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="KeyGesture"/> class.</summary>
    /// <param name="key">The key to match.</param>
    /// <param name="modifiers">The modifiers to match.</param>
    public KeyGesture(Key key, ModifierKeys modifiers)
        : this(key, modifiers, string.Empty)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="KeyGesture"/> class.</summary>
    /// <param name="key">The key to match.</param>
    /// <param name="modifiers">The modifiers to match.</param>
    /// <param name="displayString">The user-facing gesture text.</param>
    public KeyGesture(Key key, ModifierKeys modifiers, string displayString)
        : this(key, modifiers, displayString, validate: true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="KeyGesture"/> class.</summary>
    /// <param name="key">The key to match.</param>
    /// <param name="modifiers">The modifiers to match.</param>
    /// <param name="displayString">The user-facing gesture text.</param>
    /// <param name="validate">Whether the combination must already be complete.</param>
    internal KeyGesture(Key key, ModifierKeys modifiers, string displayString, bool validate)
    {
        if (!Enum.IsDefined(key))
        {
            throw new InvalidEnumArgumentException(nameof(key), (int)key, typeof(Key));
        }

        if ((modifiers & ~(ModifierKeys.Alt | ModifierKeys.Control | ModifierKeys.Shift | ModifierKeys.Windows)) != 0)
        {
            throw new InvalidEnumArgumentException(nameof(modifiers), (int)modifiers, typeof(ModifierKeys));
        }

        ArgumentNullException.ThrowIfNull(displayString);
        if (validate && !IsValid(key, modifiers))
        {
            throw new NotSupportedException("The key and modifiers do not form a valid key gesture.");
        }

        Key = key;
        Modifiers = modifiers;
        DisplayString = displayString;
    }

    /// <summary>Gets the user-facing gesture text.</summary>
    public string DisplayString { get; }

    /// <summary>Gets the physical key.</summary>
    public Key Key { get; }

    /// <summary>Gets the exact modifier combination.</summary>
    public ModifierKeys Modifiers { get; }

    /// <summary>Creates display text for a culture.</summary>
    /// <param name="culture">The target culture.</param>
    /// <returns>The explicit display string, or a portable modifier-and-key representation.</returns>
    public string GetDisplayStringForCulture(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        if (DisplayString.Length != 0)
        {
            return DisplayString;
        }

        var parts = new List<string>(ExpectedPartCapacity);
        AddModifier(parts, Modifiers, ModifierKeys.Control, "Ctrl");
        AddModifier(parts, Modifiers, ModifierKeys.Alt, "Alt");
        AddModifier(parts, Modifiers, ModifierKeys.Shift, "Shift");
        AddModifier(parts, Modifiers, ModifierKeys.Windows, "Windows");
        parts.Add(Key.ToString());
        return string.Join('+', parts);
    }

    /// <inheritdoc/>
    public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
    {
        ArgumentNullException.ThrowIfNull(targetElement);
        ArgumentNullException.ThrowIfNull(inputEventArgs);
        return inputEventArgs is KeyEventArgs keyEvent && keyEvent.Key == Key && keyEvent.Modifiers == Modifiers;
    }

    /// <summary>Checks the WPF shortcut restriction for ordinary alphanumeric keys.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifiers.</param>
    /// <returns>Whether the combination can be constructed publicly.</returns>
    internal static bool IsValid(Key key, ModifierKeys modifiers)
    {
        if (IsUnrestrictedKey(key))
        {
            return true;
        }

        return HasCommandModifier(modifiers) ? !IsCommandModifierKey(key) : !IsAlphanumericKey(key);
    }

    /// <summary>Checks for keys that WPF accepts without modifier restrictions.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key is a function or number-pad key.</returns>
    private static bool IsUnrestrictedKey(Key key) =>
        key is >= Key.F1 and <= Key.F24 or >= Key.NumPad0 and <= Key.Divide;

    /// <summary>Checks for modifiers that distinguish a command gesture from text input.</summary>
    /// <param name="modifiers">The modifiers.</param>
    /// <returns>Whether a command modifier is present.</returns>
    private static bool HasCommandModifier(ModifierKeys modifiers) =>
        (modifiers & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) != 0;

    /// <summary>Checks for keys that cannot themselves complete a command-modified gesture.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key is Control, Alt, or Windows.</returns>
    private static bool IsCommandModifierKey(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin;

    /// <summary>Checks for ordinary unmodified text keys.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key is an alphabetic or top-row numeric key.</returns>
    private static bool IsAlphanumericKey(Key key) =>
        key is >= Key.D0 and <= Key.D9 or >= Key.A and <= Key.Z;

    /// <summary>Adds display text when one modifier is present.</summary>
    /// <param name="values">The display parts.</param>
    /// <param name="actual">The held modifiers.</param>
    /// <param name="candidate">The modifier being checked.</param>
    /// <param name="text">The display text.</param>
    private static void AddModifier(List<string> values, ModifierKeys actual, ModifierKeys candidate, string text)
    {
        if ((actual & candidate) == 0)
        {
            return;
        }

        values.Add(text);
    }
}
