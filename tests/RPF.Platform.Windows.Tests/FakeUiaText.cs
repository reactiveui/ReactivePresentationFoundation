// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;

namespace RPF.Platform.Windows.Tests;

/// <summary>A managed text range that records the calls that reach it.</summary>
internal sealed class FakeUiaText : ITextRangeProvider
{
    /// <summary>The attribute whose value differs within the range.</summary>
    public const int MixedAttribute = 1;

    /// <summary>The attribute that the range does not support.</summary>
    public const int UnsupportedAttribute = 2;

    /// <summary>The attribute whose value is a number.</summary>
    public const int NumberAttribute = 3;

    /// <summary>The attribute whose value is a string.</summary>
    public const int StringAttribute = 4;

    /// <summary>The value of the number attribute.</summary>
    public const int NumberValue = 42;

    /// <summary>The value that the comparison of endpoints reports.</summary>
    public const int Comparison = -1;

    /// <summary>The number of units that a move reports.</summary>
    public const int Moved = 2;

    /// <summary>The first number of the bounding rectangles.</summary>
    public const double FirstBound = 1.5;

    /// <summary>The second number of the bounding rectangles.</summary>
    public const double SecondBound = 2.5;

    /// <summary>The third number of the bounding rectangles.</summary>
    public const double ThirdBound = 3.5;

    /// <summary>The fourth number of the bounding rectangles.</summary>
    public const double FourthBound = 4.5;

    /// <summary>The text of the range.</summary>
    public const string Words = "some text";

    /// <summary>Initializes a new instance of the <see cref="FakeUiaText"/> class.</summary>
    /// <param name="name">The name that tells ranges apart.</param>
    /// <param name="log">The log that the calls are written to.</param>
    internal FakeUiaText(string name, List<string> log)
    {
        Name = name;
        Log = log;
    }

    /// <summary>Gets the name that tells ranges apart.</summary>
    internal string Name { get; }

    /// <summary>Gets the log that the calls are written to.</summary>
    internal List<string> Log { get; }

    /// <summary>Gets or sets the element that encloses the range.</summary>
    internal IRawElementProviderSimple? Enclosing { get; set; }

    /// <summary>Gets the elements that the range contains.</summary>
    internal List<IRawElementProviderSimple> Children { get; } = [];

    /// <inheritdoc/>
    public ITextRangeProvider Clone()
    {
        Log.Add($"{Name} clone");
        return new FakeUiaText($"{Name}-copy", Log);
    }

    /// <inheritdoc/>
    public bool Compare(ITextRangeProvider range)
    {
        Log.Add($"{Name} compare {Describe(range)}");
        return range is FakeUiaText other && other.Name == Name;
    }

    /// <inheritdoc/>
    public int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        Log.Add($"{Name} compare endpoints {endpoint} {Describe(targetRange)} {targetEndpoint}");
        return Comparison;
    }

    /// <inheritdoc/>
    public void ExpandToEnclosingUnit(TextUnit unit) => Log.Add($"{Name} expand {unit}");

    /// <inheritdoc/>
    public ITextRangeProvider FindAttribute(int attribute, object value, bool backward)
    {
        Log.Add($"{Name} find attribute {attribute} {value} {backward}");
        return new FakeUiaText("found", Log);
    }

    /// <inheritdoc/>
    public ITextRangeProvider FindText(string text, bool backward, bool ignoreCase)
    {
        Log.Add($"{Name} find text {text} {backward} {ignoreCase}");
        return text == "missing" ? null! : new FakeUiaText("found", Log);
    }

    /// <inheritdoc/>
    public object GetAttributeValue(int attribute) => attribute switch
    {
        MixedAttribute => TextPatternIdentifiers.MixedAttributeValue,
        UnsupportedAttribute => AutomationElementIdentifiers.NotSupported,
        NumberAttribute => NumberValue,
        StringAttribute => Words,
        _ => null!,
    };

    /// <inheritdoc/>
    public double[] GetBoundingRectangles() => [FirstBound, SecondBound, ThirdBound, FourthBound];

    /// <inheritdoc/>
    public IRawElementProviderSimple GetEnclosingElement() => Enclosing!;

    /// <inheritdoc/>
    public string GetText(int maxLength) => maxLength >= 0 && maxLength < Words.Length ? Words[..maxLength] : Words;

    /// <inheritdoc/>
    public int Move(TextUnit unit, int count)
    {
        Log.Add($"{Name} move {unit} {count}");
        return Moved;
    }

    /// <inheritdoc/>
    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count)
    {
        Log.Add($"{Name} move endpoint {endpoint} {unit} {count}");
        return -Moved;
    }

    /// <inheritdoc/>
    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint) =>
        Log.Add($"{Name} move endpoint by range {endpoint} {Describe(targetRange)} {targetEndpoint}");

    /// <inheritdoc/>
    public void Select() => Log.Add($"{Name} select");

    /// <inheritdoc/>
    public void AddToSelection() => Log.Add($"{Name} add");

    /// <inheritdoc/>
    public void RemoveFromSelection() => Log.Add($"{Name} remove");

    /// <inheritdoc/>
    public void ScrollIntoView(bool alignToTop) => Log.Add($"{Name} scroll {alignToTop}");

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetChildren() => [.. Children];

    /// <summary>Names a range for the log.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The name of a fake range, or the type of another one.</returns>
    private static string Describe(ITextRangeProvider range) => range is FakeUiaText fake ? fake.Name : range.GetType().Name;
}
