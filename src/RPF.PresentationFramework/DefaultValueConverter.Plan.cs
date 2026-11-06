// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Threading;

namespace System.Windows.Data;

/// <summary>Prepares and retains default conversion choices for a dispatcher.</summary>
internal static partial class DefaultValueConverter
{
    /// <summary>Retains each dispatcher's successful converter choices without rooting the dispatcher.</summary>
    private static readonly ConditionalWeakTable<Dispatcher, Dictionary<(Type Source, Type Target, bool Reflective), ConverterPlan>> Plans = new();

    /// <summary>Gets or creates WPF's default converter selection for a source and target type.</summary>
    /// <param name="sourceType">The declared source type.</param>
    /// <param name="targetType">The target dependency-property type.</param>
    /// <param name="reflective">Whether source updates are required.</param>
    /// <returns>The retained converter choice, or null if no conversion exists.</returns>
    internal static ConverterPlan? GetPlan(Type sourceType, Type targetType, bool reflective)
    {
        var cache = Plans.GetValue(Dispatcher.CurrentDispatcher, static _ => []);
        var key = (sourceType, targetType, reflective);
        if (cache.TryGetValue(key, out var plan))
        {
            return plan;
        }

        plan = CreatePlan(sourceType, targetType, reflective);
        if (plan is not null)
        {
            cache.Add(key, plan);
        }

        return plan;
    }

    /// <summary>Selects the conversion strategy before the source getter is called.</summary>
    /// <param name="sourceType">The declared source type.</param>
    /// <param name="targetType">The target type.</param>
    /// <param name="reflective">Whether source updates are required.</param>
    /// <returns>The converter choice, or null when no converter is suitable.</returns>
    private static ConverterPlan? CreatePlan(Type sourceType, Type targetType, bool reflective)
    {
        if (sourceType == targetType || (!reflective && targetType.IsAssignableFrom(sourceType)))
        {
            return new(null, sourceType, targetType, false, false, false);
        }

        return UsesIntrinsicPlan(sourceType, targetType)
            ? new(null, sourceType, targetType, false, true, true)
            : CreateNonIntrinsicPlan(sourceType, targetType, reflective);
    }

    /// <summary>Checks the converter-free object and primitive strategies.</summary>
    /// <param name="source">The source type.</param>
    /// <param name="target">The target type.</param>
    /// <returns>Whether the pair uses an intrinsic conversion.</returns>
    private static bool UsesIntrinsicPlan(Type source, Type target) =>
        source == typeof(object) || target == typeof(object) || CanUseSystemConvert(source, target);

    /// <summary>Resolves nullable and list-source cases before checking converters.</summary>
    /// <param name="sourceType">The source type.</param>
    /// <param name="targetType">The target type.</param>
    /// <param name="reflective">Whether reverse conversion is required.</param>
    /// <returns>The converter choice, if one exists.</returns>
    private static ConverterPlan? CreateNonIntrinsicPlan(Type sourceType, Type targetType, bool reflective)
    {
        var source = Nullable.GetUnderlyingType(sourceType) ?? sourceType;
        var target = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (source != sourceType || target != targetType)
        {
            return CreatePlan(source, target, reflective);
        }

        if (typeof(IListSource).IsAssignableFrom(source) && target.IsAssignableFrom(typeof(IList)))
        {
            return new(null, source, target, false, true, true, listSource: true);
        }

        return source.IsInterface || target.IsInterface
            ? new(null, source, target, false, true, true)
            : SelectTypeConverter(source, target, reflective);
    }

    /// <summary>Selects source or target TypeConverter in WPF's capability-query order.</summary>
    /// <param name="source">The nonnullable source type.</param>
    /// <param name="target">The nonnullable target type.</param>
    /// <param name="reflective">Whether reverse conversion is required.</param>
    /// <returns>The converter choice, or null when neither converter is suitable.</returns>
    private static ConverterPlan? SelectTypeConverter(Type source, Type target, bool reflective)
    {
        var converter = RPF.RuntimeTypeRegistry.GetConverter(source);
        var canTo = converter.CanConvertTo(target);
        var canFrom = converter.CanConvertFrom(target);
        if (CanSelectConverter(source, target, reflective, canTo, canFrom))
        {
            return new(converter, source, target, true, canTo, canFrom);
        }

        converter = RPF.RuntimeTypeRegistry.GetConverter(target);
        canTo = converter.CanConvertTo(source);
        canFrom = converter.CanConvertFrom(source);
        return CanSelectConverter(source, target, reflective, canFrom, canTo)
            ? new(converter, source, target, false, canFrom, canTo)
            : null;
    }

