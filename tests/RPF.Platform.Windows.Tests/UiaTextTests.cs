// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Drives the native text and text range objects through their function tables and checks that each call reaches the managed provider with the same values.</summary>
public sealed class UiaTextTests
{
    /// <summary>The index of <c>GetPatternProvider</c> in <c>IRawElementProviderSimple</c>.</summary>
    private const int PatternMethod = 1;

    /// <summary>The index of <c>GetSelection</c> in <c>ITextProvider</c>.</summary>
    private const int SelectionMethod = 0;

    /// <summary>The index of <c>GetVisibleRanges</c> in <c>ITextProvider</c>.</summary>
    private const int VisibleMethod = 1;

    /// <summary>The index of <c>RangeFromChild</c> in <c>ITextProvider</c>.</summary>
    private const int FromChildMethod = 2;

    /// <summary>The index of <c>RangeFromPoint</c> in <c>ITextProvider</c>.</summary>
    private const int FromPointMethod = 3;

    /// <summary>The index of <c>get_DocumentRange</c> in <c>ITextProvider</c>.</summary>
    private const int DocumentMethod = 4;

    /// <summary>The index of <c>get_SupportedTextSelection</c> in <c>ITextProvider</c>.</summary>
    private const int SupportedMethod = 5;

    /// <summary>The index of <c>RangeFromAnnotation</c> in <c>ITextProvider2</c>.</summary>
    private const int FromAnnotationMethod = 6;

    /// <summary>The index of <c>GetCaretRange</c> in <c>ITextProvider2</c>.</summary>
    private const int CaretMethod = 7;

    /// <summary>The index of <c>Clone</c> in <c>ITextRangeProvider</c>.</summary>
    private const int CloneMethod = 0;

    /// <summary>The index of <c>Compare</c> in <c>ITextRangeProvider</c>.</summary>
    private const int CompareMethod = 1;

    /// <summary>The index of <c>CompareEndpoints</c> in <c>ITextRangeProvider</c>.</summary>
    private const int CompareEndpointsMethod = 2;

    /// <summary>The index of <c>ExpandToEnclosingUnit</c> in <c>ITextRangeProvider</c>.</summary>
    private const int ExpandMethod = 3;

    /// <summary>The index of <c>FindAttribute</c> in <c>ITextRangeProvider</c>.</summary>
    private const int FindAttributeMethod = 4;

    /// <summary>The index of <c>FindText</c> in <c>ITextRangeProvider</c>.</summary>
    private const int FindTextMethod = 5;

    /// <summary>The index of <c>GetAttributeValue</c> in <c>ITextRangeProvider</c>.</summary>
    private const int AttributeMethod = 6;

    /// <summary>The index of <c>GetBoundingRectangles</c> in <c>ITextRangeProvider</c>.</summary>
    private const int RectanglesMethod = 7;

    /// <summary>The index of <c>GetEnclosingElement</c> in <c>ITextRangeProvider</c>.</summary>
    private const int EnclosingMethod = 8;

    /// <summary>The index of <c>GetText</c> in <c>ITextRangeProvider</c>.</summary>
    private const int TextMethod = 9;

    /// <summary>The index of <c>Move</c> in <c>ITextRangeProvider</c>.</summary>
    private const int MoveMethod = 10;

    /// <summary>The index of <c>MoveEndpointByUnit</c> in <c>ITextRangeProvider</c>.</summary>
    private const int MoveEndpointMethod = 11;

    /// <summary>The index of <c>MoveEndpointByRange</c> in <c>ITextRangeProvider</c>.</summary>
    private const int MoveByRangeMethod = 12;

    /// <summary>The index of <c>Select</c> in <c>ITextRangeProvider</c>.</summary>
    private const int SelectMethod = 13;

    /// <summary>The index of <c>AddToSelection</c> in <c>ITextRangeProvider</c>.</summary>
    private const int AddMethod = 14;

    /// <summary>The index of <c>RemoveFromSelection</c> in <c>ITextRangeProvider</c>.</summary>
    private const int RemoveMethod = 15;

    /// <summary>The index of <c>ScrollIntoView</c> in <c>ITextRangeProvider</c>.</summary>
    private const int ScrollMethod = 16;

    /// <summary>The index of <c>GetChildren</c> in <c>ITextRangeProvider</c>.</summary>
    private const int ChildrenMethod = 17;

    /// <summary>The index of <c>ShowContextMenu</c> in <c>ITextRangeProvider2</c>.</summary>
    private const int ContextMenuMethod = 18;

    /// <summary>The number of characters that the text call asks for.</summary>
    private const int Characters = 4;

    /// <summary>The count of units of the move calls.</summary>
    private const int UnitCount = 3;

    /// <summary>The number of ranges that the visible ranges hand out.</summary>
    private const int VisibleCount = 2;

