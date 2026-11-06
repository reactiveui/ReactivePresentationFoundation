// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using SystemConvert = System.Convert;

namespace System.Windows.Data;

/// <summary>Provides WPF-compatible implicit conversion when a Binding has no application converter.</summary>
internal static partial class DefaultValueConverter
{
    /// <summary>The primitive types for which WPF delegates conversion to <see cref="SystemConvert"/>.</summary>
    private static readonly HashSet<Type> SystemConvertTypes =
    [
        typeof(string), typeof(int), typeof(long), typeof(float), typeof(double), typeof(decimal), typeof(bool),
        typeof(byte), typeof(short), typeof(uint), typeof(ulong), typeof(ushort), typeof(sbyte),
    ];

    /// <summary>The primitive targets to which WPF permits character conversion.</summary>
    private static readonly HashSet<Type> CharacterConvertTypes =
    [
        typeof(string), typeof(int), typeof(long), typeof(byte), typeof(short), typeof(uint), typeof(ulong), typeof(ushort), typeof(sbyte),
    ];

    /// <summary>Converts a binding value to the receiving property type.</summary>
    /// <param name="value">The source or target value.</param>
    /// <param name="targetType">The requested property type.</param>
    /// <param name="culture">The binding conversion culture.</param>
    /// <returns>The converted value, or <see cref="DependencyProperty.UnsetValue"/> when no conversion applies.</returns>
    internal static object? Convert(object? value, Type targetType, CultureInfo culture) =>
        ConvertCore(value, targetType, culture, tryParse: false);

    /// <summary>Converts a proposed target value back to its source property type.</summary>
    /// <param name="value">The proposed target value.</param>
    /// <param name="targetType">The source property type.</param>
    /// <param name="culture">The binding conversion culture.</param>
    /// <returns>The converted value, or <see cref="DependencyProperty.UnsetValue"/> when no conversion applies.</returns>
    internal static object? ConvertBack(object? value, Type targetType, CultureInfo culture) =>
        ConvertCore(value, targetType, culture, tryParse: true);

    /// <summary>Applies WPF's direction-aware default conversion pipeline.</summary>
    /// <param name="value">The source or target value.</param>
    /// <param name="targetType">The requested property type.</param>
    /// <param name="culture">The binding conversion culture.</param>
    /// <param name="tryParse">Whether primitive reverse conversion should prefer static Parse methods.</param>
    /// <returns>The converted value, or the unavailable sentinel.</returns>
    private static object? ConvertCore(object? value, Type targetType, CultureInfo culture, bool tryParse)
    {
        if (ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
        {
            return value;
        }

        var conversionType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (value is null)
        {
            return !conversionType.IsValueType || Nullable.GetUnderlyingType(targetType) is not null
                ? null
                : DependencyProperty.UnsetValue;
        }

        if (targetType.IsInstanceOfType(value) || conversionType.IsInstanceOfType(value) || conversionType == typeof(object))
        {
            return value;
        }

        try
        {
            return ConvertValue(value, conversionType, culture, tryParse);
        }
        catch (Exception exception) when (IsRecoverableConversionFailure(exception))
        {
            return DependencyProperty.UnsetValue;
        }
    }

    /// <summary>Distinguishes failed value conversions from missing application registration and critical failures.</summary>
    /// <param name="exception">The conversion failure.</param>
    /// <returns>Whether the binding should use its unavailable-value fallback.</returns>
    private static bool IsRecoverableConversionFailure(Exception exception) =>
        exception is not RPF.RuntimeTypeRegistrationException && !BindingExpression.IsCriticalException(exception);

    /// <summary>Applies enum, TypeConverter, and common convertible paths in WPF-compatible order.</summary>
    /// <param name="value">The non-null value.</param>
    /// <param name="targetType">The non-nullable target type.</param>
    /// <param name="culture">The binding conversion culture.</param>
    /// <param name="tryParse">Whether primitive reverse conversion should prefer static Parse methods.</param>
    /// <returns>The converted value or the unavailable sentinel.</returns>
    private static object? ConvertValue(object value, Type targetType, CultureInfo culture, bool tryParse)
    {
        var sourceType = value.GetType();
        if (CanUseSystemConvert(sourceType, targetType))
        {
            return tryParse && TryParse(value, targetType, culture, out var parsed)
                ? parsed
                : SystemConvert.ChangeType(value, targetType, culture);
        }

