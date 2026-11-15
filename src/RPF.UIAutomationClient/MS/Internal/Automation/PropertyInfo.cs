// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/MS/Internal/Automation/AutomationPropertyInfo.cs.
using System.Windows.Automation;

namespace MS.Internal.Automation;

/// <summary>Describes one automation property: the type of its value, its default and how provider values convert.</summary>
internal sealed class PropertyInfo
{
    /// <summary>Initializes a new instance of the <see cref="PropertyInfo"/> class.</summary>
    /// <param name="property">The property.</param>
    /// <param name="type">The type of the value the client API returns.</param>
    /// <param name="defaultValue">The value returned when the provider does not support the property.</param>
    /// <param name="kind">How provider values convert.</param>
    internal PropertyInfo(AutomationProperty property, Type type, object? defaultValue, PropertyKind kind)
    {
        Property = property;
        Type = type;
        DefaultValue = defaultValue;
        Kind = kind;
    }

    /// <summary>Gets the property.</summary>
    internal AutomationProperty Property { get; }

    /// <summary>Gets the type of the value the client API returns.</summary>
    internal Type Type { get; }

    /// <summary>Gets the default value.</summary>
    internal object? DefaultValue { get; }

    /// <summary>Gets how provider values convert.</summary>
    internal PropertyKind Kind { get; }
}
