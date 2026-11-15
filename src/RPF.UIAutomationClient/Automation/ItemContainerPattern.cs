// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/ItemContainerPattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the item container pattern.</summary>
public class ItemContainerPattern : BasePattern
{
    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = ItemContainerPatternIdentifiers.Pattern;

    /// <summary>The provider that does the work.</summary>
    private readonly IItemContainerProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="ItemContainerPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal ItemContainerPattern(AutomationElement element, IItemContainerProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Finds an item of the container, which can be virtualized, by the value of a property.</summary>
    /// <param name="startAfter">The item to search after, or null to search from the start.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The item, or null when none matches.</returns>
    public AutomationElement FindItemByProperty(AutomationElement startAfter, AutomationProperty property, object value)
    {
        ArgumentNullException.ThrowIfNull(property);
        RequireCurrent();
        var found = _provider.FindItemByProperty(startAfter?.Provider, property.Id, value);
        return AutomationElement.FromProvider(found);
    }
}
