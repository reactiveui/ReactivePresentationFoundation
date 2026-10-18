// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Windows.Automation.Text;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Represents a span of text in a text provider.</summary>
[ComVisible(true)]
[Guid("5347ad7b-c355-46f8-aff5-909033582f63")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITextRangeProvider
{
    /// <summary>Creates an independent range covering the same span of text.</summary>
    /// <returns>The new range.</returns>
    ITextRangeProvider Clone();

    /// <summary>Compares this range with another range.</summary>
    /// <param name="range">The range from the same text provider to compare.</param>
    /// <returns>Whether the ranges span the same text.</returns>
    [return: MarshalAs(UnmanagedType.Bool)]
    bool Compare(ITextRangeProvider range);

    /// <summary>Compares an endpoint with an endpoint of another range.</summary>
    /// <param name="endpoint">The endpoint of this range to compare.</param>
    /// <param name="targetRange">The other range from the same text provider.</param>
    /// <param name="targetEndpoint">The endpoint of the other range to compare.</param>
    /// <returns>A negative value, zero, or a positive value for an earlier, equal, or later endpoint.</returns>
    int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint);

    /// <summary>Expands the range to an integral number of enclosing text units.</summary>
    /// <param name="unit">The text unit.</param>
    void ExpandToEnclosingUnit(TextUnit unit);

    /// <summary>Finds a subrange with the specified text attribute.</summary>
    /// <param name="attribute">The attribute identifier.</param>
    /// <param name="value">The attribute value to find.</param>
    /// <param name="backward">Whether to search backward.</param>
    /// <returns>The matching subrange, or null if none exists.</returns>
    ITextRangeProvider FindAttribute(int attribute, object value, [MarshalAs(UnmanagedType.Bool)] bool backward);

    /// <summary>Finds an occurrence of text within the range.</summary>
    /// <param name="text">The text to find.</param>
    /// <param name="backward">Whether to search backward.</param>
    /// <param name="ignoreCase">Whether to ignore case.</param>
    /// <returns>The matching subrange, or null if none exists.</returns>
    ITextRangeProvider FindText(string text, [MarshalAs(UnmanagedType.Bool)] bool backward, [MarshalAs(UnmanagedType.Bool)] bool ignoreCase);

    /// <summary>Gets the value of a text attribute across the range.</summary>
    /// <param name="attribute">The attribute identifier.</param>
    /// <returns>The attribute value, or the mixed attribute value if it varies across the range.</returns>
    object GetAttributeValue(int attribute);

    /// <summary>Gets bounding rectangles for visible portions of the range.</summary>
    /// <returns>The bounding rectangles, or an empty array if none are available.</returns>
    double[] GetBoundingRectangles();

    /// <summary>Gets the innermost element that encloses the range.</summary>
    /// <returns>The enclosing element.</returns>
    IRawElementProviderSimple GetEnclosingElement();

    /// <summary>Gets the text of the range.</summary>
    /// <param name="maxLength">The maximum length to return, or -1 for no limit.</param>
    /// <returns>The text, truncated to the requested limit.</returns>
    string GetText(int maxLength);

    /// <summary>Moves the range by the requested number of text units.</summary>
    /// <param name="unit">The text unit for moving.</param>
    /// <param name="count">The signed number of units to move.</param>
    /// <returns>The number of units actually moved.</returns>
    int Move(TextUnit unit, int count);

    /// <summary>Moves an endpoint by the requested number of text units.</summary>
    /// <param name="endpoint">The endpoint to move.</param>
    /// <param name="unit">The text unit for moving.</param>
    /// <param name="count">The signed number of units to move.</param>
    /// <returns>The number of units actually moved.</returns>
    int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count);

    /// <summary>Moves an endpoint to an endpoint of another range.</summary>
    /// <param name="endpoint">The endpoint to move.</param>
    /// <param name="targetRange">The other range from the same text provider.</param>
    /// <param name="targetEndpoint">The endpoint of the other range.</param>
    void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint);

    /// <summary>Selects the text of the range.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1716", Justification = "Select is the canonical WPF interface member name.")]
    void Select();

    /// <summary>Adds the text of the range to the current selection.</summary>
    void AddToSelection();

    /// <summary>Removes the text of the range from the current selection.</summary>
    void RemoveFromSelection();

    /// <summary>Scrolls the range into the viewport.</summary>
    /// <param name="alignToTop">Whether to align the range with the top of the viewport.</param>
    void ScrollIntoView([MarshalAs(UnmanagedType.Bool)] bool alignToTop);

    /// <summary>Gets the child elements that overlap the range.</summary>
    /// <returns>The child elements, or null or an empty array if there are none.</returns>
    IRawElementProviderSimple[] GetChildren();
}
