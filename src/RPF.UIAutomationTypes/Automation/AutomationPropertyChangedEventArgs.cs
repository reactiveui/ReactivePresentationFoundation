// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Reports a change to an automation property value.</summary>
public sealed class AutomationPropertyChangedEventArgs : AutomationEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="AutomationPropertyChangedEventArgs"/> class.</summary>
    /// <param name="property">The property that changed.</param>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The new value.</param>
    public AutomationPropertyChangedEventArgs(AutomationProperty property, object oldValue, object newValue)
        : base(AutomationElementIdentifiers.AutomationPropertyChangedEvent)
    {
        Property = property;
        OldValue = oldValue;
        NewValue = newValue;
    }

    /// <summary>Gets the property that changed.</summary>
    public AutomationProperty Property { get; }

    /// <summary>Gets the previous value of the property.</summary>
    public object OldValue { get; }

    /// <summary>Gets the new value of the property.</summary>
    public object NewValue { get; }
}
