// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the selection item pattern.</summary>
public class SelectionItemPattern : BasePattern
{
    /// <summary>The element added to selection event value.</summary>
    public static readonly AutomationEvent ElementAddedToSelectionEvent;

    /// <summary>The element removed from selection event value.</summary>
    public static readonly AutomationEvent ElementRemovedFromSelectionEvent;

    /// <summary>The element selected event value.</summary>
    public static readonly AutomationEvent ElementSelectedEvent;

    /// <summary>The is selected property value.</summary>
    public static readonly AutomationProperty IsSelectedProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>The selection container property value.</summary>
    public static readonly AutomationProperty SelectionContainerProperty;

    /// <summary>Gets the cached.</summary>
    public SelectionItemPatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public SelectionItemPatternInformation Current { get; }

    /// <summary>Performs the add to selection operation.</summary>
    public void AddToSelection() => throw new NotSupportedException("SelectionItemPattern.AddToSelection is not implemented by RPF yet.");

    /// <summary>Performs the remove from selection operation.</summary>
    public void RemoveFromSelection() => throw new NotSupportedException("SelectionItemPattern.RemoveFromSelection is not implemented by RPF yet.");

    /// <summary>Performs the select operation.</summary>
    public void Select() => throw new NotSupportedException("SelectionItemPattern.Select is not implemented by RPF yet.");

    /// <summary>Represents the selection item pattern information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct SelectionItemPatternInformation
    {
        /// <summary>Gets a value indicating whether is selected applies.</summary>
        public bool IsSelected { get; }

        /// <summary>Gets the selection container.</summary>
        public AutomationElement SelectionContainer { get; }
    }
}
