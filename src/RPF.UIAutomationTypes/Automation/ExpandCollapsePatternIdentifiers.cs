// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the expand collapse control pattern.</summary>
public static class ExpandCollapsePatternIdentifiers
{
    /// <summary>Identifies the expand collapse control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_005, "ExpandCollapsePatternIdentifiers.Pattern");

    /// <summary>Identifies the expand collapse state property.</summary>
    public static readonly AutomationProperty ExpandCollapseStateProperty = new(30_070, "ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty");
}
