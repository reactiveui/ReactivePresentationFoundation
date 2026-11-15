// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

/// <summary>Reads the properties of control patterns from the pattern interfaces of providers.</summary>
internal static class PatternPropertyReader
{
    /// <summary>The readers by property identifier.</summary>
    private static readonly Dictionary<int, Func<object, object?>> Readers = Build();

    /// <summary>Reads a pattern property from a pattern provider.</summary>
    /// <param name="property">The property.</param>
    /// <param name="patternProvider">The pattern provider of the pattern the property belongs to.</param>
    /// <param name="value">The value the provider returned.</param>
    /// <returns>True when the property is a pattern property and the provider has the interface.</returns>
    internal static bool TryRead(AutomationProperty property, object patternProvider, out object? value)
    {
        if (!Readers.TryGetValue(property.Id, out var reader))
        {
            value = null;
            return false;
        }

        value = reader(patternProvider);
        return value is not null;
    }

    /// <summary>Adds one reader.</summary>
    /// <param name="table">The table.</param>
    /// <param name="property">The property.</param>
    /// <param name="reader">The function that reads the property from the pattern provider.</param>
    private static void Add(Dictionary<int, Func<object, object?>> table, AutomationProperty property, Func<object, object?> reader) => table[property.Id] = reader;

    /// <summary>Builds the table of readers.</summary>
    /// <returns>The table.</returns>
    private static Dictionary<int, Func<object, object?>> Build()
    {
        Dictionary<int, Func<object, object?>> table = [];
        AddValueReaders(table);
        AddScrollReaders(table);
        AddSelectionReaders(table);
        AddGridReaders(table);
        AddStateReaders(table);
        return table;
    }

    /// <summary>Adds the readers of the value and range value patterns.</summary>
    /// <param name="table">The table.</param>
    private static void AddValueReaders(Dictionary<int, Func<object, object?>> table)
    {
        Add(table, ValuePatternIdentifiers.ValueProperty, static p => (p as IValueProvider)?.Value);
        Add(table, ValuePatternIdentifiers.IsReadOnlyProperty, static p => (p as IValueProvider)?.IsReadOnly);
        Add(table, RangeValuePatternIdentifiers.ValueProperty, static p => (p as IRangeValueProvider)?.Value);
        Add(table, RangeValuePatternIdentifiers.IsReadOnlyProperty, static p => (p as IRangeValueProvider)?.IsReadOnly);
        Add(table, RangeValuePatternIdentifiers.MinimumProperty, static p => (p as IRangeValueProvider)?.Minimum);
        Add(table, RangeValuePatternIdentifiers.MaximumProperty, static p => (p as IRangeValueProvider)?.Maximum);
        Add(table, RangeValuePatternIdentifiers.LargeChangeProperty, static p => (p as IRangeValueProvider)?.LargeChange);
        Add(table, RangeValuePatternIdentifiers.SmallChangeProperty, static p => (p as IRangeValueProvider)?.SmallChange);
    }

    /// <summary>Adds the readers of the scroll pattern.</summary>
    /// <param name="table">The table.</param>
    private static void AddScrollReaders(Dictionary<int, Func<object, object?>> table)
    {
        Add(table, ScrollPatternIdentifiers.HorizontalScrollPercentProperty, static p => (p as IScrollProvider)?.HorizontalScrollPercent);
        Add(table, ScrollPatternIdentifiers.HorizontalViewSizeProperty, static p => (p as IScrollProvider)?.HorizontalViewSize);
        Add(table, ScrollPatternIdentifiers.VerticalScrollPercentProperty, static p => (p as IScrollProvider)?.VerticalScrollPercent);
        Add(table, ScrollPatternIdentifiers.VerticalViewSizeProperty, static p => (p as IScrollProvider)?.VerticalViewSize);
        Add(table, ScrollPatternIdentifiers.HorizontallyScrollableProperty, static p => (p as IScrollProvider)?.HorizontallyScrollable);
        Add(table, ScrollPatternIdentifiers.VerticallyScrollableProperty, static p => (p as IScrollProvider)?.VerticallyScrollable);
    }

