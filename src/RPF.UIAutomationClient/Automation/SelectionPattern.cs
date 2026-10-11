// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/SelectionPattern.cs.

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the selection pattern.</summary>
public class SelectionPattern : BasePattern
{
    /// <summary>The can select multiple property value.</summary>
    public static readonly AutomationProperty CanSelectMultipleProperty = SelectionPatternIdentifiers.CanSelectMultipleProperty;

    /// <summary>The invalidated event value.</summary>
    public static readonly AutomationEvent InvalidatedEvent = SelectionPatternIdentifiers.InvalidatedEvent;

    /// <summary>The is selection required property value.</summary>
    public static readonly AutomationProperty IsSelectionRequiredProperty = SelectionPatternIdentifiers.IsSelectionRequiredProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = SelectionPatternIdentifiers.Pattern;

    /// <summary>The selection property value.</summary>
    public static readonly AutomationProperty SelectionProperty = SelectionPatternIdentifiers.SelectionProperty;

    /// <summary>Initializes a new instance of the <see cref="SelectionPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal SelectionPattern(AutomationElement element, bool cached)
        : base(element, cached)
    {
    }

    /// <summary>Gets the information the cache request stored.</summary>
    public SelectionPatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public SelectionPatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>The properties of the selection pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct SelectionPatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="SelectionPatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal SelectionPatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets a value indicating whether more than one item can be selected.</summary>
        public bool CanSelectMultiple => (bool)_element.GetPatternValue(CanSelectMultipleProperty, _cached);

        /// <summary>Gets a value indicating whether an item must be selected.</summary>
        public bool IsSelectionRequired => (bool)_element.GetPatternValue(IsSelectionRequiredProperty, _cached);

        /// <summary>Gets the selected items.</summary>
        /// <returns>The items.</returns>
        public AutomationElement[] GetSelection() => (AutomationElement[])_element.GetPatternValue(SelectionProperty, _cached);
    }
}
