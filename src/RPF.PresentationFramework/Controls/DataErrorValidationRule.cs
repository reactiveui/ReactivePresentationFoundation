// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Requests validation through a source object's <see cref="IDataErrorInfo"/> contract.</summary>
public sealed class DataErrorValidationRule : ValidationRule
{
    /// <summary>The shared rule used by <see cref="Binding.ValidatesOnDataErrors"/>.</summary>
    internal static readonly DataErrorValidationRule Instance = new();

    /// <summary>Initializes a new instance of the <see cref="DataErrorValidationRule"/> class.</summary>
    public DataErrorValidationRule()
        : base(ValidationStep.UpdatedValue, true)
    {
    }

    /// <inheritdoc/>
    public override ValidationResult Validate(object? value, Globalization.CultureInfo cultureInfo)
    {
        if (value is BindingGroup group)
        {
            var items = group.Items;
            for (var index = items.Count - 1; index >= 0; index--)
            {
                if (items[index] is not IDataErrorInfo dataError)
                {
                    continue;
                }

                var groupError = dataError.Error;
                if (!string.IsNullOrEmpty(groupError))
                {
                    return new(false, groupError);
                }
            }

            return ValidationResult.ValidResult;
        }

        var (item, propertyName) = value switch
        {
            BindingExpression expression => (expression.SourceItem, expression.SourcePropertyName),
            IDataErrorSource source => (source.DataErrorSourceItem, source.DataErrorSourcePropertyName),
            _ => throw new InvalidOperationException($"The validation rule '{this}' received an unexpected value '{value}'."),
        };
        if (item is not IDataErrorInfo dataErrors || string.IsNullOrEmpty(propertyName))
        {
            return ValidationResult.ValidResult;
        }

        string? error;
        try
        {
            error = dataErrors[propertyName];
        }
        catch (Exception exception) when (!BindingExpression.IsCriticalException(exception))
        {
            error = null;
        }

        return string.IsNullOrEmpty(error) ? ValidationResult.ValidResult : new(false, error);
    }
}
