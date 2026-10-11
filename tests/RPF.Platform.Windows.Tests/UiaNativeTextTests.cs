// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using RPF.Platform.Windows.Interop;
using RPF.UiaCore;

namespace RPF.Platform.Windows.Tests;

/// <summary>
/// Checks that the text and item container patterns of a native provider reach managed code. The native provider is the bridge object of a fake element,
/// so every call crosses a real function table, with <c>VARIANT</c>, <c>BSTR</c> and <c>SAFEARRAY</c> values on the way.
/// </summary>
public sealed class UiaNativeTextTests
{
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

    /// <summary>An attribute that the fake range does not know.</summary>
    private const int UnknownAttribute = 99;

    /// <summary>An attribute that is searched with a flag.</summary>
    private const int FlagAttribute = 5;

    /// <summary>The number that the item container is searched with.</summary>
    private const int ItemNumber = 7;

    /// <summary>The name of the caret range, which is also the log entry of a caret read.</summary>
    private const string Caret = "caret";

    /// <summary>Verifies the members of the text pattern of a native provider: the arrays of ranges, the document range, points and children.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TextPatternReachesTheNativeProvider()
    {
        var (services, bridge, native, text) = Create();
        var provider = native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id) as ITextProvider;
        await Assert.That(provider).IsNotNull();
        var selection = provider!.GetSelection();
        var visible = provider.GetVisibleRanges();
        var byPoint = provider.RangeFromPoint(new(PointX, PointY));
        var byChild = provider.RangeFromChild(Element(services, bridge));
        await Assert.That(provider.SupportedTextSelection).IsEqualTo(SupportedTextSelection.Multiple);
        await Assert.That(selection.Length).IsEqualTo(1);
        await Assert.That(visible.Length).IsEqualTo(VisibleCount);
        await Assert.That(provider.DocumentRange.GetText(-1)).IsEqualTo(FakeUiaText.Words);
        await Assert.That(provider.DocumentRange.GetText(Characters)).IsEqualTo(FakeUiaText.Words[..Characters]);
        selection[0].Select();
        visible[1].Select();
        byPoint.Select();
        byChild.Select();
        await Assert.That(text.Log).IsEquivalentTo(
        [
            $"from point {PointX} {PointY}",
            "from child True",
            "selection select",
            "also visible select",
            "point select",
            "child select",
        ]);
        await Assert.That(services.LiveStrings).IsEqualTo(0);
        await Assert.That(services.LiveArrays).IsEqualTo(0);
    }

    /// <summary>Verifies the caret and annotation members of a native text provider that implements <c>ITextProvider2</c>.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TextPattern2ReachesTheNativeProvider()
    {
        var (services, bridge, native, text) = Create();
        text.Caret = new FakeUiaText(Caret, text.Log);
        text.Active = true;
        text.Annotated = new FakeUiaText("annotated", text.Log);
        var caret = native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id) as ITextCaretProvider;
        var annotations = native.GetPatternProvider(UiaConstants.Text2PatternId) as ITextAnnotationProvider;
        await Assert.That(caret).IsNotNull();
        await Assert.That(annotations).IsNotNull();
        var range = caret!.GetCaretRange(out var active);
        await Assert.That(active).IsTrue();
        range!.Select();
        annotations!.RangeFromAnnotation(Element(services, bridge))!.Select();
        text.Caret = null;
        await Assert.That(caret.GetCaretRange(out active)).IsNull();
        await Assert.That(active).IsFalse();
        await Assert.That(text.Log).IsEquivalentTo([Caret, $"{Caret} select", "annotation True", "annotated select", Caret]);
    }

    /// <summary>Verifies the calls of a native text range that move, compare, select and scroll.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RangeMovesAndComparesThroughTheNativeRange()
    {
        var (_, _, native, text) = Create();
        var provider = (ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id);
        var document = provider.DocumentRange;
        var other = provider.GetSelection()[0];
        document.ExpandToEnclosingUnit(TextUnit.Word);
        var moved = document.Move(TextUnit.Line, UnitCount);
        var endpointMoved = document.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Paragraph, -UnitCount);
        document.MoveEndpointByRange(TextPatternRangeEndpoint.Start, other, TextPatternRangeEndpoint.End);
        var comparison = document.CompareEndpoints(TextPatternRangeEndpoint.End, other, TextPatternRangeEndpoint.Start);
        var same = document.Compare(other);
        var self = document.Compare(document);
        document.Select();
        document.AddToSelection();
        document.RemoveFromSelection();
        document.ScrollIntoView(true);
        document.Clone().Select();
        await Assert.That((moved, endpointMoved, comparison, same, self)).IsEqualTo((FakeUiaText.Moved, -FakeUiaText.Moved, FakeUiaText.Comparison, false, true));
        await Assert.That(text.Log).IsEquivalentTo(
        [
            $"document expand {TextUnit.Word}",
            $"document move {TextUnit.Line} {UnitCount}",
            $"document move endpoint {TextPatternRangeEndpoint.End} {TextUnit.Paragraph} {-UnitCount}",
            $"document move endpoint by range {TextPatternRangeEndpoint.Start} selection {TextPatternRangeEndpoint.End}",
            $"document compare endpoints {TextPatternRangeEndpoint.End} selection {TextPatternRangeEndpoint.Start}",
            "document compare selection",
            "document compare document",
            "document select",
            "document add",
            "document remove",
            "document scroll True",
            "document clone",
            "document-copy select",
        ]);
    }

    /// <summary>Verifies that a native text range reads its rectangles, its enclosing element and its children.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RangeReadsRectanglesAndElements()
    {
        var (services, _, native, text) = Create();
        FakeUiaElement enclosing = new();
        FakeUiaElement child = new();
        var fake = (FakeUiaText)text.DocumentRange;
        fake.Enclosing = enclosing;
        fake.Children.Add(child);
        var document = ((ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id)).DocumentRange;
        var owner = document.GetEnclosingElement();
        var children = document.GetChildren();
        await Assert.That(document.GetBoundingRectangles()).IsEquivalentTo(
            [FakeUiaText.FirstBound, FakeUiaText.SecondBound, FakeUiaText.ThirdBound, FakeUiaText.FourthBound]);
        await Assert.That(owner).IsNotNull();
        await Assert.That(children.Length).IsEqualTo(1);
        _ = owner.GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id);
        _ = children[0].GetPropertyValue(AutomationElementIdentifiers.AutomationIdProperty.Id);
        await Assert.That(enclosing.Log).IsEquivalentTo([$"property {AutomationElementIdentifiers.NameProperty.Id}"]);
        await Assert.That(child.Log).IsEquivalentTo([$"property {AutomationElementIdentifiers.AutomationIdProperty.Id}"]);
        fake.Enclosing = null;
        await Assert.That(document.GetEnclosingElement()).IsNull();
        await Assert.That(services.LiveArrays).IsEqualTo(0);
    }

    /// <summary>Verifies that attribute values come back as numbers, strings, null and the managed mixed and not supported values.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AttributeValuesComeBackAsManagedValues()
    {
        var (services, _, native, _) = Create();
        var document = ((ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id)).DocumentRange;
        await Assert.That(document.GetAttributeValue(FakeUiaText.NumberAttribute)).IsEqualTo(FakeUiaText.NumberValue);
        await Assert.That(document.GetAttributeValue(FakeUiaText.StringAttribute)).IsEqualTo(FakeUiaText.Words);
        await Assert.That(document.GetAttributeValue(UnknownAttribute)).IsNull();
        await Assert.That(ReferenceEquals(document.GetAttributeValue(FakeUiaText.MixedAttribute), TextPatternIdentifiers.MixedAttributeValue)).IsTrue();
        await Assert.That(ReferenceEquals(document.GetAttributeValue(FakeUiaText.UnsupportedAttribute), AutomationElementIdentifiers.NotSupported)).IsTrue();
        await Assert.That(services.LiveStrings).IsEqualTo(0);
    }

    /// <summary>Verifies that the value of an attribute search reaches the native range as a variant, and that a value without a variant form is refused.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FindAttributePassesTheValue()
    {
        var (services, _, native, text) = Create();
        var document = ((ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id)).DocumentRange;
        var byNumber = document.FindAttribute(FakeUiaText.NumberAttribute, FakeUiaText.NumberValue, true);
        var byText = document.FindAttribute(FakeUiaText.StringAttribute, "bold", false);
        var byFlag = document.FindAttribute(FlagAttribute, true, false);
        await Assert.That(byNumber).IsNotNull();
        await Assert.That(byText).IsNotNull();
        await Assert.That(byFlag).IsNotNull();
        await Assert.That(Capture(() => document.FindAttribute(FakeUiaText.NumberAttribute, new(), false))).IsTypeOf<ArgumentException>();
        await Assert.That(text.Log).IsEquivalentTo(
        [
            $"document find attribute {FakeUiaText.NumberAttribute} {FakeUiaText.NumberValue} True",
            $"document find attribute {FakeUiaText.StringAttribute} bold False",
            $"document find attribute {FlagAttribute} True False",
        ]);
        await Assert.That(services.LiveStrings).IsEqualTo(0);
    }

    /// <summary>Verifies the text search of a native range and that a range that is not found gives null.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FindTextPassesTheText()
    {
        var (services, _, native, text) = Create();
        var document = ((ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id)).DocumentRange;
        await Assert.That(document.FindText("needle", true, false)).IsNotNull();
        await Assert.That(document.FindText("missing", false, true)).IsNull();
        await Assert.That(text.Log).IsEquivalentTo(["document find text needle True False", "document find text missing False True"]);
        await Assert.That(services.LiveStrings).IsEqualTo(0);
    }

    /// <summary>Verifies that the context menu of a native range opens when the range has one, and is not supported otherwise.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ContextMenuOfANativeRange()
    {
        var (_, _, native, text) = Create();
        var provider = (ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id);
        var plain = provider.DocumentRange as ITextRangeContextMenuProvider;
        await Assert.That(plain).IsNotNull();
        await Assert.That(Capture(() => plain!.ShowContextMenu())).IsTypeOf<NotSupportedException>();
        text.Selection[0] = new FakeUiaMenuText("menu", text.Log);
        ((ITextRangeContextMenuProvider)provider.GetSelection()[0]).ShowContextMenu();
        await Assert.That(text.Log).IsEquivalentTo(["menu context menu"]);
    }

    /// <summary>Verifies that ranges and elements that are not native are refused before any call.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ManagedRangesAndElementsAreRefused()
    {
        var (_, _, native, text) = Create();
        var provider = (ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id);
        var document = provider.DocumentRange;
        FakeUiaText managed = new("managed", []);
        await Assert.That(Capture(() => document.Compare(managed))).IsTypeOf<ArgumentException>();
        await Assert.That(Capture(() => document.CompareEndpoints(TextPatternRangeEndpoint.Start, managed, TextPatternRangeEndpoint.End))).IsTypeOf<ArgumentException>();
        await Assert.That(Capture(() => document.MoveEndpointByRange(TextPatternRangeEndpoint.Start, managed, TextPatternRangeEndpoint.End))).IsTypeOf<ArgumentException>();
        await Assert.That(Capture(() => provider.RangeFromChild(new FakeUiaElement()))).IsTypeOf<ArgumentException>();
        await Assert.That(text.Log).IsEmpty();
    }

    /// <summary>Verifies that failures of a native range become the exceptions of the managed interface.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FailuresOfANativeRangeBecomeExceptions()
    {
        var (_, _, native, text) = Create();
        text.Selection[0] = new FakeUiaFailingText("failing", text.Log);
        var failing = ((ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id)).GetSelection()[0];
        await Assert.That(Capture(failing.Select)).IsTypeOf<ElementNotEnabledException>();
        await Assert.That(Capture(failing.AddToSelection)).IsTypeOf<ElementNotAvailableException>();
    }

    /// <summary>Verifies that the item container pattern of a native provider finds items with the start item and the value it is given.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ItemContainerPatternReachesTheNativeProvider()
    {
        FakeUiaServices services = new();
        UiaBridge bridge = new(services, new InlineUiaThread());
        FakeUiaElement element = new();
        FakeUiaPatterns patterns = new() { Element = element };
        element.Patterns[ItemContainerPatternIdentifiers.Pattern.Id] = patterns;
        var native = UiaNativeProvider.Wrap(services, bridge.Wrap(element).Acquire(UiaElementVtables.SimpleIid));
        var container = native.GetPatternProvider(ItemContainerPatternIdentifiers.Pattern.Id) as IItemContainerProvider;
        await Assert.That(container).IsNotNull();
        var first = container!.FindItemByProperty(null!, AutomationElementIdentifiers.NameProperty.Id, "item");
        var second = container.FindItemByProperty(first, AutomationElementIdentifiers.ControlTypeProperty.Id, ItemNumber);
        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNotNull();
        await Assert.That(Capture(() => container.FindItemByProperty(new FakeUiaElement(), 0, null!))).IsTypeOf<ArgumentException>();
        await Assert.That(Capture(() => container.FindItemByProperty(null!, 0, new()))).IsTypeOf<ArgumentException>();
        await Assert.That(patterns.Log).IsEquivalentTo(
        [
            $"find False {AutomationElementIdentifiers.NameProperty.Id} item",
            $"find True {AutomationElementIdentifiers.ControlTypeProperty.Id} {ItemNumber}",
        ]);
        await Assert.That(services.LiveStrings).IsEqualTo(0);
    }

    /// <summary>Verifies that variants cross to native ranges and item containers in the calling convention of x64 and ARM64 and in that of 32-bit Windows.</summary>
    /// <param name="inlineVariant">Whether the native objects and the wrappers use the convention of 32-bit Windows.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task VariantsCrossInBothCallingConventions(bool inlineVariant)
    {
        FakeUiaServices services = new();
        UiaBridge bridge = new(services, new InlineUiaThread());
        List<string> log = [];
        var range = UiaNativeTextRange.Adopt(services, UiaTextRangePattern.Create(bridge, new FakeUiaText("range", log), inlineVariant).Acquire(UiaTextRangePattern.Iid), inlineVariant)!;
        await Assert.That(range.FindAttribute(FakeUiaText.StringAttribute, "bold", true)).IsNotNull();
        await Assert.That(range.FindAttribute(FakeUiaText.NumberAttribute, FakeUiaText.NumberValue, false)).IsNotNull();
        FakeUiaElement element = new();
        FakeUiaPatterns patterns = new() { Element = element };
        var pointer = UiaItemContainerPattern.Create(bridge, patterns, inlineVariant)!.Acquire(UiaItemContainerPattern.Iid);
        UiaNativeItemContainer container = new(UiaNativePattern.Adopt(services, pointer), inlineVariant);
        await Assert.That(container.FindItemByProperty(null!, AutomationElementIdentifiers.NameProperty.Id, "item")).IsNotNull();
        await Assert.That(log).IsEquivalentTo(
        [
            $"range find attribute {FakeUiaText.StringAttribute} bold True",
            $"range find attribute {FakeUiaText.NumberAttribute} {FakeUiaText.NumberValue} False",
        ]);
        await Assert.That(patterns.Log).IsEquivalentTo([$"find False {AutomationElementIdentifiers.NameProperty.Id} item"]);
        await Assert.That(services.LiveStrings).IsEqualTo(0);
    }

    /// <summary>Verifies that an attribute whose value is an element comes back as a view of the native element.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ElementAttributeValuesComeBackAsNativeProviders()
    {
        var (_, _, native, text) = Create();
        FakeUiaElement element = new();
        text.Selection[0] = new FakeUiaElementText("styled", text.Log) { Element = element };
        var range = ((ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id)).GetSelection()[0];
        var value = range.GetAttributeValue(FakeUiaElementText.ElementAttribute) as IRawElementProviderSimple;
        await Assert.That(value).IsNotNull();
        _ = value!.GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id);
        await Assert.That(element.Log).IsEquivalentTo([$"property {AutomationElementIdentifiers.NameProperty.Id}"]);
    }

    /// <summary>Verifies that the bridge hands a native range to native code as itself instead of wrapping it again.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task BridgeHandsOutANativeRangeItself()
    {
        var (_, bridge, native, _) = Create();
        var document = (UiaNativeTextRange)((ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id)).DocumentRange;
        var pointer = bridge.RangePointer(document);
        await Assert.That(pointer).IsEqualTo(document.Pointer);
        _ = ComClient.Release(pointer);
    }

    /// <summary>Creates a bridge and a native provider that views an element with a text provider that has a caret and annotations.</summary>
    /// <returns>The services, the bridge, the native provider and the text provider.</returns>
    private static (FakeUiaServices Services, UiaBridge Bridge, UiaNativeProvider Native, FakeUiaCaretText Text) Create()
    {
        FakeUiaServices services = new();
        UiaBridge bridge = new(services, new InlineUiaThread());
        FakeUiaElement element = new();
        FakeUiaCaretText text = new();
        element.Patterns[TextPatternIdentifiers.Pattern.Id] = text;
        var native = UiaNativeProvider.Wrap(services, bridge.Wrap(element).Acquire(UiaElementVtables.SimpleIid));
        return (services, bridge, native, text);
    }

    /// <summary>Creates a native provider over a new fake element.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="bridge">The bridge.</param>
    /// <returns>The native provider.</returns>
    private static UiaNativeProvider Element(FakeUiaServices services, UiaBridge bridge) =>
        UiaNativeProvider.Wrap(services, bridge.Wrap(new FakeUiaElement()).Acquire(UiaElementVtables.SimpleIid));

    /// <summary>Runs an action and returns what it throws.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }
}
