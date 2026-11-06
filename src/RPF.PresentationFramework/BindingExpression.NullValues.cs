// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Normalizes target null representations before source validation.</summary>
public sealed partial class BindingExpression
{
    /// <summary>Maps the target's configured null representation to the raw null proposal.</summary>
    /// <param name="value">The proposed target value.</param>
    /// <returns>Null when the value equals the effective target-null value; otherwise the original value.</returns>
    private object? NormalizeRawTargetNull(object? value)
    {
        var replacement = EffectiveTargetNullValue;

        try
        {
            return !ReferenceEquals(replacement, DependencyProperty.UnsetValue) && Equals(value, replacement) ? null : value;
        }
        catch (InvalidCastException)
        {
            return value;
        }
    }

    /// <summary>Resolves a child declaration or its priority parent's declaration.</summary>
    /// <returns>Whether the expression remains attached.</returns>
    private bool InitializeExpressionTargetNullValue()
    {
        var declaredNull = ParentBinding.TargetNullValue;
        if (ReferenceEquals(declaredNull, DependencyProperty.UnsetValue) && _priorityOwner is not null)
        {
            declaredNull = _priorityOwner.ParentPriorityBinding.TargetNullValue;
        }

        return InitializeTargetNullValue(declaredNull) && !IsDetached;
    }

    /// <summary>Checks attachment and initializes policies before evaluating a source.</summary>
    /// <returns>Whether refresh can proceed.</returns>
    private bool CanInitializeForRefresh() => !IsDetached && CanRefreshPriorityChild() && InitializeExpressionTargetNullValue();
}
