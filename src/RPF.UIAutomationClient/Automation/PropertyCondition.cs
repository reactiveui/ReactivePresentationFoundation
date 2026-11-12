// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the property condition.</summary>
public class PropertyCondition : Condition
{
    /// <summary>Initializes a new instance of the <see cref="PropertyCondition"/> class.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    public PropertyCondition(AutomationProperty property, object value)
    {
        Property = property;
        Value = value;
    }

    /// <summary>Initializes a new instance of the <see cref="PropertyCondition"/> class.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    /// <param name="flags">The flags.</param>
    public PropertyCondition(AutomationProperty property, object value, PropertyConditionFlags flags)
    {
        Property = property;
        Value = value;
        Flags = flags;
    }

    /// <summary>Gets the flags.</summary>
    public PropertyConditionFlags Flags { get; }

    /// <summary>Gets the property.</summary>
    public AutomationProperty Property { get; }

    /// <summary>Gets the value.</summary>
    public object Value { get; } = new();
}
