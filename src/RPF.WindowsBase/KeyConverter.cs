// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Input;

#nullable disable annotations
/// <summary>Converts keyboard keys to and from strings.</summary>
public class KeyConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(string) && context?.Instance is not null && IsDefinedKey((Key)context.Instance);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF parameter name source.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Preserve the canonical WPF parameter name source.")]
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        if (source is not string text)
        {
            throw GetConvertFromException(source);
        }

        return GetKeyFromString(text.AsSpan().Trim());
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is null || destinationType != typeof(string))
        {
            throw GetConvertToException(value, destinationType);
        }

        var key = (Key)value;
        return key switch
        {
            Key.None => string.Empty,
            >= Key.D0 and <= Key.D9 => ((char)(key - Key.D0 + '0')).ToString(),
            >= Key.A and <= Key.Z => ((char)(key - Key.A + 'A')).ToString(),
            Key.Back => "Backspace",
            Key.LineFeed => "Clear",
            Key.Escape => "Esc",
            _ when IsDefinedKey(key) => key.ToString(),
            _ => throw GetConvertToException(value, destinationType),
        };
    }

    /// <summary>Parses the key token and its customary aliases.</summary>
    /// <param name="token">The trimmed key name.</param>
    /// <returns>The corresponding key.</returns>
    private static Key GetKeyFromString(ReadOnlySpan<char> token)
    {
        if (token.IsEmpty)
        {
            return Key.None;
        }

        return token.Length == 1 && char.IsLetterOrDigit(token[0])
            ? GetCharacterKey(token[0])
            : GetNamedKey(token);
    }

    /// <summary>Converts a single letter or digit.</summary>
    /// <param name="character">The character to convert.</param>
    /// <returns>The corresponding key.</returns>
    private static Key GetCharacterKey(char character)
    {
        if (char.IsAsciiDigit(character))
        {
            return Key.D0 + character - '0';
        }

        if (char.IsAsciiLetter(character))
        {
            return Key.A + char.ToUpperInvariant(character) - 'A';
        }

        throw new ArgumentException($"Cannot convert string value '{character}' to type 'System.Windows.Input.Key'.");
    }

    /// <summary>Parses named keys and customary aliases.</summary>
    /// <param name="token">The trimmed key name.</param>
    /// <returns>The corresponding key.</returns>
    private static Key GetNamedKey(ReadOnlySpan<char> token)
    {
        return token.ToString().ToUpperInvariant() switch
        {
            "BS" or "BKSP" or "BACKSPACE" => Key.Back,
            "ALT" => Key.LeftAlt,
            "DEL" => Key.Delete,
            "ESC" => Key.Escape,
            "INS" => Key.Insert,
            "WIN" or "WINDOWS" or "LEFTWINDOWS" => Key.LWin,
            "CTRL" or "CONTROL" => Key.LeftCtrl,
            "PGDN" => Key.PageDown,
            "PGUP" => Key.PageUp,
            "PIPE" => Key.OemPipe,
            "PLUS" => Key.OemPlus,
            "BREAK" => Key.Cancel,
            "COMMA" => Key.OemComma,
            "ENTER" => Key.Return,
            "MINUS" => Key.OemMinus,
            "PRTSC" => Key.PrintScreen,
            "SHIFT" => Key.LeftShift,
            "TILDE" => Key.OemTilde,
            "FINISH" => Key.OemFinish,
            "PERIOD" => Key.OemPeriod,
            "QUOTES" => Key.OemQuotes,
            "QUESTION" => Key.OemQuestion,
            "BACKSLASH" => Key.OemBackslash,
            "SEMICOLON" => Key.OemSemicolon,
            "APPLICATION" => Key.Apps,
            "OPENBRACKETS" => Key.OemOpenBrackets,
            "RIGHTWINDOWS" => Key.RWin,
            "CLOSEBRACKETS" => Key.OemCloseBrackets,
            _ => Enum.Parse<Key>(token, ignoreCase: true),
        };
    }

    /// <summary>Tests the contiguous range of defined key values.</summary>
    /// <param name="key">The key to test.</param>
    /// <returns>Whether the value is defined.</returns>
    private static bool IsDefinedKey(Key key) => key is >= Key.None and <= Key.DeadCharProcessed;
}
#nullable restore annotations
