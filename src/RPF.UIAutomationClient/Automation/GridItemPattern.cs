// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the grid item pattern.</summary>
public class GridItemPattern : BasePattern
{
    /// <summary>The column property value.</summary>
    public static readonly AutomationProperty ColumnProperty;

    /// <summary>The column span property value.</summary>
    public static readonly AutomationProperty ColumnSpanProperty;

    /// <summary>The containing grid property value.</summary>
    public static readonly AutomationProperty ContainingGridProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>The row property value.</summary>
    public static readonly AutomationProperty RowProperty;

    /// <summary>The row span property value.</summary>
    public static readonly AutomationProperty RowSpanProperty;

    /// <summary>Gets the cached.</summary>
    public GridItemPatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public GridItemPatternInformation Current { get; }

    /// <summary>Represents the grid item pattern information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct GridItemPatternInformation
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
    }
}
