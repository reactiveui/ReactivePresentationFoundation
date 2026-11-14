// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Data;

/// <summary>Prepares default source conversion when a path's leaf type is resolved.</summary>
public sealed partial class BindingExpression
{
    /// <summary>The last declared source type used for converter selection.</summary>
    private Type? _defaultConverterSourceType;

    /// <summary>The selected default converter, or null when selection failed.</summary>
    private DefaultValueConverter.ConverterPlan? _defaultConverterPlan;

    /// <summary>Tracks a failed converter setup until the source type changes.</summary>
    private bool _failedConverterSetup;

    /// <summary>Installs the owning expression's optional source-type setup callback.</summary>
    private void ConfigureDefaultConverter()
    {
        _source.XmlTargetType = TargetProperty?.PropertyType;
        _source.PrepareValueType = PrepareDefaultConverter;
    }

    /// <summary>Selects the default converter before reading a resolved source member.</summary>
    /// <param name="sourceType">The declared source member type.</param>
    private void PrepareDefaultConverter(Type sourceType)
    {
        if (ParentBinding.Converter is not null || TargetProperty is null || ReferenceEquals(_defaultConverterSourceType, sourceType))
        {
            return;
        }

        _defaultConverterSourceType = sourceType;
        _defaultConverterPlan = null;
        _failedConverterSetup = true;
        var plan = DefaultValueConverter.GetPlan(sourceType, TargetProperty.PropertyType, WritesSource);
        if (!ReferenceEquals(_defaultConverterSourceType, sourceType) || IsDetached)
        {
            return;
        }

        _defaultConverterPlan = plan;
        _failedConverterSetup = false;
    }

    /// <summary>Converts with the source's retained default plan.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="targetType">The target type used when no declared plan is available.</param>
    /// <param name="culture">The requested culture.</param>
    /// <param name="back">Whether this is a target-to-source conversion.</param>
    /// <returns>The converted value or an unavailable sentinel.</returns>
    private object? ConvertWithDefaultPlan(object? value, Type targetType, CultureInfo culture, bool back)
    {
        if (ParentBinding.Converter is not null && value is not null)
        {
            return ConvertDynamically(value, targetType, culture, back);
        }

        if (_defaultConverterSourceType is null || ParentBinding.Converter is not null)
        {
            return back ? DefaultValueConverter.ConvertBack(value, targetType, culture) : DefaultValueConverter.Convert(value, targetType, culture);
        }

        return _defaultConverterPlan is null ? DependencyProperty.UnsetValue : _defaultConverterPlan.Convert(value, culture, back, Target);
    }
}
