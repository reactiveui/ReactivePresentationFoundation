// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Selects freeze ownership without treating hidden raw current bases as effective children.</summary>
public partial class DependencyObject
{
    /// <summary>Checks whether a property has an accepted stored value.</summary>
    /// <param name="property">The property to check.</param>
    /// <returns>Whether the property is present in the accepted storage index.</returns>
    internal bool HasStoredFreezeProperty(DependencyProperty property) => _storedProperties?.Contains(property) == true;

    /// <summary>Reads an unmodified raw local assignment without evaluating application providers.</summary>
    /// <param name="property">The property being inspected by foreign-thread feasibility.</param>
    /// <param name="value">The raw local value when it has no selected modifier.</param>
    /// <returns>Whether the value can be inspected without a dispatcher-bound getter.</returns>
    internal bool TryReadForeignFreezeValue(DependencyProperty property, out object? value)
    {
        value = null;
        return !HasLocalExpression(property) && !HasEffectiveValueModifier(property) &&
            ReadCurrentValueModifier(property) is null && TryGetLayerValue(_localValues, property, out value);
    }

    /// <summary>Captures layer children whose identities are not hidden by an actual current or coercion entry.</summary>
    /// <param name="property">The dependency property whose layers are being visited.</param>
    /// <returns>The selected layer values.</returns>
    internal List<object?> CaptureRetainedValues(DependencyProperty property)
    {
        VerifyAccess();
        if (ReadCurrentValueModifier(property) is not null)
        {
            return [];
        }

        var values = new List<object?>();
        AddSelectedFreezeLayer(property, values, _localValues);
        AddSelectedFreezeLayer(property, values, _styleValues);
        AddSelectedFreezeLayer(property, values, _inheritedValues);
        AddSelectedFreezeLayer(property, values, _parentTemplateTriggerValues);
        AddSelectedFreezeLayer(property, values, _templateValues);
        AddSelectedFreezeLayer(property, values, _styleTriggerValues);
        AddSelectedFreezeLayer(property, values, _templateTriggerValues);
        return values;
    }

    /// <summary>Copies raw descendants only where no selected modifier hides the raw layer.</summary>
    /// <param name="property">The dependency property whose layers are being visited.</param>
    /// <param name="values">The graph's additional descendants.</param>
    /// <param name="layer">The actual source dictionary.</param>
    private static void AddSelectedFreezeLayer(DependencyProperty property, List<object?> values, Dictionary<DependencyProperty, object?>? layer)
    {
        if (layer is null || !layer.TryGetValue(property, out var value))
        {
            return;
        }

        values.Add(value);
    }
}
