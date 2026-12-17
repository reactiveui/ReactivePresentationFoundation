// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;

namespace RPF.UiaInterop.Benchmarks;

/// <summary>A managed text provider and text range that answer from fixed values and do not allocate, so that a measurement holds the cost of the crossing.</summary>
internal sealed class QuietText : ITextProvider, ITextRangeProvider, IItemContainerProvider
{
    /// <summary>The attribute whose value is a number.</summary>
    internal const int NumberAttribute = 1;

    /// <summary>The attribute whose value differs within the range.</summary>
    internal const int MixedAttribute = 2;

    /// <summary>The number that the number attribute reports.</summary>
    internal const int NumberValue = 42;

    /// <summary>The selection, which holds this range.</summary>
    private readonly ITextRangeProvider[] _selection;

    /// <summary>The rectangles of the range.</summary>
    private readonly double[] _rectangles = [1, 2, 3, 4, 5, 6, 7, 8];

    /// <summary>The boxed number that the number attribute reports.</summary>
    private readonly object _number = NumberValue;

    /// <summary>Initializes a new instance of the <see cref="QuietText"/> class.</summary>
    internal QuietText() => _selection = [this];

    /// <inheritdoc/>
    public ITextRangeProvider DocumentRange => this;

    /// <inheritdoc/>
    public SupportedTextSelection SupportedTextSelection => SupportedTextSelection.Single;

    /// <summary>Gets or sets the item that the item container finds.</summary>
    internal IRawElementProviderSimple? Item { get; set; }

    /// <inheritdoc/>
    public ITextRangeProvider[] GetSelection() => _selection;

    /// <inheritdoc/>
    public ITextRangeProvider[] GetVisibleRanges() => _selection;

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement) => this;

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromPoint(Point screenLocation) => this;

    /// <inheritdoc/>
    public ITextRangeProvider Clone() => this;

    /// <inheritdoc/>
    public bool Compare(ITextRangeProvider range) => ReferenceEquals(range, this);

    /// <inheritdoc/>
    public int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint) => 0;

    /// <inheritdoc/>
    public void ExpandToEnclosingUnit(TextUnit unit)
    {
    }

    /// <inheritdoc/>
    public ITextRangeProvider FindAttribute(int attribute, object value, bool backward) => this;

    /// <inheritdoc/>
    public ITextRangeProvider FindText(string text, bool backward, bool ignoreCase) => this;

    /// <inheritdoc/>
    public object GetAttributeValue(int attribute) => attribute == MixedAttribute ? TextPatternIdentifiers.MixedAttributeValue : _number;

    /// <inheritdoc/>
    public double[] GetBoundingRectangles() => _rectangles;

    /// <inheritdoc/>
    public IRawElementProviderSimple GetEnclosingElement() => Item!;

    /// <inheritdoc/>
    public string GetText(int maxLength) => string.Empty;

    /// <inheritdoc/>
    public int Move(TextUnit unit, int count) => count;

    /// <inheritdoc/>
    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count) => count;

    /// <inheritdoc/>
    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
    }

    /// <inheritdoc/>
    public void Select()
    {
    }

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

    /// <inheritdoc/>
    public IRawElementProviderSimple FindItemByProperty(IRawElementProviderSimple startAfter, int propertyId, object value) => Item!;
}
