// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.UiaInterop.Benchmarks;

/// <summary>
/// Measures the calls of the managed views of native text and item container patterns. The native objects are the bridge objects of managed providers,
/// so each call crosses the function table twice: into the bridge and back to the managed provider.
/// </summary>
public class UiaNativeTextBenchmarks
{
    /// <summary>The number that the attribute search passes, boxed once.</summary>
    private static readonly object Number = QuietText.NumberValue;

    /// <summary>The native text range.</summary>
    private ITextRangeProvider _range = null!;

    /// <summary>The native text provider.</summary>
    private ITextProvider _text = null!;

    /// <summary>The native item container.</summary>
    private IItemContainerProvider _container = null!;

    /// <summary>Creates the bridge, the managed providers and the native views of them.</summary>
    [GlobalSetup]
    public void Setup()
    {
        FakeUiaServices services = new();
        UiaBridge bridge = new(services, new InlineUiaThread());
        QuietText text = new() { Item = new QuietElement() };
        QuietElement element = new() { Patterns = text };
        var native = UiaNativeProvider.Wrap(services, bridge.Wrap(element).Acquire(UiaElementVtables.SimpleIid));
        _text = (ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id);
        _range = _text.DocumentRange;
        _container = (IItemContainerProvider)native.GetPatternProvider(ItemContainerPatternIdentifiers.Pattern.Id);
    }

    /// <summary>Reads a number attribute: a <c>VARIANT</c> filled by the bridge and read back.</summary>
    /// <returns>The value.</returns>
    [Benchmark]
    public object GetAttributeValue() => _range.GetAttributeValue(QuietText.NumberAttribute);

    /// <summary>Reads a mixed attribute: the reserved object of UI Automation, recognized and turned into the managed value.</summary>
    /// <returns>The value.</returns>
    [Benchmark]
    public object GetMixedAttributeValue() => _range.GetAttributeValue(QuietText.MixedAttribute);

    /// <summary>Searches a number attribute: the value passed as a <c>VARIANT</c> by value and the found range wrapped.</summary>
    /// <returns>The found range.</returns>
    [Benchmark]
    public ITextRangeProvider FindAttribute() => _range.FindAttribute(QuietText.NumberAttribute, Number, false);

    /// <summary>Searches an item by its name: the value passed as a <c>VARIANT</c> holding a <c>BSTR</c> and the found element wrapped.</summary>
    /// <returns>The found element.</returns>
    [Benchmark]
    public IRawElementProviderSimple FindItemByProperty() => _container.FindItemByProperty(null!, AutomationElementIdentifiers.NameProperty.Id, "item");

    /// <summary>Reads the selection: a <c>SAFEARRAY</c> of one range.</summary>
    /// <returns>The ranges.</returns>
    [Benchmark]
    public ITextRangeProvider[] GetSelection() => _text.GetSelection();

    /// <summary>Reads the rectangles of the range: a <c>SAFEARRAY</c> of eight numbers.</summary>
    /// <returns>The numbers.</returns>
    [Benchmark]
    public double[] GetBoundingRectangles() => _range.GetBoundingRectangles();

    /// <summary>Moves the range: two integers in and one out, without values to convert.</summary>
    /// <returns>The units moved.</returns>
    [Benchmark]
    public int Move() => _range.Move(System.Windows.Automation.Text.TextUnit.Word, 1);
}