    /// <summary>The screen position of the point of the range call.</summary>
    private const double PointX = 5.5;

    /// <summary>The screen position of the point of the range call.</summary>
    private const double PointY = 6.5;

    /// <summary>Verifies that the text pattern answers both interfaces and that the second pattern identifier reaches the same provider.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TextPatternAnswersBothInterfaces()
    {
        var (_, element, _, _) = Create();
        var text = Pattern(element, TextPatternIdentifiers.Pattern.Id);
        var text2 = Pattern(element, UiaConstants.Text2PatternId);
        await Assert.That(text).IsNotEqualTo((nint)0);
        await Assert.That(text2).IsNotEqualTo((nint)0);
        await Assert.That(UiaCalls.Query(text, UiaTextPattern.Iid2)).IsNotEqualTo((nint)0);
        await Assert.That(UiaCalls.Query(text2, UiaTextPattern.Iid)).IsNotEqualTo((nint)0);
    }

    /// <summary>Verifies the members of the text provider: the arrays of ranges, the document range, the points and the children.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TextProvider()
    {
        var (bridge, element, _, provider) = Create();
        var services = (FakeUiaServices)bridge.Services;
        var text = Pattern(element, TextPatternIdentifiers.Pattern.Id);
        await Assert.That(UiaCalls.Get(text, SelectionMethod, out nint selection)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(text, VisibleMethod, out nint visible)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(text, DocumentMethod, out nint document)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(text, SupportedMethod, out int supported)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaTextCalls.GetWithPoint(text, FromPointMethod, new() { X = PointX, Y = PointY }, out nint byPoint)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaTextCalls.GetWithPointer(text, FromChildMethod, element, out nint child)).IsEqualTo(OleConstants.Ok);
        await Assert.That(services.VectorLength(selection)).IsEqualTo(1);
        await Assert.That(services.VectorLength(visible)).IsEqualTo(VisibleCount);
        await Assert.That(document).IsNotEqualTo((nint)0);
        await Assert.That(supported).IsEqualTo((int)SupportedTextSelection.Multiple);
        await Assert.That(byPoint).IsNotEqualTo((nint)0);
        await Assert.That(child).IsNotEqualTo((nint)0);
        await Assert.That(provider.Log).Contains($"from point {PointX} {PointY}");
        await Assert.That(provider.Log).Contains("from child True");
        services.FreeArray(selection);
        services.FreeArray(visible);
    }

    /// <summary>Verifies that the caret is the start of the first selected range and that annotations are not supported.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TextProvider2()
    {
        var (_, element, _, provider) = Create();
        var text = Pattern(element, UiaConstants.Text2PatternId);
        await Assert.That(UiaTextCalls.GetCaret(text, CaretMethod, out var active, out var caret)).IsEqualTo(OleConstants.Ok);
        await Assert.That(active).IsEqualTo(1);
        await Assert.That(caret).IsNotEqualTo((nint)0);
        await Assert.That(provider.Log).Contains("selection clone");
        await Assert.That(UiaTextCalls.GetWithPointer(text, FromAnnotationMethod, element, out nint annotation)).IsEqualTo(UiaConstants.NotSupported);
        await Assert.That(annotation).IsEqualTo((nint)0);
        provider.Selection.Clear();
        await Assert.That(UiaTextCalls.GetCaret(text, CaretMethod, out active, out caret)).IsEqualTo(OleConstants.Ok);
        await Assert.That((active, caret)).IsEqualTo((0, (nint)0));
    }

    /// <summary>Verifies the calls of a text range that return numbers, text and elements.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RangeReads()
    {
        var (bridge, range, fake, log) = CreateRange();
        var services = (FakeUiaServices)bridge.Services;
        FakeUiaElement enclosing = new();
        FakeUiaElement childElement = new();
        fake.Enclosing = enclosing;
        fake.Children.Add(childElement);
        await Assert.That(UiaCalls.Get(range, EnclosingMethod, out nint owner)).IsEqualTo(OleConstants.Ok);
        await Assert.That(owner).IsEqualTo(bridge.Wrap(enclosing).Acquire(UiaElementVtables.SimpleIid));
        await Assert.That(UiaCalls.GetWith(range, TextMethod, -1, out nint all)).IsEqualTo(OleConstants.Ok);
        await Assert.That(Marshal.PtrToStringBSTR(all)).IsEqualTo(FakeUiaText.Words);
        await Assert.That(UiaCalls.GetWith(range, TextMethod, Characters, out nint some)).IsEqualTo(OleConstants.Ok);
        await Assert.That(Marshal.PtrToStringBSTR(some)).IsEqualTo(FakeUiaText.Words[..Characters]);
        await Assert.That(UiaCalls.Get(range, RectanglesMethod, out nint rectangles)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaTextCalls.ReadDoubles(services, rectangles)).IsEquivalentTo(
            [FakeUiaText.FirstBound, FakeUiaText.SecondBound, FakeUiaText.ThirdBound, FakeUiaText.FourthBound]);
        await Assert.That(UiaCalls.Get(range, ChildrenMethod, out nint children)).IsEqualTo(OleConstants.Ok);
        await Assert.That(services.ReadPointers(children)).IsEquivalentTo([bridge.Wrap(childElement).Acquire(UiaElementVtables.SimpleIid)]);
        await Assert.That(log).IsEmpty();
        services.FreeString(all);
        services.FreeString(some);
        services.FreeArray(rectangles);
        services.FreeArray(children);
    }

