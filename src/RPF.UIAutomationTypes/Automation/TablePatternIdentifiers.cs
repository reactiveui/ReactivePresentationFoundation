// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the table control pattern.</summary>
public static class TablePatternIdentifiers
{
    /// <summary>Identifies the table control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_012, "TablePatternIdentifiers.Pattern");

    /// <summary>Identifies the column headers property.</summary>
    public static readonly AutomationProperty ColumnHeadersProperty = new(30_082, "TablePatternIdentifiers.ColumnHeadersProperty");

    /// <summary>Identifies the row headers property.</summary>
    public static readonly AutomationProperty RowHeadersProperty = new(30_081, "TablePatternIdentifiers.RowHeadersProperty");

    /// <summary>Identifies the row or column major property.</summary>
    public static readonly AutomationProperty RowOrColumnMajorProperty = new(30_083, "TablePatternIdentifiers.RowOrColumnMajorProperty");
}
