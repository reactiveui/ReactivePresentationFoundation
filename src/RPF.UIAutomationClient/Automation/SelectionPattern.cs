// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the selection pattern.</summary>
public class SelectionPattern : BasePattern
{
    /// <summary>The can select multiple property value.</summary>
    public static readonly AutomationProperty CanSelectMultipleProperty;

    /// <summary>The invalidated event value.</summary>
    public static readonly AutomationEvent InvalidatedEvent;

    /// <summary>The is selection required property value.</summary>
    public static readonly AutomationProperty IsSelectionRequiredProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>The selection property value.</summary>
    public static readonly AutomationProperty SelectionProperty;

    /// <summary>Gets the cached.</summary>
    public SelectionPatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public SelectionPatternInformation Current { get; }

    /// <summary>Represents the selection pattern information.</summary>
    [SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct SelectionPatternInformation
    {
        /// <summary>Gets a value indicating whether can select multiple applies.</summary>
        public bool CanSelectMultiple { get; }

        /// <summary>Gets a value indicating whether is selection required applies.</summary>
        public bool IsSelectionRequired { get; }

        /// <summary>Gets the selection.</summary>
        /// <returns>The automation element.</returns>
        public AutomationElement[] GetSelection() => throw new NotSupportedException("SelectionPatternInformation.GetSelection is not implemented by RPF yet.");
    }
}