    /// <summary>Adds the readers of the selection and selection item patterns.</summary>
    /// <param name="table">The table.</param>
    private static void AddSelectionReaders(Dictionary<int, Func<object, object?>> table)
    {
        Add(table, SelectionPatternIdentifiers.SelectionProperty, static p => (p as ISelectionProvider)?.GetSelection());
        Add(table, SelectionPatternIdentifiers.CanSelectMultipleProperty, static p => (p as ISelectionProvider)?.CanSelectMultiple);
        Add(table, SelectionPatternIdentifiers.IsSelectionRequiredProperty, static p => (p as ISelectionProvider)?.IsSelectionRequired);
        Add(table, SelectionItemPatternIdentifiers.IsSelectedProperty, static p => (p as ISelectionItemProvider)?.IsSelected);
        Add(table, SelectionItemPatternIdentifiers.SelectionContainerProperty, static p => (p as ISelectionItemProvider)?.SelectionContainer);
    }

    /// <summary>Adds the readers of the grid and table patterns.</summary>
    /// <param name="table">The table.</param>
    private static void AddGridReaders(Dictionary<int, Func<object, object?>> table)
    {
        Add(table, GridPatternIdentifiers.RowCountProperty, static p => (p as IGridProvider)?.RowCount);
        Add(table, GridPatternIdentifiers.ColumnCountProperty, static p => (p as IGridProvider)?.ColumnCount);
        Add(table, GridItemPatternIdentifiers.RowProperty, static p => (p as IGridItemProvider)?.Row);
        Add(table, GridItemPatternIdentifiers.ColumnProperty, static p => (p as IGridItemProvider)?.Column);
        Add(table, GridItemPatternIdentifiers.RowSpanProperty, static p => (p as IGridItemProvider)?.RowSpan);
        Add(table, GridItemPatternIdentifiers.ColumnSpanProperty, static p => (p as IGridItemProvider)?.ColumnSpan);
        Add(table, GridItemPatternIdentifiers.ContainingGridProperty, static p => (p as IGridItemProvider)?.ContainingGrid);
        Add(table, TablePatternIdentifiers.RowHeadersProperty, static p => (p as ITableProvider)?.GetRowHeaders());
        Add(table, TablePatternIdentifiers.ColumnHeadersProperty, static p => (p as ITableProvider)?.GetColumnHeaders());
        Add(table, TablePatternIdentifiers.RowOrColumnMajorProperty, static p => (p as ITableProvider)?.RowOrColumnMajor);
        Add(table, TableItemPatternIdentifiers.RowHeaderItemsProperty, static p => (p as ITableItemProvider)?.GetRowHeaderItems());
        Add(table, TableItemPatternIdentifiers.ColumnHeaderItemsProperty, static p => (p as ITableItemProvider)?.GetColumnHeaderItems());
    }

    /// <summary>Adds the readers of the remaining patterns.</summary>
    /// <param name="table">The table.</param>
    private static void AddStateReaders(Dictionary<int, Func<object, object?>> table)
    {
        Add(table, DockPatternIdentifiers.DockPositionProperty, static p => (p as IDockProvider)?.DockPosition);
        Add(table, ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, static p => (p as IExpandCollapseProvider)?.ExpandCollapseState);
        Add(table, MultipleViewPatternIdentifiers.CurrentViewProperty, static p => (p as IMultipleViewProvider)?.CurrentView);
        Add(table, MultipleViewPatternIdentifiers.SupportedViewsProperty, static p => (p as IMultipleViewProvider)?.GetSupportedViews());
        Add(table, WindowPatternIdentifiers.CanMaximizeProperty, static p => (p as IWindowProvider)?.Maximizable);
        Add(table, WindowPatternIdentifiers.CanMinimizeProperty, static p => (p as IWindowProvider)?.Minimizable);
        Add(table, WindowPatternIdentifiers.IsModalProperty, static p => (p as IWindowProvider)?.IsModal);
        Add(table, WindowPatternIdentifiers.WindowVisualStateProperty, static p => (p as IWindowProvider)?.VisualState);
        Add(table, WindowPatternIdentifiers.WindowInteractionStateProperty, static p => (p as IWindowProvider)?.InteractionState);
        Add(table, WindowPatternIdentifiers.IsTopmostProperty, static p => (p as IWindowProvider)?.IsTopmost);
        Add(table, TogglePatternIdentifiers.ToggleStateProperty, static p => (p as IToggleProvider)?.ToggleState);
        Add(table, TransformPatternIdentifiers.CanMoveProperty, static p => (p as ITransformProvider)?.CanMove);
        Add(table, TransformPatternIdentifiers.CanResizeProperty, static p => (p as ITransformProvider)?.CanResize);
        Add(table, TransformPatternIdentifiers.CanRotateProperty, static p => (p as ITransformProvider)?.CanRotate);
    }
}