        return TryParse(value, targetType, culture, out var converted)
            ? converted
            : ConvertWithTypeConverters(value, targetType, culture);
    }

    /// <summary>Checks WPF's bounded primitive System.Convert table.</summary>
    /// <param name="sourceType">The runtime value type.</param>
    /// <param name="targetType">The requested type.</param>
    /// <returns>Whether System.Convert owns the conversion.</returns>
    private static bool CanUseSystemConvert(Type sourceType, Type targetType) => (sourceType, targetType) switch
    {
        _ when sourceType == typeof(DateTime) || targetType == typeof(DateTime) =>
            sourceType == typeof(string) || targetType == typeof(string),
        _ when sourceType == typeof(char) => CharacterConvertTypes.Contains(targetType),
        _ when targetType == typeof(char) => CharacterConvertTypes.Contains(sourceType),
        _ => SystemConvertTypes.Contains(sourceType) && SystemConvertTypes.Contains(targetType),
    };

    /// <summary>Tries static Parse before TypeConverter in both directions and System.Convert in reverse.</summary>
    /// <param name="value">The proposed string value.</param>
    /// <param name="targetType">The requested source type.</param>
    /// <param name="culture">The binding culture.</param>
    /// <param name="result">The parsed result when a compatible Parse overload succeeds.</param>
    /// <returns>Whether parsing succeeded.</returns>
    private static bool TryParse(object value, Type targetType, CultureInfo culture, out object? result)
    {
        result = null;
        if (value is not string text)
        {
            return false;
        }

        return RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled
            ? TryParseWithReflection(text, targetType, culture, out result)
            : TryParseRegistered(text, RPF.RuntimeTypeRegistry.GetParsingType(targetType), culture, out result);
    }

    /// <summary>Preserves unrestricted Parse lookup for ordinary runtime binding targets.</summary>
    /// <param name="text">The proposed string value.</param>
    /// <param name="targetType">The requested source type.</param>
    /// <param name="culture">The binding culture.</param>
    /// <param name="result">The parsed result when an overload succeeds.</param>
    /// <returns>Whether parsing succeeded.</returns>
    [RequiresUnreferencedCode("Runtime binding types require their public Parse methods to be preserved. Native AOT uses registered types instead.")]
    private static bool TryParseWithReflection(string text, Type targetType, CultureInfo culture, out object? result) =>
        TryParseRegistered(text, targetType, culture, out result);

    /// <summary>Tries preserved Parse overloads in WPF order, retaining converter fallback after invocation failure.</summary>
    /// <param name="text">The proposed string value.</param>
    /// <param name="targetType">The requested source type with preserved public methods.</param>
    /// <param name="culture">The binding culture.</param>
    /// <param name="result">The parsed result when an overload succeeds.</param>
    /// <returns>Whether parsing succeeded.</returns>
    private static bool TryParseRegistered(
        string text,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] Type targetType,
        CultureInfo culture,
        out object? result)
    {
        result = null;
        var signatures = new (Type[] Types, object?[] Arguments)[]
        {
            ([typeof(string), typeof(NumberStyles), typeof(IFormatProvider)], [text, NumberStyles.Any, culture]),
            ([typeof(string), typeof(IFormatProvider)], [text, culture]),
            ([typeof(string)], [text]),
        };
        foreach (var signature in signatures)
        {
            var parse = targetType.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, null, signature.Types, null);
            if (parse is null)
            {
                continue;
            }

            try
            {
                result = parse.Invoke(null, signature.Arguments);
                return true;
            }
            catch (TargetInvocationException)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>Uses source, target, and common convertible contracts after built-in special cases.</summary>
    /// <param name="value">The non-null value.</param>
    /// <param name="targetType">The non-nullable target type.</param>
    /// <param name="culture">The binding conversion culture.</param>
    /// <returns>The converted value or the unavailable sentinel.</returns>
    private static object? ConvertWithTypeConverters(object value, Type targetType, CultureInfo culture)
    {
        var sourceType = value.GetType();
        var sourceConverter = RPF.RuntimeTypeRegistry.GetConverter(sourceType);
        if (sourceConverter.CanConvertTo(targetType))
        {
            return sourceConverter.ConvertTo(null, culture, value, targetType);
        }

        var targetConverter = RPF.RuntimeTypeRegistry.GetConverter(targetType);
        return targetConverter.CanConvertFrom(sourceType)
            ? targetConverter.ConvertFrom(null, culture, value)
            : DependencyProperty.UnsetValue;
    }
}
