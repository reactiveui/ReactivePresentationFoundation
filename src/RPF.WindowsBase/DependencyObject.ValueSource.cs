// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Exposes source identity to framework consumers without comparing only effective values.</summary>
public partial class DependencyObject
{
    /// <summary>Checks whether an assignment or modifier supplies a value independently of metadata defaults.</summary>
    /// <param name="property">The property whose effective source is inspected.</param>
    /// <returns>Whether a nondefault source or effective modifier supplies the value.</returns>
    internal bool HasNonDefaultValueSource(DependencyProperty property)
    {
        VerifyAccess();
        if (ReadCurrentValueModifier(property) is not null)
        {
            return true;
        }

        var value = GetValue(property);
        return HasValueAboveInheritance(property) || HasLocalExpression(property) || TryGetDefaultStyleValue(property, out _) ||
            HasLayerValue(_inheritedValues, property) || HasCurrentAssignmentModifier(property, value);
    }
}
