// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the selection item control pattern.</summary>
public static class SelectionItemPatternIdentifiers
{
    /// <summary>Identifies the element added to selection event.</summary>
    public static readonly AutomationEvent ElementAddedToSelectionEvent = new(20_010, "SelectionItemPatternIdentifiers.ElementAddedToSelectionEvent");

    /// <summary>Identifies the element removed from selection event.</summary>
    public static readonly AutomationEvent ElementRemovedFromSelectionEvent = new(20_011, "SelectionItemPatternIdentifiers.ElementRemovedFromSelectionEvent");

    /// <summary>Identifies the element selected event.</summary>
    public static readonly AutomationEvent ElementSelectedEvent = new(20_012, "SelectionItemPatternIdentifiers.ElementSelectedEvent");

    /// <summary>Identifies the selection item control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_010, "SelectionItemPatternIdentifiers.Pattern");

    /// <summary>Identifies the is selected property.</summary>
    public static readonly AutomationProperty IsSelectedProperty = new(30_079, "SelectionItemPatternIdentifiers.IsSelectedProperty");

    /// <summary>Identifies the selection container property.</summary>
    public static readonly AutomationProperty SelectionContainerProperty = new(30_080, "SelectionItemPatternIdentifiers.SelectionContainerProperty");
}
