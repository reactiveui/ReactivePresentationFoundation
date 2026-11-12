// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the item container pattern.</summary>
public class ItemContainerPattern : BasePattern
{
    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>Performs the find item by property operation.</summary>
    /// <param name="startAfter">The start after.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement FindItemByProperty(AutomationElement startAfter, AutomationProperty property, object value) =>
        throw new NotSupportedException("ItemContainerPattern.FindItemByProperty is not implemented by RPF yet.");
}