    /// <summary>Verifies the calls of a text range that move, compare, select and scroll.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RangeMovesAndCompares()
    {
        var (bridge, range, _, log) = CreateRange();
        var other = bridge.RangePointer(new FakeUiaText("other", log));
        await Assert.That(UiaCalls.Call(range, ExpandMethod, (int)TextUnit.Word)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaTextCalls.Move(range, MoveMethod, (int)TextUnit.Line, UnitCount, out var moved)).IsEqualTo(OleConstants.Ok);
        const int End = (int)TextPatternRangeEndpoint.End;
        const int Start = (int)TextPatternRangeEndpoint.Start;
        await Assert.That(UiaTextCalls.MoveEndpointByUnit(range, MoveEndpointMethod, End, (int)TextUnit.Paragraph, -UnitCount, out var endpointMoved)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaTextCalls.MoveEndpointByRange(range, MoveByRangeMethod, Start, other, End)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaTextCalls.CompareEndpoints(range, CompareEndpointsMethod, End, other, Start, out var comparison)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaTextCalls.GetFromPointer(range, CompareMethod, other, out var same)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaTextCalls.GetFromPointer(range, CompareMethod, range, out var self)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(range, SelectMethod)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(range, AddMethod)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(range, RemoveMethod)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(range, ScrollMethod, 1)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(range, CloneMethod, out nint copy)).IsEqualTo(OleConstants.Ok);
        await Assert.That((moved, endpointMoved, comparison, same, self)).IsEqualTo((FakeUiaText.Moved, -FakeUiaText.Moved, FakeUiaText.Comparison, 0, 1));
        await Assert.That(copy).IsNotEqualTo((nint)0);
        await Assert.That(log).IsEquivalentTo(
        [
            $"range expand {TextUnit.Word}",
            $"range move {TextUnit.Line} {UnitCount}",
            $"range move endpoint {TextPatternRangeEndpoint.End} {TextUnit.Paragraph} {-UnitCount}",
            $"range move endpoint by range {TextPatternRangeEndpoint.Start} other {TextPatternRangeEndpoint.End}",
            $"range compare endpoints {TextPatternRangeEndpoint.End} other {TextPatternRangeEndpoint.Start}",
            "range compare other",
            "range compare range",
            "range select",
            "range add",
            "range remove",
            "range scroll True",
            "range clone",
        ]);
    }

    /// <summary>Verifies that a pointer that is not a text range of the bridge is refused, and that the context menu is not supported.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RangeRefusesForeignPointersAndTheContextMenu()
    {
        var (bridge, range, _, log) = CreateRange();
        var foreign = ((FakeUiaServices)bridge.Services).MixedValue;
        await Assert.That(UiaTextCalls.GetFromPointer(range, CompareMethod, foreign, out _)).IsEqualTo(OleConstants.InvalidArgument);
        await Assert.That(UiaTextCalls.MoveEndpointByRange(range, MoveByRangeMethod, 0, foreign, 0)).IsEqualTo(OleConstants.InvalidArgument);
        await Assert.That(UiaCalls.Call(range, ContextMenuMethod)).IsEqualTo(UiaConstants.NotSupported);
        await Assert.That(log).IsEmpty();
    }

    /// <summary>Verifies the search calls and that a missing range gives a null pointer.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RangeFinds()
    {
        var (_, range, _, log) = CreateRange();
        await Assert.That(UiaTextCalls.FindText(range, FindTextMethod, "needle", true, false, out var found)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaTextCalls.FindText(range, FindTextMethod, "missing", false, true, out var missing)).IsEqualTo(OleConstants.Ok);
        await Assert.That(found).IsNotEqualTo((nint)0);
        await Assert.That(missing).IsEqualTo((nint)0);
        await Assert.That(log).IsEquivalentTo(["range find text needle True False", "range find text missing False True"]);
    }

