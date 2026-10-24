// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Selects freeze ownership without treating hidden raw current bases as effective children.</summary>
public partial class DependencyObject
{
    /// <summary>Captures layer children whose identities are not hidden by an actual current or coercion entry.</summary>
    /// <returns>The additional descendants beside the graph's independently captured effective values.</returns>
    internal List<object?> CaptureRetainedValues()
    {
        VerifyAccess();
        var values = new List<object?>();
        AddSelectedFreezeLayer(values, _localValues);
        AddSelectedFreezeLayer(values, _styleValues);
        AddSelectedFreezeLayer(values, _inheritedValues);
        AddSelectedFreezeLayer(values, _parentTemplateTriggerValues);
        AddSelectedFreezeLayer(values, _templateValues);
        AddSelectedFreezeLayer(values, _styleTriggerValues);
        AddSelectedFreezeLayer(values, _templateTriggerValues);
        return values;
    }

    /// <summary>Copies raw descendants only where no selected modifier hides the raw layer.</summary>
    /// <param name="values">The graph's additional descendants.</param>
    /// <param name="layer">The actual source dictionary.</param>
    private void AddSelectedFreezeLayer(List<object?> values, Dictionary<DependencyProperty, object?>? layer)
    {
        if (layer is null)
        {
            return;
        }

        foreach (var pair in layer)
        {
            if (ReadCurrentValueModifier(pair.Key) is null)
            {
                values.Add(pair.Value);
            }
        }
    }
}
