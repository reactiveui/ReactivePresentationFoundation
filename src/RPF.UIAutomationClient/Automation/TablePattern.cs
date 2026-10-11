// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/TablePattern.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the table pattern.</summary>
[SuppressMessage("Design", "SST1484", Justification = "WPF declares a field that hides the inherited field of the same name.")]
public class TablePattern : GridPattern
{
    /// <summary>The column headers property value.</summary>
    public static readonly AutomationProperty ColumnHeadersProperty = TablePatternIdentifiers.ColumnHeadersProperty;

    /// <summary>The pattern value.</summary>
    public static new readonly AutomationPattern Pattern = TablePatternIdentifiers.Pattern;

    /// <summary>The row headers property value.</summary>
    public static readonly AutomationProperty RowHeadersProperty = TablePatternIdentifiers.RowHeadersProperty;

    /// <summary>The row or column major property value.</summary>
    public static readonly AutomationProperty RowOrColumnMajorProperty = TablePatternIdentifiers.RowOrColumnMajorProperty;

    /// <summary>Initializes a new instance of the <see cref="TablePattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal TablePattern(AutomationElement element, bool cached)
        : base(element, element.Provider.GetPatternProvider(GridPatternIdentifiers.Pattern.Id) as IGridProvider, cached)
    {
    }

    /// <summary>Gets the information the cache request stored.</summary>
    public new TablePatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public new TablePatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>The properties of the table pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct TablePatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="TablePatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal TablePatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets the number of columns.</summary>
        public int ColumnCount => (int)_element.GetPatternValue(GridPattern.ColumnCountProperty, _cached);

        /// <summary>Gets the number of rows.</summary>
        public int RowCount => (int)_element.GetPatternValue(GridPattern.RowCountProperty, _cached);

        /// <summary>Gets the major order of the table.</summary>
        public RowOrColumnMajor RowOrColumnMajor => (RowOrColumnMajor)_element.GetPatternValue(RowOrColumnMajorProperty, _cached);

        /// <summary>Gets the column headers.</summary>
        /// <returns>The headers.</returns>
        public AutomationElement[] GetColumnHeaders() => (AutomationElement[])_element.GetPatternValue(ColumnHeadersProperty, _cached);

        /// <summary>Gets the row headers.</summary>
        /// <returns>The headers.</returns>
        public AutomationElement[] GetRowHeaders() => (AutomationElement[])_element.GetPatternValue(RowHeadersProperty, _cached);
    }
}
