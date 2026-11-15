// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/Text/TextPatternRange.cs.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Text;

#nullable disable annotations

/// <summary>Represents a span of text in an element that supports the text pattern.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class TextPatternRange
{
    /// <summary>The number of numbers that describe one rectangle.</summary>
    private const int RectLength = 4;

    /// <summary>The position of the top edge after the left edge.</summary>
    private const int TopOffset = 1;

    /// <summary>The position of the width after the left edge.</summary>
    private const int WidthOffset = 2;

    /// <summary>The position of the height after the left edge.</summary>
    private const int HeightOffset = 3;

    /// <summary>The provider that does the work.</summary>
    private readonly ITextRangeProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="TextPatternRange"/> class.</summary>
    /// <param name="pattern">The pattern the range belongs to.</param>
    /// <param name="provider">The provider of the range.</param>
    internal TextPatternRange(TextPattern pattern, ITextRangeProvider provider)
    {
        TextPattern = pattern;
        _provider = provider;
    }

    /// <summary>Gets the text pattern the range belongs to.</summary>
    public TextPattern TextPattern { get; }

    /// <summary>Adds the range to the selection.</summary>
    public void AddToSelection() => _provider.AddToSelection();

    /// <summary>Creates a copy of the range.</summary>
    /// <returns>The copy.</returns>
    public TextPatternRange Clone() => new(TextPattern, _provider.Clone());

    /// <summary>Determines whether a range covers the same text.</summary>
    /// <param name="range">The range.</param>
    /// <returns>True when both ranges have the same endpoints.</returns>
    public bool Compare(TextPatternRange range)
    {
        ArgumentNullException.ThrowIfNull(range);
        return _provider.Compare(range._provider);
    }

    /// <summary>Compares an endpoint of this range with an endpoint of another.</summary>
    /// <param name="endpoint">The endpoint of this range.</param>
    /// <param name="targetRange">The other range.</param>
    /// <param name="targetEndpoint">The endpoint of the other range.</param>
    /// <returns>A negative number, zero or a positive number as this endpoint is before, at or after the other.</returns>
    public int CompareEndpoints(TextPatternRangeEndpoint endpoint, TextPatternRange targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        ArgumentNullException.ThrowIfNull(targetRange);
        return _provider.CompareEndpoints(endpoint, targetRange._provider, targetEndpoint);
    }

    /// <summary>Expands the range to the whole unit it is in.</summary>
    /// <param name="unit">The unit.</param>
    public void ExpandToEnclosingUnit(TextUnit unit) => _provider.ExpandToEnclosingUnit(unit);

    /// <summary>Finds the first subrange that has an attribute value.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <param name="backward">Whether to search backward.</param>
    /// <returns>The subrange, or null.</returns>
    public TextPatternRange FindAttribute(AutomationTextAttribute attribute, object value, bool backward)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        ArgumentNullException.ThrowIfNull(value);
        var found = _provider.FindAttribute(attribute.Id, value, backward);
        return found is null ? null : new(TextPattern, found);
    }

    /// <summary>Finds the first subrange that has a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="backward">Whether to search backward.</param>
    /// <param name="ignoreCase">Whether to ignore case.</param>
    /// <returns>The subrange, or null.</returns>
    public TextPatternRange FindText(string text, bool backward, bool ignoreCase)
    {
        ArgumentNullException.ThrowIfNull(text);
        var found = _provider.FindText(text, backward, ignoreCase);
        return found is null ? null : new(TextPattern, found);
    }

    /// <summary>Gets the value of an attribute over the range.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The value; <see cref="TextPattern.MixedAttributeValue"/> when it varies, or <see cref="AutomationElement.NotSupported"/>.</returns>
    public object GetAttributeValue(AutomationTextAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        var value = _provider.GetAttributeValue(attribute.Id);
        return attribute.Id == TextPattern.CultureAttribute.Id && value is int lcid ? new CultureInfo(lcid) : value;
    }

    /// <summary>Gets the bounding rectangles of the lines of the range.</summary>
    /// <returns>The rectangles.</returns>
    public Rect[] GetBoundingRectangles()
    {
        var numbers = _provider.GetBoundingRectangles();
        if (numbers is null)
        {
            return [];
        }

        var rectangles = new Rect[numbers.Length / RectLength];
        for (var index = 0; index < rectangles.Length; index++)
        {
            rectangles[index] = RectAt(numbers, index * RectLength);
        }

        return rectangles;
    }

    /// <summary>Gets the elements embedded in the range.</summary>
    /// <returns>The elements.</returns>
    public AutomationElement[] GetChildren() => MS.Internal.Automation.Schema.ToElements(_provider.GetChildren());

    /// <summary>Gets the innermost element that encloses the range.</summary>
    /// <returns>The element.</returns>
    public AutomationElement GetEnclosingElement() => AutomationElement.FromProvider(_provider.GetEnclosingElement());

    /// <summary>Gets the text of the range.</summary>
    /// <param name="maxLength">The most characters to return, or -1 for all.</param>
    /// <returns>The text.</returns>
    public string GetText(int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, -1);
        return _provider.GetText(maxLength);
    }

    /// <summary>Moves the range by units of text.</summary>
    /// <param name="unit">The unit.</param>
    /// <param name="count">The number of units; negative to move backward.</param>
    /// <returns>The number of units the range moved.</returns>
    public int Move(TextUnit unit, int count) => _provider.Move(unit, count);

    /// <summary>Moves an endpoint to an endpoint of another range.</summary>
    /// <param name="endpoint">The endpoint of this range.</param>
    /// <param name="targetRange">The other range.</param>
    /// <param name="targetEndpoint">The endpoint of the other range.</param>
    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, TextPatternRange targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        ArgumentNullException.ThrowIfNull(targetRange);
        _provider.MoveEndpointByRange(endpoint, targetRange._provider, targetEndpoint);
    }

    /// <summary>Moves an endpoint by units of text.</summary>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="count">The number of units; negative to move backward.</param>
    /// <returns>The number of units the endpoint moved.</returns>
    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count) => _provider.MoveEndpointByUnit(endpoint, unit, count);

    /// <summary>Removes the range from the selection.</summary>
    public void RemoveFromSelection() => _provider.RemoveFromSelection();

    /// <summary>Scrolls the range into view.</summary>
    /// <param name="alignToTop">Whether to align the start of the range with the top of the view.</param>
    public void ScrollIntoView(bool alignToTop) => _provider.ScrollIntoView(alignToTop);

    /// <summary>Selects the range.</summary>
    public void Select() => _provider.Select();

    /// <summary>Reads a rectangle from four consecutive numbers.</summary>
    /// <param name="numbers">The numbers.</param>
    /// <param name="start">The position of the left edge.</param>
    /// <returns>The rectangle.</returns>
    private static Rect RectAt(double[] numbers, int start) => new(numbers[start], numbers[start + TopOffset], numbers[start + WidthOffset], numbers[start + HeightOffset]);
}
