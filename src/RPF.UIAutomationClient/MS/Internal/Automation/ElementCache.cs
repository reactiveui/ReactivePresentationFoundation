// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/MS/Internal/Automation/CacheHelper.cs.
using System.Windows.Automation;

namespace MS.Internal.Automation;

/// <summary>The information a cache request stored with an element.</summary>
internal sealed class ElementCache
{
    /// <summary>The values of the cached properties; a null value means the provider did not support the property.</summary>
    private readonly Dictionary<int, object?> _properties = [];

    /// <summary>The cached patterns; a null entry means the element does not support the pattern.</summary>
    private readonly Dictionary<int, BasePattern?> _patterns = [];

    /// <summary>The cached children, or null when the request did not cache them.</summary>
    private List<AutomationElement>? _children;

    /// <summary>Gets the cached children, or null when the request did not cache them.</summary>
    internal List<AutomationElement>? Children => _children;

    /// <summary>Gets or sets the cached parent, or null when the request did not cache it.</summary>
    internal AutomationElement? Parent { get; set; }

    /// <summary>Stores the children.</summary>
    /// <param name="children">The children.</param>
    internal void SetChildren(List<AutomationElement> children) => _children = children;

    /// <summary>Stores the value of a property.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The value, or null when the provider does not support the property.</param>
    internal void SetProperty(AutomationProperty property, object? value) => _properties[property.Id] = value;

    /// <summary>Reads the value of a cached property.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The value, or null when the provider does not support the property.</param>
    /// <returns>True when the property was cached.</returns>
    internal bool TryGetProperty(AutomationProperty property, out object? value) => _properties.TryGetValue(property.Id, out value);

    /// <summary>Stores a pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="value">The pattern, or null when the element does not support it.</param>
    internal void SetPattern(AutomationPattern pattern, BasePattern? value) => _patterns[pattern.Id] = value;

    /// <summary>Reads a cached pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="value">The pattern, or null when the element does not support it.</param>
    /// <returns>True when the pattern was cached.</returns>
    internal bool TryGetPattern(AutomationPattern pattern, out BasePattern? value) => _patterns.TryGetValue(pattern.Id, out value);
}
