// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the selection control pattern.</summary>
public static class SelectionPatternIdentifiers
{
    /// <summary>Identifies the invalidated event.</summary>
    public static readonly AutomationEvent InvalidatedEvent = new(20_013, "SelectionPatternIdentifiers.InvalidatedEvent");

    /// <summary>Identifies the selection control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_001, "SelectionPatternIdentifiers.Pattern");

    /// <summary>Identifies the can select multiple property.</summary>
    public static readonly AutomationProperty CanSelectMultipleProperty = new(30_060, "SelectionPatternIdentifiers.CanSelectMultipleProperty");

    /// <summary>Identifies the is selection required property.</summary>
    public static readonly AutomationProperty IsSelectionRequiredProperty = new(30_061, "SelectionPatternIdentifiers.IsSelectionRequiredProperty");

    /// <summary>Identifies the selection property.</summary>
    public static readonly AutomationProperty SelectionProperty = new(30_059, "SelectionPatternIdentifiers.SelectionProperty");
}
