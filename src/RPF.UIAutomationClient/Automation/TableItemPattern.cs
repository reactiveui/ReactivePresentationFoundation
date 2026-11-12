// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the table item pattern.</summary>
[SuppressMessage("Design", "SST1484", Justification = "WPF declares a field that hides the inherited field of the same name.")]
public class TableItemPattern : GridItemPattern
{
    /// <summary>The column header items property value.</summary>
    public static readonly AutomationProperty ColumnHeaderItemsProperty;

    /// <summary>The pattern value.</summary>
    public static new readonly AutomationPattern Pattern;

    /// <summary>The row header items property value.</summary>
    public static readonly AutomationProperty RowHeaderItemsProperty;

    /// <summary>Gets the cached.</summary>
    public new TableItemPatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public new TableItemPatternInformation Current { get; }

    /// <summary>Represents the table item pattern information.</summary>
    [SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct TableItemPatternInformation
    {
        /// <summary>Gets the column.</summary>
        public int Column { get; }

        /// <summary>Gets the column span.</summary>
        public int ColumnSpan { get; }

        /// <summary>Gets the containing grid.</summary>
        public AutomationElement ContainingGrid { get; }

        /// <summary>Gets the row.</summary>
        public int Row { get; }

        /// <summary>Gets the row span.</summary>
        public int RowSpan { get; }

        /// <summary>Gets the column header items.</summary>
        /// <returns>The automation element.</returns>
        public AutomationElement[] GetColumnHeaderItems() => throw new NotSupportedException("TableItemPatternInformation.GetColumnHeaderItems is not implemented by RPF yet.");

        /// <summary>Gets the row header items.</summary>
        /// <returns>The automation element.</returns>
        public AutomationElement[] GetRowHeaderItems() => throw new NotSupportedException("TableItemPatternInformation.GetRowHeaderItems is not implemented by RPF yet.");
    }
}
