// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Data;

/// <summary>Provides implicit conversion after an application binding converter.</summary>
public sealed partial class BindingExpression
{
    /// <summary>The lazily created dynamic converter shared by both transfer directions.</summary>
    private DynamicConverter? _dynamicConverter;

    /// <summary>The exception escaping initial dynamic converter construction.</summary>
    private Exception? _dynamicSetupFailure;

    /// <summary>Retains the visual attachment when initial dynamic converter selection fails.</summary>
    /// <param name="request">The initial value request.</param>
    /// <param name="sourceRead">The source read's publication authority.</param>
    /// <param name="initialized">Whether the binding was already initialized.</param>
    private void CompleteRefreshWithDynamicFailureRetention(ulong request, (bool Current, ulong Revision) sourceRead, bool initialized)
    {
        try
        {
            CompleteInitialAwareRefresh(request, sourceRead, initialized);
        }
        catch (Exception exception) when (!initialized && CanRetainInitialConverterFailure() && ReferenceEquals(_dynamicSetupFailure, exception))
        {
            RetainFailedVisualGetter(request, sourceRead.Revision);
            throw;
        }
    }

    /// <summary>Converts an incompatible application-converter result using its runtime type.</summary>
    /// <param name="value">The non-null application-converter result.</param>
    /// <param name="destination">The source or target type requested by the transfer.</param>
    /// <param name="culture">The binding culture.</param>
    /// <param name="back">Whether conversion is target-to-source.</param>
    /// <returns>The converted value or unavailable sentinel.</returns>
    private object? ConvertDynamically(object value, Type destination, CultureInfo culture, bool back)
    {
        var dynamic = EnsureDynamicConverter();
        try
        {
            return dynamic.Convert(value, destination, culture, back, Target);
        }
        catch (Exception exception) when (exception is not RPF.RuntimeTypeRegistrationException && !IsCriticalException(exception))
        {
            if (back)
            {
                PublishExceptionValidationError(exception);
            }

            return DependencyProperty.UnsetValue;
        }
    }

    /// <summary>Creates the dynamic converter when an incompatible user result requires it.</summary>
    /// <returns>The retained dynamic converter.</returns>
    private DynamicConverter EnsureDynamicConverter() =>
        _dynamicConverter ?? CreateDynamicConverter(TargetProperty?.PropertyType ?? GetClrProperty().PropertyType);

    /// <summary>Creates the dynamic converter while tracking its initial selection boundary.</summary>
    /// <param name="targetType">The declared target type.</param>
    /// <returns>The newly retained converter.</returns>
    private DynamicConverter CreateDynamicConverter(Type targetType)
    {
        _dynamicSetupFailure = null;
        try
        {
            return _dynamicConverter = new(_source.ValueType, targetType, WritesSource);
        }
        catch (Exception exception)
        {
            _dynamicSetupFailure = exception;
            throw;
        }
    }

    /// <summary>Retains the last runtime type pair and its dispatcher-cached converter plan.</summary>
    private sealed class DynamicConverter
    {
        /// <summary>Whether the converter must support source updates.</summary>
        private readonly bool _reflective;

        /// <summary>The source type of the last conversion.</summary>
        private Type? _sourceType;

        /// <summary>The target type of the last conversion.</summary>
        private Type? _targetType;

        /// <summary>The selected converter, or null when the type pair has no converter.</summary>
        private DefaultValueConverter.ConverterPlan? _plan;

        /// <summary>Initializes a new instance of the <see cref="DynamicConverter"/> class.</summary>
        /// <param name="sourceType">The declared source type.</param>
        /// <param name="targetType">The declared target type.</param>
        /// <param name="reflective">Whether source updates are supported.</param>
        internal DynamicConverter(Type sourceType, Type targetType, bool reflective)
        {
            _reflective = reflective;
            EnsureConverter(sourceType, targetType);
        }

        /// <summary>Converts one non-null value with a plan selected for its runtime type.</summary>
        /// <param name="value">The application-converter result.</param>
        /// <param name="destination">The requested destination type.</param>
        /// <param name="culture">The binding culture.</param>
        /// <param name="back">Whether conversion is target-to-source.</param>
        /// <param name="target">The binding target supplying the converter context.</param>
        /// <returns>The converted value or unavailable sentinel.</returns>
        internal object? Convert(object value, Type destination, CultureInfo culture, bool back, DependencyObject target)
        {
            var runtimeType = value.GetType();
            EnsureConverter(back ? destination : runtimeType, back ? runtimeType : destination);
            return _plan is { } plan ? plan.Convert(value, culture, back, target) : DependencyProperty.UnsetValue;
        }

        /// <summary>Updates the retained plan only after a successful selection attempt.</summary>
        /// <param name="sourceType">The source type for this pair.</param>
        /// <param name="targetType">The target type for this pair.</param>
        private void EnsureConverter(Type sourceType, Type targetType)
        {
            if (ReferenceEquals(_sourceType, sourceType) && ReferenceEquals(_targetType, targetType))
            {
                return;
            }

            _plan = DefaultValueConverter.GetPlan(sourceType, targetType, _reflective);
            _sourceType = sourceType;
            _targetType = targetType;
        }
    }
}
