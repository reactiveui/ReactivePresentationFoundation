// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/SelectionItemPattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the selection item pattern.</summary>
public class SelectionItemPattern : BasePattern
{
    /// <summary>The element added to selection event value.</summary>
    public static readonly AutomationEvent ElementAddedToSelectionEvent = SelectionItemPatternIdentifiers.ElementAddedToSelectionEvent;

    /// <summary>The element removed from selection event value.</summary>
    public static readonly AutomationEvent ElementRemovedFromSelectionEvent = SelectionItemPatternIdentifiers.ElementRemovedFromSelectionEvent;

    /// <summary>The element selected event value.</summary>
    public static readonly AutomationEvent ElementSelectedEvent = SelectionItemPatternIdentifiers.ElementSelectedEvent;

    /// <summary>The is selected property value.</summary>
    public static readonly AutomationProperty IsSelectedProperty = SelectionItemPatternIdentifiers.IsSelectedProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = SelectionItemPatternIdentifiers.Pattern;

    /// <summary>The selection container property value.</summary>
    public static readonly AutomationProperty SelectionContainerProperty = SelectionItemPatternIdentifiers.SelectionContainerProperty;

    /// <summary>The provider that does the work.</summary>
    private readonly ISelectionItemProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="SelectionItemPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal SelectionItemPattern(AutomationElement element, ISelectionItemProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Gets the information the cache request stored.</summary>
    public SelectionItemPatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public SelectionItemPatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>Adds the element to the selection.</summary>
    public void AddToSelection()
    {
        RequireCurrent();
        _provider.AddToSelection();
    }

    /// <summary>Removes the element from the selection.</summary>
    public void RemoveFromSelection()
    {
        RequireCurrent();
        _provider.RemoveFromSelection();
    }

    /// <summary>Selects the element and clears the selection of its siblings.</summary>
    public void Select()
    {
        RequireCurrent();
        _provider.Select();
    }

    /// <summary>The properties of the selection item pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct SelectionItemPatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="SelectionItemPatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal SelectionItemPatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets a value indicating whether the element is selected.</summary>
        public bool IsSelected => (bool)_element.GetPatternValue(IsSelectedProperty, _cached);

        /// <summary>Gets the container that holds the selection.</summary>
        public AutomationElement SelectionContainer => (AutomationElement)_element.GetPatternValue(SelectionContainerProperty, _cached);
    }
}
