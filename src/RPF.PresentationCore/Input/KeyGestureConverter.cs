// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Command/KeyGestureConverter.cs.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Converts key gestures to and from their text form, such as Ctrl+A, through the key and modifier converters.</summary>
public class KeyGestureConverter : TypeConverter
{
    /// <summary>The character that separates a key gesture from its display string.</summary>
    internal const char DisplayStringSeparator = ',';

    /// <summary>The character that separates the modifiers from the key.</summary>
    private const char ModifiersDelimiter = '+';

    /// <summary>Converts key names.</summary>
    private static readonly KeyConverter KeyNames = new();

    /// <summary>Converts modifier names.</summary>
    private static readonly ModifierKeysConverter ModifierNames = new();

    /// <summary>Reports that text is the only source type that converts to a key gesture.</summary>
    /// <param name="context">The format context.</param>
    /// <param name="sourceType">The type to convert from.</param>
    /// <returns>Whether the source type is <see cref="string"/>.</returns>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <summary>Reports whether a key gesture converts to text; this is only the case for a defined gesture supplied through the context.</summary>
    /// <param name="context">The format context that carries the gesture to write.</param>
    /// <param name="destinationType">The type to convert to.</param>
    /// <returns>Whether the destination is text and the context instance is a key gesture with a defined key and defined modifiers.</returns>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType != typeof(string) || context?.Instance is not KeyGesture gesture)
        {
            return false;
        }

        return ModifierKeysConverter.IsDefinedModifierKeys(gesture.Modifiers) && IsDefinedKey(gesture.Key);
    }

    /// <summary>Parses the text of a key gesture, with an optional display string after a comma.</summary>
    /// <param name="context">The format context.</param>
    /// <param name="culture">The culture of the text.</param>
    /// <param name="value">The text to parse.</param>
    /// <returns>The key gesture.</returns>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is not string text)
        {
            throw GetConvertFromException(value);
        }

        var fullName = text.Trim();
        if (fullName.Length == 0)
        {
            return new KeyGesture(Key.None);
        }

        // Break apart the display string.
        var displayString = string.Empty;
        var index = fullName.IndexOf(DisplayStringSeparator, StringComparison.Ordinal);
        if (index >= 0)
        {
            displayString = fullName[(index + 1)..].Trim();
            fullName = fullName[..index].Trim();
        }

        // Break apart the modifiers and the key.
        var modifiersToken = string.Empty;
        var keyToken = fullName;
        index = fullName.LastIndexOf(ModifiersDelimiter);
        if (index >= 0)
        {
            modifiersToken = fullName[..index];
            keyToken = fullName[(index + 1)..];
        }

        var key = (Key)KeyNames.ConvertFrom(context, culture, keyToken);
        var modifiers = (ModifierKeys)ModifierNames.ConvertFrom(context, culture, modifiersToken);
        return new KeyGesture(key, modifiers, displayString);
    }

    /// <summary>Writes a key gesture as its text.</summary>
    /// <param name="context">The format context.</param>
    /// <param name="culture">The culture of the text.</param>
    /// <param name="value">The key gesture, or null for the empty text.</param>
    /// <param name="destinationType">The type to convert to.</param>
    /// <returns>The modifiers and key joined by a plus sign, followed by a comma and the display string when there is one.</returns>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (destinationType != typeof(string))
        {
            throw GetConvertToException(value, destinationType);
        }

        if (value is null)
        {
            return string.Empty;
        }

        if (value is not KeyGesture gesture)
        {
            throw GetConvertToException(value, destinationType);
        }

        return Format(context, culture, gesture);
    }

    /// <summary>Tests whether a key lies in the defined range, since any integer can be cast to the enumeration.</summary>
    /// <param name="key">The key to test.</param>
    /// <returns>Whether the key is defined.</returns>
    internal static bool IsDefinedKey(Key key) => key is >= Key.None and <= Key.OemClear;

    /// <summary>Writes the text of a gesture.</summary>
    /// <param name="context">The format context.</param>
    /// <param name="culture">The culture of the text.</param>
    /// <param name="gesture">The gesture to write.</param>
    /// <returns>The gesture text.</returns>
    private static string Format(ITypeDescriptorContext context, CultureInfo culture, KeyGesture gesture)
    {
        if (gesture.Key == Key.None)
        {
            return string.Empty;
        }

        var keyText = (string)KeyNames.ConvertTo(context, culture, gesture.Key, typeof(string));
        if (keyText.Length == 0)
        {
            return string.Empty;
        }

        var text = (string)ModifierNames.ConvertTo(context, culture, gesture.Modifiers, typeof(string));
        if (text.Length != 0)
        {
            text += ModifiersDelimiter;
        }

        text += keyText;
        return string.IsNullOrEmpty(gesture.DisplayString) ? text : text + DisplayStringSeparator + gesture.DisplayString;
    }
}

#nullable restore annotations
