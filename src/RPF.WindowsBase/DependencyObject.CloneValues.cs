// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Reads clone assignments in dependency-property registration order.</summary>
public partial class DependencyObject
{
    /// <summary>Captures property identities without evaluating values ahead of clone callbacks.</summary>
    /// <param name="useCurrentValue">Whether all effective assignment layers participate.</param>
    /// <returns>The initially present properties in registration order.</returns>
    internal DependencyProperty[] CaptureCloneProperties(bool useCurrentValue)
    {
        VerifyAccess();
        var identities = new HashSet<DependencyProperty>();
        AddLayerIdentities(identities, _localValues);
        AddCurrentCloneIdentities(identities);
        if (useCurrentValue)
        {
            if (_storedProperties is { } stored)
            {
                identities.UnionWith(stored);
            }

            AddLayerIdentities(identities, _frozenValues);
            AddLayerIdentities(identities, _styleValues);
            AddLayerIdentities(identities, _inheritedValues);
            AddLayerIdentities(identities, _parentTemplateTriggerValues);
            AddLayerIdentities(identities, _templateValues);
            AddLayerIdentities(identities, _styleTriggerValues);
            AddLayerIdentities(identities, _templateTriggerValues);
        }

        var properties = new DependencyProperty[identities.Count];
        identities.CopyTo(properties);
        Array.Sort(properties, static (left, right) => left.GlobalIndex.CompareTo(right.GlobalIndex));
        return properties;
    }

    /// <summary>Reads one current assignment after preceding clone callbacks have completed.</summary>
    /// <param name="property">The property being copied.</param>
    /// <returns>The current assignment, or UnsetValue for an unmodified default.</returns>
    internal object? ReadCurrentCloneValue(DependencyProperty property)
    {
        var value = GetValue(property);
        var assigned = HasValueAboveInheritance(property) || _inheritedValues?.ContainsKey(property) == true;
        return assigned || HasCurrentAssignmentModifier(property, value) ? value : DependencyProperty.UnsetValue;
    }

    /// <summary>Includes genuine current projection keys without adding raw local slots.</summary>
    /// <param name="identities">The clone key snapshot.</param>
    private void AddCurrentCloneIdentities(HashSet<DependencyProperty> identities)
    {
        if (_localValues is not CurrentValueStorage storage)
        {
            return;
        }

        foreach (var property in storage.CurrentValues.Keys)
        {
            if (ReadCurrentValueModifier(property) is { Coerced: null })
            {
                _ = identities.Add(property);
            }
        }
    }
}
