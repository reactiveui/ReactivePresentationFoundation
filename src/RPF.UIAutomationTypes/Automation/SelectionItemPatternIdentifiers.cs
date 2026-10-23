// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the property identifiers of the SelectionItem control pattern.</summary>
public static class SelectionItemPatternIdentifiers
{
    /// <summary>Identifies the selected property.</summary>
    public static readonly AutomationProperty IsSelectedProperty = new(30_079, nameof(IsSelectedProperty));

    /// <summary>Identifies the selection container property.</summary>
    public static readonly AutomationProperty SelectionContainerProperty = new(30_080, nameof(SelectionContainerProperty));
}
