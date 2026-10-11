// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the grid item control pattern.</summary>
public static class GridItemPatternIdentifiers
{
    /// <summary>Identifies the grid item control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_007, "GridItemPatternIdentifiers.Pattern");

    /// <summary>Identifies the column property.</summary>
    public static readonly AutomationProperty ColumnProperty = new(30_065, "GridItemPatternIdentifiers.ColumnProperty");

    /// <summary>Identifies the column span property.</summary>
    public static readonly AutomationProperty ColumnSpanProperty = new(30_067, "GridItemPatternIdentifiers.ColumnSpanProperty");

    /// <summary>Identifies the containing grid property.</summary>
    public static readonly AutomationProperty ContainingGridProperty = new(30_068, "GridItemPatternIdentifiers.ContainingGridProperty");

    /// <summary>Identifies the row property.</summary>
    public static readonly AutomationProperty RowProperty = new(30_064, "GridItemPatternIdentifiers.RowProperty");

    /// <summary>Identifies the row span property.</summary>
    public static readonly AutomationProperty RowSpanProperty = new(30_066, "GridItemPatternIdentifiers.RowSpanProperty");
}
