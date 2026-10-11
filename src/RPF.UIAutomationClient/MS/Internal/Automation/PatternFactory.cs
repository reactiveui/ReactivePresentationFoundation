// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

/// <summary>Wraps pattern providers in the pattern classes of the client.</summary>
internal static class PatternFactory
{
    /// <summary>The functions that wrap a provider, by pattern identifier.</summary>
    private static readonly Dictionary<int, Func<AutomationElement, object, bool, BasePattern?>> Wrappers = Build();

    /// <summary>Wraps a pattern provider.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="element">The element the provider belongs to.</param>
    /// <param name="provider">The pattern provider the element returned.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    /// <returns>The pattern object, or null when the provider does not implement the interface of the pattern.</returns>
    internal static BasePattern? Create(AutomationPattern pattern, AutomationElement element, object provider, bool cached) =>
        Wrappers.TryGetValue(pattern.Id, out var wrap) ? wrap(element, provider, cached) : null;

    /// <summary>Adds the wrapper of a pattern.</summary>
    /// <param name="table">The table.</param>
    /// <param name="pattern">The pattern.</param>
    /// <param name="wrap">The function that wraps a provider.</param>
    private static void Add(Dictionary<int, Func<AutomationElement, object, bool, BasePattern?>> table, AutomationPattern pattern, Func<AutomationElement, object, bool, BasePattern?> wrap) =>
        table[pattern.Id] = wrap;

    /// <summary>Builds the table of wrappers.</summary>
    /// <returns>The table.</returns>
    private static Dictionary<int, Func<AutomationElement, object, bool, BasePattern?>> Build()
    {
        Dictionary<int, Func<AutomationElement, object, bool, BasePattern?>> table = [];
        Add(table, InvokePatternIdentifiers.Pattern, static (e, p, c) => p is IInvokeProvider v ? new InvokePattern(e, v, c) : null);
        Add(table, SelectionPatternIdentifiers.Pattern, static (e, p, c) => p is ISelectionProvider ? new SelectionPattern(e, c) : null);
        Add(table, ValuePatternIdentifiers.Pattern, static (e, p, c) => p is IValueProvider v ? new ValuePattern(e, v, c) : null);
        Add(table, RangeValuePatternIdentifiers.Pattern, static (e, p, c) => p is IRangeValueProvider v ? new RangeValuePattern(e, v, c) : null);
        Add(table, ScrollPatternIdentifiers.Pattern, static (e, p, c) => p is IScrollProvider v ? new ScrollPattern(e, v, c) : null);
        Add(table, ExpandCollapsePatternIdentifiers.Pattern, static (e, p, c) => p is IExpandCollapseProvider v ? new ExpandCollapsePattern(e, v, c) : null);
        Add(table, GridPatternIdentifiers.Pattern, static (e, p, c) => p is IGridProvider v ? new GridPattern(e, v, c) : null);
        Add(table, GridItemPatternIdentifiers.Pattern, static (e, p, c) => p is IGridItemProvider ? new GridItemPattern(e, c) : null);
        Add(table, MultipleViewPatternIdentifiers.Pattern, static (e, p, c) => p is IMultipleViewProvider v ? new MultipleViewPattern(e, v, c) : null);
        Add(table, WindowPatternIdentifiers.Pattern, static (e, p, c) => p is IWindowProvider v ? new WindowPattern(e, v, c) : null);
        Add(table, SelectionItemPatternIdentifiers.Pattern, static (e, p, c) => p is ISelectionItemProvider v ? new SelectionItemPattern(e, v, c) : null);
        Add(table, DockPatternIdentifiers.Pattern, static (e, p, c) => p is IDockProvider v ? new DockPattern(e, v, c) : null);
        Add(table, TablePatternIdentifiers.Pattern, static (e, p, c) => p is ITableProvider ? new TablePattern(e, c) : null);
        Add(table, TableItemPatternIdentifiers.Pattern, static (e, p, c) => p is ITableItemProvider ? new TableItemPattern(e, c) : null);
        Add(table, TextPatternIdentifiers.Pattern, static (e, p, c) => p is ITextProvider v ? new TextPattern(e, v, c) : null);
        Add(table, TogglePatternIdentifiers.Pattern, static (e, p, c) => p is IToggleProvider v ? new TogglePattern(e, v, c) : null);
        Add(table, TransformPatternIdentifiers.Pattern, static (e, p, c) => p is ITransformProvider v ? new TransformPattern(e, v, c) : null);
        Add(table, ScrollItemPatternIdentifiers.Pattern, static (e, p, c) => p is IScrollItemProvider v ? new ScrollItemPattern(e, v, c) : null);
        Add(table, SynchronizedInputPatternIdentifiers.Pattern, static (e, p, c) => p is ISynchronizedInputProvider v ? new SynchronizedInputPattern(e, v, c) : null);
        Add(table, VirtualizedItemPatternIdentifiers.Pattern, static (e, p, c) => p is IVirtualizedItemProvider v ? new VirtualizedItemPattern(e, v, c) : null);
        Add(table, ItemContainerPatternIdentifiers.Pattern, static (e, p, c) => p is IItemContainerProvider v ? new ItemContainerPattern(e, v, c) : null);
        return table;
    }
}
