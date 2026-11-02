// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Globalization;

namespace System.Windows.Input;

/// <summary>Reads and writes the text form of key and mouse gestures, such as Ctrl+Shift+A.</summary>
internal static class GestureText
{
    /// <summary>The number of parts a gesture text is expected to have, which is a modifier, a modifier, a modifier, and a key.</summary>
    private const int ExpectedPartCount = 5;

    /// <summary>The character that separates the modifiers from the key or mouse action.</summary>
    private const char Separator = '+';

    /// <summary>Parses the text of a key gesture. Empty text, or text that ends with a separator, has no key.</summary>
    /// <param name="text">The gesture text.</param>
    /// <returns>The key gesture.</returns>
    internal static KeyGesture ParseKeyGesture(string text)
    {
        var parts = text.Split(Separator);
        return new(ParseKey(parts[^1].Trim()), ParseModifiers(parts));
    }

    /// <summary>Parses the text of a mouse gesture. Empty text, or text that ends with a separator, has no action.</summary>
    /// <param name="text">The gesture text.</param>
    /// <returns>The mouse gesture.</returns>
    internal static MouseGesture ParseMouseGesture(string text)
    {
        var parts = text.Split(Separator);
        return new(ParseMouseAction(parts[^1].Trim()), ParseModifiers(parts));
    }

    /// <summary>Writes a key gesture as its text, such as Ctrl+A. A gesture with neither a key nor a modifier is empty.</summary>
    /// <param name="gesture">The gesture to write.</param>
    /// <param name="culture">The culture of the display text.</param>
    /// <returns>The gesture text.</returns>
    internal static string FormatKeyGesture(KeyGesture gesture, CultureInfo culture)
    {
        return gesture.Key == Key.None && gesture.Modifiers == ModifierKeys.None
            ? string.Empty
            : gesture.GetDisplayStringForCulture(culture);
    }

    /// <summary>Writes a mouse gesture as its text, such as Ctrl+LeftDoubleClick. A gesture with no action omits it.</summary>
    /// <param name="gesture">The gesture to write.</param>
    /// <returns>The gesture text.</returns>
    internal static string FormatMouseGesture(MouseGesture gesture)
    {
        var parts = new List<string>(ExpectedPartCount);
        AddModifier(parts, gesture.Modifiers, ModifierKeys.Control, "Ctrl");
        AddModifier(parts, gesture.Modifiers, ModifierKeys.Alt, "Alt");
        AddModifier(parts, gesture.Modifiers, ModifierKeys.Shift, "Shift");
        AddModifier(parts, gesture.Modifiers, ModifierKeys.Windows, "Windows");
        if (gesture.MouseAction != MouseAction.None)
        {
            parts.Add(gesture.MouseAction.ToString());
        }

        return string.Join(Separator, parts);
    }

    /// <summary>Reads the modifiers that precede the last part of a gesture text.</summary>
    /// <param name="parts">The parts of the gesture text, split on the separator.</param>
    /// <returns>The modifiers.</returns>
    private static ModifierKeys ParseModifiers(string[] parts)
    {
        var modifiers = ModifierKeys.None;
        for (var index = 0; index < parts.Length - 1; index++)
        {
            modifiers |= ParseModifier(parts[index].Trim());
        }

        return modifiers;
    }

    /// <summary>Reads a modifier name, ignoring case.</summary>
    /// <param name="name">The modifier name.</param>
    /// <returns>The modifier.</returns>
    private static ModifierKeys ParseModifier(string name) => name.ToUpperInvariant() switch
    {
        "CTRL" or "CONTROL" => ModifierKeys.Control,
        "ALT" => ModifierKeys.Alt,
        "SHIFT" => ModifierKeys.Shift,
        "WINDOWS" => ModifierKeys.Windows,
        _ => throw new NotSupportedException($"'{name}' is not a valid modifier."),
    };

    /// <summary>Reads a key name, ignoring case. An empty name is the key none.</summary>
    /// <param name="name">The key name.</param>
    /// <returns>The key.</returns>
    private static Key ParseKey(string name)
    {
        if (name.Length == 0)
        {
            return Key.None;
        }

        if (!Enum.TryParse(name, true, out Key key) || !Enum.IsDefined(key))
        {
            throw new ArgumentException($"'{name}' is not a valid key.", nameof(name));
        }

        return key;
    }

    /// <summary>Reads a mouse action name, ignoring case. An empty name is the action none.</summary>
    /// <param name="name">The mouse action name.</param>
    /// <returns>The mouse action.</returns>
    private static MouseAction ParseMouseAction(string name)
    {
        if (name.Length == 0)
        {
            return MouseAction.None;
        }

        if (!Enum.TryParse(name, true, out MouseAction action) || !Enum.IsDefined(action))
        {
            throw new NotSupportedException($"'{name}' is not a valid mouse action.");
        }

        return action;
    }

    /// <summary>Adds a modifier's name when the modifiers include it.</summary>
    /// <param name="parts">The parts being written.</param>
    /// <param name="modifiers">The modifiers of the gesture.</param>
    /// <param name="modifier">The modifier to check for.</param>
    /// <param name="name">The name written for the modifier.</param>
    private static void AddModifier(List<string> parts, ModifierKeys modifiers, ModifierKeys modifier, string name)
    {
        if ((modifiers & modifier) == 0)
        {
            return;
        }

        parts.Add(name);
    }
}