    /// <summary>Checks whether the selected converter supports all required directions.</summary>
    /// <param name="source">The source type.</param>
    /// <param name="target">The target type.</param>
    /// <param name="reflective">Whether reverse conversion is required.</param>
    /// <param name="forward">Whether conversion to the target is supported.</param>
    /// <param name="reverse">Whether conversion to the source is supported.</param>
    /// <returns>Whether the choice is usable.</returns>
    private static bool CanSelectConverter(Type source, Type target, bool reflective, bool forward, bool reverse) =>
        (forward || target.IsAssignableFrom(source)) && (!reflective || reverse || source.IsAssignableFrom(target));

    /// <summary>Stores the selected conversion direction and the exact converter instance.</summary>
    /// <param name="converter">The selected type converter, or null for an intrinsic route.</param>
    /// <param name="sourceType">The source type.</param>
    /// <param name="targetType">The target type.</param>
    /// <param name="sourceConverter">Whether the converter belongs to the source type.</param>
    /// <param name="forward">Whether the converter can convert forward.</param>
    /// <param name="reverse">Whether the converter can convert backward.</param>
    /// <param name="listSource">Whether conversion uses the IListSource strategy.</param>
    internal sealed class ConverterPlan(TypeConverter? converter, Type sourceType, Type targetType, bool sourceConverter, bool forward, bool reverse, bool listSource = false)
    {
        /// <summary>Converts a value using the retained direction and converter.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="culture">The requested culture.</param>
        /// <param name="back">Whether conversion is target-to-source.</param>
        /// <returns>The converted value or unavailable sentinel.</returns>
        internal object? Convert(object? value, CultureInfo culture, bool back)
        {
            if (ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
            {
                return value;
            }

            if (listSource)
            {
                return back ? null : ConvertListSource(value);
            }

            var destination = back ? sourceType : targetType;
            if (converter is null)
            {
                return back ? ConvertBack(value, destination, culture) : DefaultValueConverter.Convert(value, destination, culture);
            }

            var canConvert = back ? reverse : forward;
            return canConvert ? ConvertWithSelectedConverter(value, destination, culture, back) : AssignOrUnset(value, destination);
        }

        /// <summary>Gets the list while preserving binding conversion failure semantics.</summary>
        /// <param name="value">The list source value.</param>
        /// <returns>The list, null, or the unavailable sentinel after a recoverable failure.</returns>
        private static object? ConvertListSource(object? value)
        {
            try
            {
                return (value as IListSource)?.GetList();
            }
            catch (Exception exception) when (!BindingExpression.IsCriticalException(exception))
            {
                return DependencyProperty.UnsetValue;
            }
        }

        /// <summary>Returns an assignable value when a conversion direction is unnecessary.</summary>
        /// <param name="value">The source value.</param>
        /// <param name="destination">The destination type.</param>
        /// <returns>The assignable value or unavailable sentinel.</returns>
        private static object? AssignOrUnset(object? value, Type destination)
        {
            if (value is null)
            {
                return !destination.IsValueType ? null : DependencyProperty.UnsetValue;
            }

            return destination.IsInstanceOfType(value) ? value : DependencyProperty.UnsetValue;
        }

        /// <summary>Invokes the selected converter after the optional parse path.</summary>
        /// <param name="value">The source value.</param>
        /// <param name="destination">The destination type.</param>
        /// <param name="culture">The requested culture.</param>
        /// <param name="back">Whether conversion is target-to-source.</param>
        /// <returns>The converted value or unavailable sentinel.</returns>
        private object? ConvertWithSelectedConverter(object? value, Type destination, CultureInfo culture, bool back)
        {
            try
            {
                if (value is not null && TryParse(value, destination, culture, out var parsed))
                {
                    return parsed;
                }

                return sourceConverter != back
                    ? converter!.ConvertTo(null, culture, value, destination)
                    : converter!.ConvertFrom(null, culture, value!);
            }
            catch (Exception exception) when (IsRecoverableConversionFailure(exception))
            {
                return DependencyProperty.UnsetValue;
            }
        }
    }
}