    /// <summary>Verifies that an attribute value reaches the managed range from the reference and from the inline calling convention.</summary>
    /// <param name="inlineVariant">Whether the range uses the table of 32-bit Windows.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RangeFindsAttributes(bool inlineVariant)
    {
        var (_, range, _, log) = CreateRange(inlineVariant);
        UiaVariant variant = new() { Type = UiaConstants.VtInt, Value = FakeUiaText.NumberValue };
        var hr = inlineVariant
            ? UiaTextCalls.FindAttributeInline(range, FindAttributeMethod, FakeUiaText.NumberAttribute, UiaVariantInline.Narrow(variant), true, out var found)
            : UiaTextCalls.FindAttribute(range, FindAttributeMethod, FakeUiaText.NumberAttribute, variant, true, out found);
        await Assert.That(hr).IsEqualTo(OleConstants.Ok);
        await Assert.That(found).IsNotEqualTo((nint)0);
        await Assert.That(log).IsEquivalentTo([$"range find attribute {FakeUiaText.NumberAttribute} {FakeUiaText.NumberValue} True"]);
    }

    /// <summary>Verifies that attribute values come back as numbers, strings and the reserved mixed and not supported objects.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RangeAttributeValues()
    {
        var (bridge, range, _, _) = CreateRange();
        var services = (FakeUiaServices)bridge.Services;
        await Assert.That(UiaCalls.GetWith(range, AttributeMethod, FakeUiaText.MixedAttribute, out UiaVariant mixed)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.GetWith(range, AttributeMethod, FakeUiaText.UnsupportedAttribute, out UiaVariant unsupported)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.GetWith(range, AttributeMethod, FakeUiaText.NumberAttribute, out UiaVariant number)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.GetWith(range, AttributeMethod, FakeUiaText.StringAttribute, out UiaVariant text)).IsEqualTo(OleConstants.Ok);
        await Assert.That(mixed.Type).IsEqualTo(UiaConstants.VtUnknown);
        await Assert.That((nint)mixed.Value).IsEqualTo(services.MixedValue);
        await Assert.That(unsupported.Type).IsEqualTo(UiaConstants.VtUnknown);
        await Assert.That((nint)unsupported.Value).IsEqualTo(services.UnsupportedValue);
        await Assert.That(number.Value).IsEqualTo((long)FakeUiaText.NumberValue);
        await Assert.That(Marshal.PtrToStringBSTR((nint)text.Value)).IsEqualTo(FakeUiaText.Words);
        services.FreeString((nint)text.Value);
    }

    /// <summary>Verifies that the inline variant keeps what the first 16 bytes of a variant hold.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task InlineVariantKeepsTheFirstSixteenBytes()
    {
        UiaVariant variant = new() { Type = UiaConstants.VtDouble, Reserved1 = 1, Reserved2 = UnitCount, Value = long.MaxValue, Extra = long.MinValue };
        var widened = UiaVariantInline.Narrow(variant).Widen();
        await Assert.That(widened).IsEqualTo(variant with { Extra = 0 });
        await Assert.That(Marshal.SizeOf<UiaVariantInline>()).IsEqualTo(Marshal.SizeOf<UiaVariant>() - sizeof(long));
    }

    /// <summary>Creates a bridge, an element with a text provider and the text provider.</summary>
    /// <returns>The bridge, the element interface pointer, the element provider and the text provider.</returns>
    private static (UiaBridge Bridge, nint Element, FakeUiaElement Provider, FakeUiaTextProvider Text) Create()
    {
        UiaBridge bridge = new(new FakeUiaServices(), new InlineUiaThread());
        FakeUiaElement provider = new();
        FakeUiaTextProvider text = new();
        provider.Patterns[TextPatternIdentifiers.Pattern.Id] = text;
        return (bridge, bridge.Wrap(provider).Acquire(UiaElementVtables.SimpleIid), provider, text);
    }

    /// <summary>Creates a bridge and a native range over a fake range named <c>range</c>.</summary>
    /// <param name="inlineVariant">Whether the range uses the table of 32-bit Windows.</param>
    /// <returns>The bridge, the range interface pointer, the fake range and its log.</returns>
    private static (UiaBridge Bridge, nint Range, FakeUiaText Fake, List<string> Log) CreateRange(bool inlineVariant = false)
    {
        UiaBridge bridge = new(new FakeUiaServices(), new InlineUiaThread());
        List<string> log = [];
        FakeUiaText fake = new("range", log);
        return (bridge, UiaTextRangePattern.Create(bridge, fake, inlineVariant).Acquire(UiaTextRangePattern.Iid), fake, log);
    }

    /// <summary>Gets a pattern object from an element.</summary>
    /// <param name="element">The element interface pointer.</param>
    /// <param name="patternId">The pattern identifier.</param>
    /// <returns>The pattern interface pointer.</returns>
    private static nint Pattern(nint element, int patternId)
    {
        _ = UiaCalls.GetWith(element, PatternMethod, patternId, out nint pattern);
        return pattern;
    }
}
