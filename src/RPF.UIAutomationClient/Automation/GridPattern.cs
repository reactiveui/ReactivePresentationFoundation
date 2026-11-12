// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the grid pattern.</summary>
public class GridPattern : BasePattern
{
    /// <summary>The column count property value.</summary>
    public static readonly AutomationProperty ColumnCountProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>The row count property value.</summary>
    public static readonly AutomationProperty RowCountProperty;

    /// <summary>Gets the cached.</summary>
    public GridPatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public GridPatternInformation Current { get; }

    /// <summary>Gets the item.</summary>
    /// <param name="row">The row.</param>
    /// <param name="column">The column.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetItem(int row, int column) => throw new NotSupportedException("GridPattern.GetItem is not implemented by RPF yet.");

    /// <summary>Represents the grid pattern information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct GridPatternInformation
    {
        /// <summary>Gets the column count.</summary>
        public int ColumnCount { get; }

        /// <summary>Gets the row count.</summary>
        public int RowCount { get; }
    }
}
