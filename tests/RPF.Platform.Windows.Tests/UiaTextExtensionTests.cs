// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using RPF.Platform.Windows.Interop;
using RPF.UiaCore;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks the optional text interfaces of RPF: the caret, the annotations and the context menu of text providers, and the text edit text changed event.</summary>
public sealed class UiaTextExtensionTests
{
    /// <summary>The index of <c>GetPatternProvider</c> in <c>IRawElementProviderSimple</c>.</summary>
    private const int PatternMethod = 1;

    /// <summary>The index of <c>RangeFromAnnotation</c> in <c>ITextProvider2</c>.</summary>
    private const int FromAnnotationMethod = 6;

    /// <summary>The index of <c>GetCaretRange</c> in <c>ITextProvider2</c>.</summary>
    private const int CaretMethod = 7;

    /// <summary>The index of <c>ShowContextMenu</c> in <c>ITextRangeProvider2</c>.</summary>
    private const int ContextMenuMethod = 18;

    /// <summary>Verifies that the caret that the provider reports is used, with its active flag, and not the selection.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CaretComesFromTheProvider()
    {
        var (_, element, provider) = Create();
        provider.Caret = new FakeUiaText("caret", provider.Log);
        provider.Active = true;
        var text = Pattern(element);
        await Assert.That(UiaTextCalls.GetCaret(text, CaretMethod, out var active, out var caret)).IsEqualTo(OleConstants.Ok);
        await Assert.That(active).IsEqualTo(1);
        await Assert.That(caret).IsNotEqualTo((nint)0);
        provider.Active = false;
        await Assert.That(UiaTextCalls.GetCaret(text, CaretMethod, out active, out var inactive)).IsEqualTo(OleConstants.Ok);
        await Assert.That(active).IsEqualTo(0);
        await Assert.That(inactive).IsNotEqualTo((nint)0);
        provider.Caret = null;
        provider.Active = true;
        await Assert.That(UiaTextCalls.GetCaret(text, CaretMethod, out active, out var none)).IsEqualTo(OleConstants.Ok);
        await Assert.That((active, none)).IsEqualTo((0, (nint)0));
        await Assert.That(provider.Log).DoesNotContain("selection clone");
        await Assert.That(provider.Log).Contains("caret");
    }

    /// <summary>Verifies that the range of an annotation comes from the provider.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AnnotationRangeComesFromTheProvider()
    {
        var (_, element, provider) = Create();
        provider.Annotated = new FakeUiaText("annotated", provider.Log);
        var text = Pattern(element);
        await Assert.That(UiaTextCalls.GetWithPointer(text, FromAnnotationMethod, element, out var range)).IsEqualTo(OleConstants.Ok);
        await Assert.That(range).IsNotEqualTo((nint)0);
        await Assert.That(provider.Log).Contains("annotation True");
    }

    /// <summary>Verifies that a text range that implements the context menu interface shows its menu.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RangeShowsTheContextMenu()
    {
        UiaBridge bridge = new(new FakeUiaServices(), new InlineUiaThread());
        List<string> log = [];
        FakeUiaMenuText fake = new("menu", log);
        var range = UiaTextRangePattern.Create(bridge, fake).Acquire(UiaTextRangePattern.Iid);
        await Assert.That(UiaCalls.Call(range, ContextMenuMethod)).IsEqualTo(OleConstants.Ok);
        await Assert.That(log).IsEquivalentTo(["menu context menu"]);
    }

    /// <summary>Verifies that the text edit text changed event reaches the core with the changed text and that nothing stays allocated.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TextEditChangesReachTheCore()
    {
        FakeUiaServices services = new();
        UiaBridge bridge = new(services, new InlineUiaThread());
        FakeUiaElement provider = new();
        bridge.RaiseTextEditTextChangedEvent(provider, TextEditChangeType.Composition, ["one", "two"]);
        bridge.RaiseTextEditTextChangedEvent(provider, TextEditChangeType.AutoCorrect, null);
        await Assert.That(services.Calls).IsEquivalentTo(["text edit 2", "text edit 1"]);
        await Assert.That(services.TextEditData.Count).IsEqualTo(services.Calls.Count);
        await Assert.That(services.TextEditData[0]).IsEquivalentTo(["one", "two"]);
        await Assert.That(services.TextEditData[1]).IsNull();
        await Assert.That(services.LiveStrings).IsEqualTo(0);
        await Assert.That(services.LiveArrays).IsEqualTo(0);
    }

    /// <summary>Creates a bridge and an element with a caret text provider.</summary>
    /// <returns>The bridge, the element interface pointer and the text provider.</returns>
    private static (UiaBridge Bridge, nint Element, FakeUiaCaretText Text) Create()
    {
        UiaBridge bridge = new(new FakeUiaServices(), new InlineUiaThread());
        FakeUiaElement element = new();
        FakeUiaCaretText text = new();
        element.Patterns[TextPatternIdentifiers.Pattern.Id] = text;
        return (bridge, bridge.Wrap(element).Acquire(UiaElementVtables.SimpleIid), text);
    }

    /// <summary>Gets the text pattern object of an element.</summary>
    /// <param name="element">The element interface pointer.</param>
    /// <returns>The pattern interface pointer.</returns>
    private static nint Pattern(nint element)
    {
        _ = UiaCalls.GetWith(element, PatternMethod, UiaConstants.Text2PatternId, out nint pattern);
        return pattern;
    }
}
