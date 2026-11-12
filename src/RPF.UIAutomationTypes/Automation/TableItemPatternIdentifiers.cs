// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the table item control pattern.</summary>
public static class TableItemPatternIdentifiers
{
    /// <summary>Identifies the table item control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_013, "TableItemPatternIdentifiers.Pattern");

    /// <summary>Identifies the column header items property.</summary>
    public static readonly AutomationProperty ColumnHeaderItemsProperty = new(30_085, "TableItemPatternIdentifiers.ColumnHeaderItemsProperty");

    /// <summary>Identifies the row header items property.</summary>
    public static readonly AutomationProperty RowHeaderItemsProperty = new(30_084, "TableItemPatternIdentifiers.RowHeaderItemsProperty");
}
