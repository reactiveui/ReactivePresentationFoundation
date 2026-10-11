// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;

namespace RPF.UIAutomationClient.Tests;

/// <summary>A range of the text of the fake text element; it counts every unit as one character.</summary>
internal sealed class FakeTextRange : ITextRangeProvider
{
    /// <summary>The element the range belongs to.</summary>
    private readonly FakeTextProvider _owner;

    /// <summary>Initializes a new instance of the <see cref="FakeTextRange"/> class without an owner, which holds the empty initial selection of the element.</summary>
    /// <param name="start">The first character.</param>
    /// <param name="end">The position after the last character.</param>
    internal FakeTextRange(int start, int end)
        : this(null!, start, end)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FakeTextRange"/> class.</summary>
    /// <param name="owner">The element.</param>
    /// <param name="start">The first character.</param>
    /// <param name="end">The position after the last character.</param>
    internal FakeTextRange(FakeTextProvider owner, int start, int end)
    {
        _owner = owner;
        Start = start;
        End = end;
    }

    /// <summary>Gets the first character.</summary>
    internal int Start { get; private set; }

    /// <summary>Gets the position after the last character.</summary>
    internal int End { get; private set; }

    /// <inheritdoc/>
    public ITextRangeProvider Clone() => new FakeTextRange(_owner, Start, End);

    /// <inheritdoc/>
    public bool Compare(ITextRangeProvider range) => range is FakeTextRange other && other.Start == Start && other.End == End;

    /// <inheritdoc/>
    public int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        var target = (FakeTextRange)targetRange;
        return Position(endpoint).CompareTo(target.Position(targetEndpoint));
    }

    /// <inheritdoc/>
    public void ExpandToEnclosingUnit(TextUnit unit)
    {
        if (unit != TextUnit.Word)
        {
            (Start, End) = (0, FakeTextProvider.Content.Length);
            return;
        }

        var start = FakeTextProvider.Content.LastIndexOf(' ', Math.Max(Start - 1, 0)) + 1;
        var end = FakeTextProvider.Content.IndexOf(' ', Start);
        (Start, End) = (start, end < 0 ? FakeTextProvider.Content.Length : end);
    }

    /// <inheritdoc/>
    public ITextRangeProvider FindAttribute(int attribute, object value, bool backward) => null!;

    /// <inheritdoc/>
    public ITextRangeProvider FindText(string text, bool backward, bool ignoreCase)
    {
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var segment = FakeTextProvider.Content.Substring(Start, End - Start);
        var index = backward ? segment.LastIndexOf(text, comparison) : segment.IndexOf(text, comparison);
        return index < 0 ? null! : new FakeTextRange(_owner, Start + index, Start + index + text.Length);
    }

    /// <inheritdoc/>
    public object GetAttributeValue(int attribute) =>
        attribute == TextPatternIdentifiers.CultureAttribute.Id ? FakeTextProvider.UsLocale : AutomationElementIdentifiers.NotSupported;

    /// <inheritdoc/>
    public double[] GetBoundingRectangles() => [Start, 0, End - Start, 1, End, 0, 1, 1];

    /// <inheritdoc/>
    public IRawElementProviderSimple GetEnclosingElement() => _owner;

    /// <inheritdoc/>
    public string GetText(int maxLength)
    {
        var length = maxLength < 0 ? End - Start : Math.Min(maxLength, End - Start);
        return FakeTextProvider.Content.Substring(Start, length);
    }

    /// <inheritdoc/>
    public int Move(TextUnit unit, int count)
    {
        var moved = Math.Clamp(Start + count, 0, FakeTextProvider.Content.Length - (End - Start)) - Start;
        Start += moved;
        End += moved;
        return moved;
    }

    /// <inheritdoc/>
    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count)
    {
        var before = Position(endpoint);
        var after = Math.Clamp(before + count, 0, FakeTextProvider.Content.Length);
        SetPosition(endpoint, after);
        return after - before;
    }

    /// <inheritdoc/>
    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint) =>
        SetPosition(endpoint, ((FakeTextRange)targetRange).Position(targetEndpoint));

    /// <inheritdoc/>
    public void Select() => _owner.Select(this);

    /// <inheritdoc/>
    public void AddToSelection()
    {
    }

    /// <inheritdoc/>
    public void RemoveFromSelection()
    {
    }

    /// <inheritdoc/>
    public void ScrollIntoView(bool alignToTop)
    {
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetChildren() => [];

    /// <summary>Gets an endpoint.</summary>
    /// <param name="endpoint">The endpoint.</param>
    /// <returns>The position.</returns>
    private int Position(TextPatternRangeEndpoint endpoint) => endpoint == TextPatternRangeEndpoint.Start ? Start : End;

    /// <summary>Sets an endpoint and keeps the range from turning around.</summary>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="position">The position.</param>
    private void SetPosition(TextPatternRangeEndpoint endpoint, int position)
    {
        if (endpoint == TextPatternRangeEndpoint.Start)
        {
            Start = position;
            End = Math.Max(End, position);
            return;
        }

        End = position;
        Start = Math.Min(Start, position);
    }
}
