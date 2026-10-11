// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/GridPattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the grid pattern.</summary>
public class GridPattern : BasePattern
{
    /// <summary>The column count property value.</summary>
    public static readonly AutomationProperty ColumnCountProperty = GridPatternIdentifiers.ColumnCountProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = GridPatternIdentifiers.Pattern;

    /// <summary>The row count property value.</summary>
    public static readonly AutomationProperty RowCountProperty = GridPatternIdentifiers.RowCountProperty;

    /// <summary>The provider that does the work.</summary>
    private readonly IGridProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="GridPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal GridPattern(AutomationElement element, IGridProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Gets the information the cache request stored.</summary>
    public GridPatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public GridPatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>Gets the cell at a position.</summary>
    /// <param name="row">The zero-based row.</param>
    /// <param name="column">The zero-based column.</param>
    /// <returns>The cell.</returns>
    public AutomationElement GetItem(int row, int column)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        RequireCurrent();
        var provider = _provider ?? throw new InvalidOperationException("The element does not support the grid pattern.");
        return AutomationElement.FromProvider(provider.GetItem(row, column));
    }

    /// <summary>The properties of the grid pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct GridPatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="GridPatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal GridPatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets the number of columns.</summary>
        public int ColumnCount => (int)_element.GetPatternValue(ColumnCountProperty, _cached);

        /// <summary>Gets the number of rows.</summary>
        public int RowCount => (int)_element.GetPatternValue(RowCountProperty, _cached);
    }
}
