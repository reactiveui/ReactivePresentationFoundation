// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the property identifiers of the ExpandCollapse control pattern.</summary>
public static class ExpandCollapsePatternIdentifiers
{
    /// <summary>Identifies the expand-collapse state property.</summary>
    public static readonly AutomationProperty ExpandCollapseStateProperty = new(30_070, nameof(ExpandCollapseStateProperty));
}
