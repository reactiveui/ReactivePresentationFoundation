// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Command/MouseGestureConverter.cs.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Converts mouse gestures to and from their text form, such as Shift+LeftDoubleClick, through the modifier and mouse action converters.</summary>
public class MouseGestureConverter : TypeConverter
{
    /// <summary>The character that separates the modifiers from the mouse action.</summary>
    private const char ModifiersDelimiter = '+';

    /// <summary>Converts mouse action names.</summary>
    private static readonly MouseActionConverter ActionNames = new();

    /// <summary>Converts modifier names.</summary>
    private static readonly ModifierKeysConverter ModifierNames = new();

    /// <summary>Reports that text is the only source type that converts to a mouse gesture.</summary>
    /// <param name="context">The format context.</param>
    /// <param name="sourceType">The type to convert from.</param>
    /// <returns>Whether the source type is <see cref="string"/>.</returns>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <summary>Reports whether a mouse gesture converts to text; this is only the case for a defined gesture supplied through the context.</summary>
    /// <param name="context">The format context that carries the gesture to write.</param>
    /// <param name="destinationType">The type to convert to.</param>
    /// <returns>Whether the destination is text and the context instance is a mouse gesture with a defined action and defined modifiers.</returns>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType != typeof(string) || context?.Instance is not MouseGesture gesture)
        {
            return false;
        }

        return ModifierKeysConverter.IsDefinedModifierKeys(gesture.Modifiers) && MouseActionConverter.IsDefinedMouseAction(gesture.MouseAction);
    }

    /// <summary>Parses the text of a mouse gesture.</summary>
    /// <param name="context">The format context.</param>
    /// <param name="culture">The culture of the text.</param>
    /// <param name="value">The text to parse.</param>
    /// <returns>The mouse gesture.</returns>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is not string text)
        {
            throw GetConvertFromException(value);
        }

        var fullName = text.Trim();
        if (fullName.Length == 0)
        {
            return new MouseGesture(MouseAction.None, ModifierKeys.None);
        }

        // Break apart the modifiers and the mouse action at the last delimiter.
        var modifiersToken = string.Empty;
        var actionToken = fullName;
        var index = fullName.LastIndexOf(ModifiersDelimiter);
        if (index >= 0)
        {
            modifiersToken = fullName[..index];
            actionToken = fullName[(index + 1)..];
        }

        var action = (MouseAction)ActionNames.ConvertFrom(context, culture, actionToken);
        var modifiers = modifiersToken.Length == 0 ? ModifierKeys.None : (ModifierKeys)ModifierNames.ConvertFrom(context, culture, modifiersToken);
        return new MouseGesture(action, modifiers);
    }

    /// <summary>Writes a mouse gesture as its text.</summary>
    /// <param name="context">The format context.</param>
    /// <param name="culture">The culture of the text.</param>
    /// <param name="value">The mouse gesture, or null for the empty text.</param>
    /// <param name="destinationType">The type to convert to.</param>
    /// <returns>The modifiers and the action, joined by a plus sign when there are modifiers.</returns>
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

        if (value is not MouseGesture gesture)
        {
            throw GetConvertToException(value, destinationType);
        }

        var text = (string)ModifierNames.ConvertTo(context, culture, gesture.Modifiers, typeof(string));
        if (text.Length != 0)
        {
            text += ModifiersDelimiter;
        }

        return text + (string)ActionNames.ConvertTo(context, culture, gesture.MouseAction, typeof(string));
    }
}

#nullable restore annotations
