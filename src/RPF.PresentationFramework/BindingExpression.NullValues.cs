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
        var replacement = ParentBinding.TargetNullValue;
        if (ReferenceEquals(replacement, DependencyProperty.UnsetValue) && _priorityOwner is not null)
        {
            replacement = _priorityOwner.ParentPriorityBinding.TargetNullValue;
        }

        try
        {
            return !ReferenceEquals(replacement, DependencyProperty.UnsetValue) && Equals(value, replacement) ? null : value;
        }
        catch (InvalidCastException)
        {
            return value;
        }
    }
}
