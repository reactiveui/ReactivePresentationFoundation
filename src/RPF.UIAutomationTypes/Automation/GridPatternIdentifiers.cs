// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the grid control pattern.</summary>
public static class GridPatternIdentifiers
{
    /// <summary>Identifies the grid control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_006, "GridPatternIdentifiers.Pattern");

    /// <summary>Identifies the column count property.</summary>
    public static readonly AutomationProperty ColumnCountProperty = new(30_063, "GridPatternIdentifiers.ColumnCountProperty");

    /// <summary>Identifies the row count property.</summary>
    public static readonly AutomationProperty RowCountProperty = new(30_062, "GridPatternIdentifiers.RowCountProperty");
}
