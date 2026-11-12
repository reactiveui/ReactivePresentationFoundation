// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the table pattern.</summary>
[SuppressMessage("Design", "SST1484", Justification = "WPF declares a field that hides the inherited field of the same name.")]
public class TablePattern : GridPattern
{
    /// <summary>The column headers property value.</summary>
    public static readonly AutomationProperty ColumnHeadersProperty;

    /// <summary>The pattern value.</summary>
    public static new readonly AutomationPattern Pattern;

    /// <summary>The row headers property value.</summary>
    public static readonly AutomationProperty RowHeadersProperty;

    /// <summary>The row or column major property value.</summary>
    public static readonly AutomationProperty RowOrColumnMajorProperty;

    /// <summary>Gets the cached.</summary>
    public new TablePatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public new TablePatternInformation Current { get; }

    /// <summary>Represents the table pattern information.</summary>
    [SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct TablePatternInformation
    {
        /// <summary>Gets the column count.</summary>
        public int ColumnCount { get; }

        /// <summary>Gets the row count.</summary>
        public int RowCount { get; }

        /// <summary>Gets the row or column major.</summary>
        public RowOrColumnMajor RowOrColumnMajor { get; }

        /// <summary>Gets the column headers.</summary>
        /// <returns>The automation element.</returns>
        public AutomationElement[] GetColumnHeaders() => throw new NotSupportedException("TablePatternInformation.GetColumnHeaders is not implemented by RPF yet.");

        /// <summary>Gets the row headers.</summary>
        /// <returns>The automation element.</returns>
        public AutomationElement[] GetRowHeaders() => throw new NotSupportedException("TablePatternInformation.GetRowHeaders is not implemented by RPF yet.");
    }
}
