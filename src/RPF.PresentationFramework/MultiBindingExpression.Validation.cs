// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/MultiBindingExpression.cs.
using System.Windows.Controls;

namespace System.Windows.Data;

/// <content>Runs the validation rules of the multi-binding at each source-update stage.</content>
public sealed partial class MultiBindingExpression
{
    /// <summary>Runs the rules of the multi-binding for one source-update stage.</summary>
    /// <param name="value">The target value for the raw stage, the child values for the later stages.</param>
    /// <param name="step">The validation stage.</param>
    /// <returns>Whether every applicable rule accepted the value.</returns>
    private bool ValidateRules(object? value, ValidationStep step)
    {
        var recoveredError = GetStageError(step);
        foreach (var rule in ParentMultiBinding.ValidationRules)
        {
            if (rule.ValidationStep == step && !ValidateRule(rule, value))
            {
                return false;
            }
        }

        if (ReferenceEquals(ValidationError, recoveredError))
        {
            UpdateValidationError(null);
        }

        return !IsDetached;
    }

    /// <summary>Finds the error that an earlier run of the same stage published.</summary>
    /// <param name="step">The stage about to be validated again.</param>
    /// <returns>The error that a successful run retires, or null.</returns>
    private ValidationError? GetStageError(ValidationStep step)
    {
        var error = ValidationError;
        return error?.RuleInError.ValidationStep == step &&
            !ReferenceEquals(error.RuleInError, DataErrorValidationRule.Instance) &&
            !ReferenceEquals(error.RuleInError, NotifyDataErrorValidationRule.Instance)
            ? error
            : null;
    }

    /// <summary>Runs one rule and publishes its failure.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="value">The value to validate.</param>
    /// <returns>Whether the rule accepted the value.</returns>
    private bool ValidateRule(ValidationRule rule, object? value)
    {
        var result = rule.Validate(value, ParentMultiBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture, this)
            ?? throw new InvalidOperationException("A validation rule returned null.");
        if (IsDetached)
        {
            return false;
        }

        if (result.IsValid)
        {
            return true;
        }

        UpdateValidationError(new(rule, this, result.ErrorContent, null));
        return false;
    }
}
