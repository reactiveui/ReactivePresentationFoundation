// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using RPF.Core.CompiledBindings;

namespace RPF.CompiledBindings;

/// <summary>Shares typed value conversion between visual and raw local binding adapters.</summary>
/// <typeparam name="TValue">The statically selected source leaf type.</typeparam>
internal static class CompiledBindingValueAdapter<TValue>
{
    /// <summary>Applies conversion, null, formatting and fallback policies.</summary>
    /// <param name="binding">The retained definition.</param>
    /// <param name="target">The receiving object.</param>
    /// <param name="source">The available source result.</param>
    /// <param name="property">The receiving property.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>The proposed target value.</returns>
    internal static object? ConvertSourceValue(CompiledBinding<TValue> binding, DependencyObject target, CompiledBindingValue<TValue> source, DependencyProperty property, CultureInfo culture)
    {
        object? value = source.HasValue ? source.Value : DependencyProperty.UnsetValue;
        if (source.HasValue && binding.Converter is { } converter)
        {
            value = converter.Convert(value!, property.PropertyType, binding.ConverterParameter!, culture);
        }

        value = binding.ResolveTargetValue(value, property.PropertyType, culture, property, target);
        if (IsSentinel(value))
        {
            return value;
        }

        return CompiledBindingConversion.TryConvert(value, property.PropertyType, culture, out var converted)
            ? converted
            : ConvertFallback(binding, target, property, culture);
    }

    /// <summary>Resolves a valid fallback or the applicable metadata default.</summary>
    /// <param name="binding">The retained definition.</param>
    /// <param name="target">The receiving object.</param>
    /// <param name="property">The receiving property.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>A valid fallback value.</returns>
    internal static object? ConvertFallback(CompiledBinding<TValue> binding, DependencyObject target, DependencyProperty property, CultureInfo culture)
    {
        var fallback = binding.ResolveTargetValue(DependencyProperty.UnsetValue, property.PropertyType, culture, property, target);
        return CompiledBindingConversion.TryConvert(fallback, property.PropertyType, culture, out var converted) && property.IsValidValue(converted)
            ? converted
            : property.GetMetadata(target.GetType()).DefaultValue;
    }

    /// <summary>Converts the current effective target value to the source leaf type.</summary>
    /// <param name="binding">The retained definition.</param>
    /// <param name="target">The receiving object.</param>
    /// <param name="property">The receiving property.</param>
    /// <returns>A typed proposal or an unavailable result.</returns>
    internal static CompiledBindingValue<TValue> ReadTarget(CompiledBinding<TValue> binding, DependencyObject target, DependencyProperty property)
    {
        var value = target.GetValue(property);
        if (binding.Converter is { } converter)
        {
            value = converter.ConvertBack(value!, typeof(TValue), binding.ConverterParameter!, binding.ConverterCulture ?? CultureInfo.CurrentCulture);
        }
        else if (!CompiledBindingConversion.TryConvert(value, typeof(TValue), binding.ConverterCulture ?? CultureInfo.CurrentCulture, out value))
        {
            return default;
        }

        if (IsSentinel(value))
        {
            return default;
        }

        if (value is TValue typed)
        {
            return new(typed);
        }

        return value is null && default(TValue) is null ? new(default!) : default;
    }

    /// <summary>Recognizes values that decline a source or target transfer.</summary>
    /// <param name="value">The converted value.</param>
    /// <returns>Whether the result is a binding sentinel.</returns>
    private static bool IsSentinel(object? value) => ReferenceEquals(value, Binding.DoNothing) || ReferenceEquals(value, DependencyProperty.UnsetValue);
}
