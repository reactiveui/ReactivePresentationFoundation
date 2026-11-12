// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation.Text;

#nullable disable annotations

/// <summary>Represents the text pattern range.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class TextPatternRange
{
    /// <summary>Gets the text pattern.</summary>
    public TextPattern TextPattern { get; }

    /// <summary>Performs the add to selection operation.</summary>
    public void AddToSelection() => throw new NotSupportedException("TextPatternRange.AddToSelection is not implemented by RPF yet.");

    /// <summary>Performs the clone operation.</summary>
    /// <returns>The text pattern range.</returns>
    public TextPatternRange Clone() => throw new NotSupportedException("TextPatternRange.Clone is not implemented by RPF yet.");

    /// <summary>Performs the compare operation.</summary>
    /// <param name="range">The range.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public bool Compare(TextPatternRange range) => throw new NotSupportedException("TextPatternRange.Compare is not implemented by RPF yet.");

    /// <summary>Performs the compare endpoints operation.</summary>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="targetRange">The target range.</param>
    /// <param name="targetEndpoint">The target endpoint.</param>
    /// <returns>The int32.</returns>
    public int CompareEndpoints(TextPatternRangeEndpoint endpoint, TextPatternRange targetRange, TextPatternRangeEndpoint targetEndpoint) =>
        throw new NotSupportedException("TextPatternRange.CompareEndpoints is not implemented by RPF yet.");

    /// <summary>Performs the expand to enclosing unit operation.</summary>
    /// <param name="unit">The unit.</param>
    public void ExpandToEnclosingUnit(TextUnit unit) => throw new NotSupportedException("TextPatternRange.ExpandToEnclosingUnit is not implemented by RPF yet.");

    /// <summary>Performs the find attribute operation.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <param name="backward">The backward.</param>
    /// <returns>The text pattern range.</returns>
    public TextPatternRange FindAttribute(AutomationTextAttribute attribute, object value, bool backward) =>
        throw new NotSupportedException("TextPatternRange.FindAttribute is not implemented by RPF yet.");

    /// <summary>Performs the find text operation.</summary>
    /// <param name="text">The text.</param>
    /// <param name="backward">The backward.</param>
    /// <param name="ignoreCase">The ignore case.</param>
    /// <returns>The text pattern range.</returns>
    public TextPatternRange FindText(string text, bool backward, bool ignoreCase) => throw new NotSupportedException("TextPatternRange.FindText is not implemented by RPF yet.");

    /// <summary>Gets the attribute value.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The object.</returns>
    public object GetAttributeValue(AutomationTextAttribute attribute) => throw new NotSupportedException("TextPatternRange.GetAttributeValue is not implemented by RPF yet.");

    /// <summary>Gets the bounding rectangles.</summary>
    /// <returns>The rect.</returns>
    public Rect[] GetBoundingRectangles() => throw new NotSupportedException("TextPatternRange.GetBoundingRectangles is not implemented by RPF yet.");

    /// <summary>Gets the children.</summary>
    /// <returns>The automation element.</returns>
    public AutomationElement[] GetChildren() => throw new NotSupportedException("TextPatternRange.GetChildren is not implemented by RPF yet.");

    /// <summary>Gets the enclosing element.</summary>
    /// <returns>The automation element.</returns>
    public AutomationElement GetEnclosingElement() => throw new NotSupportedException("TextPatternRange.GetEnclosingElement is not implemented by RPF yet.");

    /// <summary>Gets the text.</summary>
    /// <param name="maxLength">The max length.</param>
    /// <returns>The string.</returns>
    public string GetText(int maxLength) => throw new NotSupportedException("TextPatternRange.GetText is not implemented by RPF yet.");

    /// <summary>Performs the move operation.</summary>
    /// <param name="unit">The unit.</param>
    /// <param name="count">The count.</param>
    /// <returns>The int32.</returns>
    public int Move(TextUnit unit, int count) => throw new NotSupportedException("TextPatternRange.Move is not implemented by RPF yet.");

    /// <summary>Performs the move endpoint by range operation.</summary>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="targetRange">The target range.</param>
    /// <param name="targetEndpoint">The target endpoint.</param>
    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, TextPatternRange targetRange, TextPatternRangeEndpoint targetEndpoint) =>
        throw new NotSupportedException("TextPatternRange.MoveEndpointByRange is not implemented by RPF yet.");

    /// <summary>Performs the move endpoint by unit operation.</summary>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="count">The count.</param>
    /// <returns>The int32.</returns>
    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count) =>
        throw new NotSupportedException("TextPatternRange.MoveEndpointByUnit is not implemented by RPF yet.");

    /// <summary>Performs the remove from selection operation.</summary>
    public void RemoveFromSelection() => throw new NotSupportedException("TextPatternRange.RemoveFromSelection is not implemented by RPF yet.");

    /// <summary>Performs the scroll into view operation.</summary>
    /// <param name="alignToTop">The align to top.</param>
    public void ScrollIntoView(bool alignToTop) => throw new NotSupportedException("TextPatternRange.ScrollIntoView is not implemented by RPF yet.");

    /// <summary>Performs the select operation.</summary>
    public void Select() => throw new NotSupportedException("TextPatternRange.Select is not implemented by RPF yet.");
}
