// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/GridItemPattern.cs.

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the grid item pattern.</summary>
public class GridItemPattern : BasePattern
{
    /// <summary>The column property value.</summary>
    public static readonly AutomationProperty ColumnProperty = GridItemPatternIdentifiers.ColumnProperty;

    /// <summary>The column span property value.</summary>
    public static readonly AutomationProperty ColumnSpanProperty = GridItemPatternIdentifiers.ColumnSpanProperty;

    /// <summary>The containing grid property value.</summary>
    public static readonly AutomationProperty ContainingGridProperty = GridItemPatternIdentifiers.ContainingGridProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = GridItemPatternIdentifiers.Pattern;

    /// <summary>The row property value.</summary>
    public static readonly AutomationProperty RowProperty = GridItemPatternIdentifiers.RowProperty;

    /// <summary>The row span property value.</summary>
    public static readonly AutomationProperty RowSpanProperty = GridItemPatternIdentifiers.RowSpanProperty;

    /// <summary>Initializes a new instance of the <see cref="GridItemPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal GridItemPattern(AutomationElement element, bool cached)
        : base(element, cached)
    {
    }

    /// <summary>Gets the information the cache request stored.</summary>
    public GridItemPatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public GridItemPatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>The properties of the grid item pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct GridItemPatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="GridItemPatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal GridItemPatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets the zero-based column.</summary>
        public int Column => (int)_element.GetPatternValue(ColumnProperty, _cached);

        /// <summary>Gets the number of columns the item spans.</summary>
        public int ColumnSpan => (int)_element.GetPatternValue(ColumnSpanProperty, _cached);

        /// <summary>Gets the grid that holds the item.</summary>
        public AutomationElement ContainingGrid => (AutomationElement)_element.GetPatternValue(ContainingGridProperty, _cached);

        /// <summary>Gets the zero-based row.</summary>
        public int Row => (int)_element.GetPatternValue(RowProperty, _cached);

        /// <summary>Gets the number of rows the item spans.</summary>
        public int RowSpan => (int)_element.GetPatternValue(RowSpanProperty, _cached);
    }
}
