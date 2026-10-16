// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Input;

#nullable disable

/// <summary>Converts keyboard modifier combinations to and from text.</summary>
public class ModifierKeysConverter : TypeConverter
{
    /// <summary>The canonical Windows modifier name.</summary>
    private const string WindowsName = "Windows";

    /// <summary>The canonical Shift modifier name.</summary>
    private const string ShiftName = "Shift";

    /// <summary>Determines whether all bits belong to defined keyboard modifiers.</summary>
    /// <param name="modifierKeys">The modifier combination to validate.</param>
    /// <returns>Whether the combination contains only defined modifier bits.</returns>
    public static bool IsDefinedModifierKeys(ModifierKeys modifierKeys) =>
        (modifierKeys & ~(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows | ModifierKeys.Shift)) == 0;

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType != typeof(string))
        {
            return false;
        }

        return context?.Instance is ModifierKeys modifiers && IsDefinedModifierKeys(modifiers);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter name.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter name.")]
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        if (source is not string text)
        {
            throw GetConvertFromException(source);
        }

        var modifiers = ModifierKeys.None;
        foreach (var token in text.Trim().Split('+'))
        {
            var modifier = token.AsSpan().Trim();
            if (modifier.IsEmpty)
            {
                break;
            }

            modifiers |= modifier switch
            {
                _ when modifier.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) => ModifierKeys.Control,
                _ when modifier.Equals("Control", StringComparison.OrdinalIgnoreCase) => ModifierKeys.Control,
                _ when modifier.Equals("Win", StringComparison.OrdinalIgnoreCase) => ModifierKeys.Windows,
                _ when modifier.Equals(WindowsName, StringComparison.OrdinalIgnoreCase) => ModifierKeys.Windows,
                _ when modifier.Equals("Alt", StringComparison.OrdinalIgnoreCase) => ModifierKeys.Alt,
                _ when modifier.Equals(ShiftName, StringComparison.OrdinalIgnoreCase) => ModifierKeys.Shift,
                _ => throw new NotSupportedException($"Unrecognized ModifierKeys '{modifier}'."),
            };
        }

        return modifiers;
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (destinationType != typeof(string))
        {
            throw GetConvertToException(value, destinationType);
        }

        var modifiers = (ModifierKeys)value;
        if (!IsDefinedModifierKeys(modifiers))
        {
            throw new InvalidEnumArgumentException(nameof(value), (int)modifiers, typeof(ModifierKeys));
        }

        return modifiers switch
        {
            ModifierKeys.None => string.Empty,
            ModifierKeys.Control => "Ctrl",
            ModifierKeys.Alt => "Alt",
            ModifierKeys.Shift => ShiftName,
            ModifierKeys.Windows => WindowsName,
            _ => ConvertMultipleModifiers(modifiers),
        };
    }

    /// <summary>Formats a combination in canonical modifier order.</summary>
    /// <param name="modifiers">The combination to format.</param>
    /// <returns>The joined modifier names.</returns>
    private static string ConvertMultipleModifiers(ModifierKeys modifiers)
    {
        Span<char> buffer = stackalloc char[22];
        var length = 0;
        if ((modifiers & ModifierKeys.Control) != 0)
        {
            Append("Ctrl", buffer, ref length);
        }

        if ((modifiers & ModifierKeys.Alt) != 0)
        {
            Append("Alt", buffer, ref length);
        }

        if ((modifiers & ModifierKeys.Windows) != 0)
        {
            Append(WindowsName, buffer, ref length);
        }

        if ((modifiers & ModifierKeys.Shift) != 0)
        {
            Append(ShiftName, buffer, ref length);
        }

        return new(buffer[..length]);
    }

    /// <summary>Appends a name and its preceding delimiter when needed.</summary>
    /// <param name="literal">The modifier name.</param>
    /// <param name="buffer">The output buffer.</param>
    /// <param name="length">The written character count.</param>
    private static void Append(string literal, Span<char> buffer, ref int length)
    {
        if (length > 0)
        {
            buffer[length] = '+';
            length++;
        }

        literal.AsSpan().CopyTo(buffer[length..]);
        length += literal.Length;
    }
}
