// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/TableItemPattern.cs.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the table item pattern.</summary>
[SuppressMessage("Design", "SST1484", Justification = "WPF declares a field that hides the inherited field of the same name.")]
public class TableItemPattern : GridItemPattern
{
    /// <summary>The column header items property value.</summary>
    public static readonly AutomationProperty ColumnHeaderItemsProperty = TableItemPatternIdentifiers.ColumnHeaderItemsProperty;

    /// <summary>The pattern value.</summary>
    public static new readonly AutomationPattern Pattern = TableItemPatternIdentifiers.Pattern;

    /// <summary>The row header items property value.</summary>
    public static readonly AutomationProperty RowHeaderItemsProperty = TableItemPatternIdentifiers.RowHeaderItemsProperty;

    /// <summary>Initializes a new instance of the <see cref="TableItemPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal TableItemPattern(AutomationElement element, bool cached)
        : base(element, cached)
    {
    }

    /// <summary>Gets the information the cache request stored.</summary>
    public new TableItemPatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public new TableItemPatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>The properties of the table item pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct TableItemPatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="TableItemPatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal TableItemPatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets the zero-based column.</summary>
        public int Column => (int)_element.GetPatternValue(GridItemPattern.ColumnProperty, _cached);

        /// <summary>Gets the number of columns the item spans.</summary>
        public int ColumnSpan => (int)_element.GetPatternValue(GridItemPattern.ColumnSpanProperty, _cached);

        /// <summary>Gets the grid that holds the item.</summary>
        public AutomationElement ContainingGrid => (AutomationElement)_element.GetPatternValue(GridItemPattern.ContainingGridProperty, _cached);

        /// <summary>Gets the zero-based row.</summary>
        public int Row => (int)_element.GetPatternValue(GridItemPattern.RowProperty, _cached);

        /// <summary>Gets the number of rows the item spans.</summary>
        public int RowSpan => (int)_element.GetPatternValue(GridItemPattern.RowSpanProperty, _cached);

        /// <summary>Gets the column headers of the item.</summary>
        /// <returns>The headers.</returns>
        public AutomationElement[] GetColumnHeaderItems() => (AutomationElement[])_element.GetPatternValue(ColumnHeaderItemsProperty, _cached);

        /// <summary>Gets the row headers of the item.</summary>
        /// <returns>The headers.</returns>
        public AutomationElement[] GetRowHeaderItems() => (AutomationElement[])_element.GetPatternValue(RowHeaderItemsProperty, _cached);
    }
}
