// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Generated/PropertyHelper.cs.
using System.Runtime.CompilerServices;
using System.Windows;

namespace Microsoft.Windows.Controls;

#nullable disable annotations

/// <summary>
/// Transfers property values between an element and its owners through coercion. A coercion only looks at where a value comes from
/// while a transfer is under way, because that information is stale during an ordinary coercion.
/// </summary>
internal static class PropertyHelper
{
    /// <summary>The properties of each object that are being transferred right now.</summary>
    private static readonly ConditionalWeakTable<DependencyObject, HashSet<DependencyProperty>> Transfers = [];

    /// <summary>Determines whether a property of an object has its default value.</summary>
    /// <param name="d">The object.</param>
    /// <param name="dp">The property.</param>
    /// <returns>Whether nothing set the value.</returns>
    internal static bool IsDefaultValue(DependencyObject d, DependencyProperty dp) => DependencyPropertyHelper.GetValueSource(d, dp).BaseValueSource == BaseValueSource.Default;

    /// <summary>
    /// Computes the value of a property that takes the value of an owner when the owner set it with a higher precedence. It is meant to
    /// be called from the coercion of the property.
    /// </summary>
    /// <param name="baseObject">The object that receives the value.</param>
    /// <param name="baseValue">The value the coercion was given.</param>
    /// <param name="baseProperty">The property that is coerced.</param>
    /// <param name="parentObject">The owner; may be null.</param>
    /// <param name="parentProperty">The property of the owner.</param>
    /// <param name="grandParentObject">The owner of the owner, which counts after the owner; may be null.</param>
    /// <param name="grandParentProperty">The property of the owner of the owner.</param>
    /// <returns>The value of the source with the highest precedence during a transfer; otherwise the given value.</returns>
    internal static object GetCoercedTransferPropertyValue(
        DependencyObject baseObject,
        object baseValue,
        DependencyProperty baseProperty,
        DependencyObject parentObject,
        DependencyProperty parentProperty,
        DependencyObject grandParentObject = null,
        DependencyProperty grandParentProperty = null)
    {
        if (!IsPropertyTransferEnabled(baseObject, baseProperty))
        {
            return baseValue;
        }

        var coercedValue = baseValue;
        var highest = DependencyPropertyHelper.GetValueSource(baseObject, baseProperty).BaseValueSource;
        if (parentObject is not null && DependencyPropertyHelper.GetValueSource(parentObject, parentProperty).BaseValueSource is var parentSource && parentSource > highest)
        {
            coercedValue = parentObject.GetValue(parentProperty);
            highest = parentSource;
        }

        if (grandParentObject is not null && DependencyPropertyHelper.GetValueSource(grandParentObject, grandParentProperty).BaseValueSource > highest)
        {
            coercedValue = grandParentObject.GetValue(grandParentProperty);
        }

        return coercedValue;
    }

    /// <summary>Coerces a property of an object as a transfer. It must be called in answer to a change of the value the property takes over.</summary>
    /// <param name="d">The object.</param>
    /// <param name="p">The property.</param>
    internal static void TransferProperty(DependencyObject d, DependencyProperty p)
    {
        var transfers = Transfers.GetOrCreateValue(d);
        _ = transfers.Add(p);
        d.CoerceValue(p);
        _ = transfers.Remove(p);
    }

    /// <summary>Determines whether a property of an object is being transferred right now.</summary>
    /// <param name="d">The object.</param>
    /// <param name="p">The property.</param>
    /// <returns>Whether a transfer is under way.</returns>
    internal static bool IsPropertyTransferEnabled(DependencyObject d, DependencyProperty p) => Transfers.TryGetValue(d, out var transfers) && transfers.Contains(p);
}
