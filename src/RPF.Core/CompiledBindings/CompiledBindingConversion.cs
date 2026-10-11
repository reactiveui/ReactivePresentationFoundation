// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Core.CompiledBindings;

/// <summary>Supplies native-safe scalar conversions without runtime property discovery.</summary>
public static class CompiledBindingConversion
{
    /// <summary>Converts assignable values and common scalar types.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="targetType">The statically selected destination type.</param>
    /// <param name="culture">The numeric and date conversion culture.</param>
    /// <param name="converted">The converted value.</param>
    /// <returns>Whether the destination accepts the result.</returns>
    public static bool TryConvert(object? value, Type targetType, CultureInfo culture, out object? converted)
    {
        ArgumentNullException.ThrowIfNull(targetType);
        ArgumentNullException.ThrowIfNull(culture);
        converted = null;
        var underlying = Nullable.GetUnderlyingType(targetType);
        if (value is null || (underlying is not null && value is string { Length: 0 }))
        {
            return !targetType.IsValueType || underlying is not null;
        }

        if (targetType.IsInstanceOfType(value))
        {
            converted = value;
            return true;
        }

        try
        {
            converted = ConvertScalar(value, underlying ?? targetType, culture);
            return converted is not null;
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Converts common scalar values without consulting a type converter.</summary>
    /// <param name="value">The non-null input.</param>
    /// <param name="targetType">The unwrapped destination type.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>The converted scalar, or null when unsupported.</returns>
    private static object? ConvertScalar(object value, Type targetType, CultureInfo culture)
    {
        if (targetType == typeof(string))
        {
            return value is IFormattable formattable ? formattable.ToString(null, culture) : value.ToString();
        }

        if (targetType.IsEnum)
        {
            return value is string text ? Enum.Parse(targetType, text, true) : Enum.ToObject(targetType, value);
        }

        if (value is string input && TryParseSpecial(input, targetType, culture, out var special))
        {
            return special;
        }

        return value is IConvertible ? Convert.ChangeType(value, targetType, culture) : null;
    }

    /// <summary>Parses scalar framework types that do not implement IConvertible.</summary>
    /// <param name="input">The textual input.</param>
    /// <param name="targetType">The destination type.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <param name="value">The parsed scalar.</param>
    /// <returns>Whether the type is supported.</returns>
    private static bool TryParseSpecial(string input, Type targetType, CultureInfo culture, out object? value)
    {
        value = null;
        if (targetType == typeof(Uri))
        {
            value = new Uri(input, UriKind.RelativeOrAbsolute);
        }
        else if (targetType == typeof(TimeSpan))
        {
            value = TimeSpan.Parse(input, culture);
        }
        else if (targetType == typeof(Guid))
        {
            value = Guid.Parse(input);
        }
        else if (targetType == typeof(DateTimeOffset))
        {
            value = DateTimeOffset.Parse(input, culture);
        }
        else if (targetType == typeof(DateOnly))
        {
            value = DateOnly.Parse(input, culture);
        }
        else if (targetType == typeof(TimeOnly))
        {
            value = TimeOnly.Parse(input, culture);
        }

        return value is not null;
    }
}
