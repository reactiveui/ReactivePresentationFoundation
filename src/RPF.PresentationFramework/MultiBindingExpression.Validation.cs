// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/MultiBindingExpression.cs.
using System.Windows.Controls;

namespace System.Windows.Data;

/// <content>Runs the validation rules of the multi-binding and of its children at each source-update stage.</content>
public sealed partial class MultiBindingExpression
{
    /// <summary>Gets the error of this expression, or else the first error of a child expression.</summary>
    public override ValidationError? ValidationError
    {
        get => OwnValidationError ?? FirstChildError();
    }

    /// <summary>Gets whether this expression or one of its children has a validation error, which also decides HasError.</summary>
    public override bool HasValidationError => base.HasValidationError || AnyChildHasValidationError();

    /// <inheritdoc/>
    internal override bool ValidateWithoutUpdateCore()
    {
        if (IsDetached || !IsDirtyCore || !WritesSource || !EnsureChildren())
        {
            return true;
        }

        return TrySplitTarget(out var values) && values is not null && !IsDetached && ValidateChildrenWithoutUpdate(values);
    }

    /// <summary>Runs the rules of the multi-binding, then those of its children, for one source-update stage.</summary>
    /// <param name="value">The target value for the raw stage, the child values for the later stages.</param>
    /// <param name="step">The validation stage.</param>
    /// <returns>Whether every applicable rule of the multi-binding accepted the value.</returns>
    private bool ValidateRules(object? value, ValidationStep step)
    {
        var result = ValidateOwnRules(value, step);
        if (step != ValidationStep.RawProposedValue && value is object?[] values && !IsDetached)
        {
            ValidateChildren(values, step);
        }

        return result && !IsDetached;
    }

    /// <summary>Runs the raw and converted rules of every child on its part of an edit.</summary>
    /// <param name="values">The ordered child values of the reverse converter.</param>
    /// <returns>Whether every child accepted its part.</returns>
    private bool ValidateChildrenWithoutUpdate(object?[] values)
    {
        var result = true;
        var count = Math.Min(values.Length, _children.Length);
        for (var index = 0; index < count && !IsDetached; index++)
        {
            result &= _children[index].ValidateWithoutUpdate(values[index]);
        }

        return result && !IsDetached;
    }

    /// <summary>Finds the first error of a child expression.</summary>
    /// <returns>The error, or null.</returns>
    private ValidationError? FirstChildError()
    {
        foreach (var child in _children)
        {
            if (child.Expression.OwnValidationError is { } error)
            {
                return error;
            }
        }

        return null;
    }

    /// <summary>Checks whether any child expression has a validation error.</summary>
    /// <returns>Whether a child has an error.</returns>
    private bool AnyChildHasValidationError()
    {
        foreach (var child in _children)
        {
            if (child.Expression.HasValidationError)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Validates each child value; a child that fails does not fail the multi-binding but its value is not written.</summary>
    /// <param name="values">The ordered child values, where an invalid value is replaced by the unavailable sentinel.</param>
    /// <param name="step">The validation stage.</param>
    private void ValidateChildren(object?[] values, ValidationStep step)
    {
        var count = Math.Min(values.Length, _children.Length);
        for (var index = 0; index < count && !IsDetached; index++)
        {
            var value = values[index];
            if (ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
            {
                continue;
            }

            if (!_children[index].ValidateStep(value, step))
            {
                values[index] = DependencyProperty.UnsetValue;
            }
        }
    }

    /// <summary>Runs the rules of the multi-binding for one source-update stage.</summary>
    /// <param name="value">The target value for the raw stage, the child values for the later stages.</param>
    /// <param name="step">The validation stage.</param>
    /// <returns>Whether every applicable rule accepted the value.</returns>
    private bool ValidateOwnRules(object? value, ValidationStep step)
    {
        var recoveredError = GetStageError(step);
        foreach (var rule in ParentMultiBinding.ValidationRules)
        {
            if (rule.ValidationStep == step && !ValidateRule(rule, value))
            {
                return false;
            }
        }

        if (ReferenceEquals(OwnValidationError, recoveredError))
        {
            UpdateValidationError(null);
        }

        return !IsDetached;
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
