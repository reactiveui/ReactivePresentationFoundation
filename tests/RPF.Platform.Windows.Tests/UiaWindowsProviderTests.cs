// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;
using RPF.UiaCore;
using TUnit.Core.Enums;

namespace RPF.Platform.Windows.Tests;

/// <summary>Exercises provider vtables with Windows UI Automation and real OLE storage.</summary>
[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public sealed partial class UiaWindowsProviderTests
{
    /// <summary>Windows obtains a document range from the bridge and consumes its BSTR and SAFEARRAY.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsReadsDocumentRange()
    {
        var services = Win32UiaServices.Instance;
        UiaBridge bridge = new(services, new InlineUiaThread());
        FakeUiaElement element = new();
        element.FragmentRoot = element;
        element.Patterns[TextPatternIdentifiers.Pattern.Id] = new FakeUiaCaretText();
        FakeUiaPatterns items = new() { Element = element };
        element.Patterns[ItemContainerPatternIdentifiers.Pattern.Id] = items;
        var provider = bridge.Wrap(element).Acquire(UiaElementVtables.SimpleIid);
        nint node = 0;
        nint pattern = 0;
        nint extended = 0;
        nint range = 0;
        nint text = 0;
        nint rectangles = 0;
        try
        {
            await Assert.That(NativeMethods.UiaNodeFromProvider(provider, out node)).IsEqualTo(OleConstants.Ok);
            await Assert.That(node).IsNotEqualTo((nint)0);
            await Assert.That(NativeMethods.UiaGetPatternProvider(node, TextPatternIdentifiers.Pattern.Id, out pattern)).IsEqualTo(OleConstants.Ok);
            await Assert.That(pattern).IsNotEqualTo((nint)0);
            await Assert.That(NativeMethods.GetDocumentRange(pattern, out range)).IsEqualTo(OleConstants.Ok);
            await Assert.That(range).IsNotEqualTo((nint)0);
            await Assert.That(NativeMethods.GetText(range, -1, out text)).IsEqualTo(OleConstants.Ok);
            await Assert.That(services.ReadString(text)).IsEqualTo(FakeUiaText.Words);
            await Assert.That(NativeMethods.GetBoundingRectangles(range, out rectangles)).IsEqualTo(OleConstants.Ok);
            double[] expected = [FakeUiaText.FirstBound, FakeUiaText.SecondBound, FakeUiaText.ThirdBound, FakeUiaText.FourthBound];
            await Assert.That(ReadBounds(rectangles).SequenceEqual(expected)).IsTrue();
            await Assert.That(NativeMethods.UiaGetPatternProvider(node, UiaConstants.Text2PatternId, out extended)).IsEqualTo(OleConstants.Ok);
            await Assert.That(extended).IsNotEqualTo((nint)0);
            await AssertItemLookup(node, items);
        }
        finally
        {
            if (rectangles != 0)
            {
                _ = NativeMethods.SafeArrayDestroy(rectangles);
            }

            services.FreeString(text);
            if (extended != 0)
            {
                _ = NativeMethods.UiaPatternRelease(extended);
            }

            if (range != 0)
            {
                _ = NativeMethods.UiaTextRangeRelease(range);
            }

            if (pattern != 0)
            {
                _ = NativeMethods.UiaPatternRelease(pattern);
            }

            if (node != 0)
            {
                _ = NativeMethods.UiaNodeRelease(node);
            }

            _ = ComClient.Release(provider);
        }
    }

    /// <summary>Text2, text selection and item lookup use the process ABI and OLE allocators.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsMarshalsTextAndItems()
    {
        var services = Win32UiaServices.Instance;
        UiaBridge bridge = new(services, new InlineUiaThread());
        FakeUiaElement element = new();
        FakeUiaCaretText text = new() { Active = true };
        text.Caret = new FakeUiaText("caret", text.Log);
        text.Annotated = new FakeUiaText("annotation", text.Log);
        element.Patterns[TextPatternIdentifiers.Pattern.Id] = text;
        FakeUiaPatterns items = new() { Element = element };
        element.Patterns[ItemContainerPatternIdentifiers.Pattern.Id] = items;
        using var native = UiaNativeProvider.Wrap(services, bridge.Wrap(element).Acquire(UiaElementVtables.SimpleIid));
        var provider = (ITextProvider)native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id);
        var selection = provider.GetSelection();
        await Assert.That(selection.Length).IsEqualTo(1);
        await Assert.That(selection[0].GetText(-1)).IsEqualTo(FakeUiaText.Words);
        await Assert.That(selection[0].GetAttributeValue(FakeUiaText.NumberAttribute)).IsEqualTo(FakeUiaText.NumberValue);
        await Assert.That(selection[0].GetAttributeValue(FakeUiaText.StringAttribute)).IsEqualTo(FakeUiaText.Words);
        var extended = native.GetPatternProvider(UiaConstants.Text2PatternId);
        var caret = (ITextCaretProvider)extended;
        var range = caret.GetCaretRange(out var active);
        await Assert.That(active).IsTrue();
        await Assert.That(range!.GetText(-1)).IsEqualTo(FakeUiaText.Words);
        ((ITextAnnotationProvider)extended).RangeFromAnnotation(native)!.Select();
        await Assert.That(text.Log).Contains("annotation select");
        text.Caret = null;
        await Assert.That(caret.GetCaretRange(out active)).IsNull();
        await Assert.That(active).IsFalse();
        var container = (IItemContainerProvider)native.GetPatternProvider(ItemContainerPatternIdentifiers.Pattern.Id);
        var name = AutomationElementIdentifiers.NameProperty.Id;
        var type = AutomationElementIdentifiers.ControlTypeProperty.Id;
        var number = ControlType.Button.Id;
        using var first = (UiaNativeProvider)container.FindItemByProperty(null!, name, "Item Ω");
        using var second = (UiaNativeProvider)container.FindItemByProperty(first, type, number);
        await Assert.That(second).IsNotNull();
        await Assert.That(items.Log).IsEquivalentTo([$"find False {name} Item Ω", $"find True {type} {number}"]);
    }

    /// <summary>The Windows client passes string and integer VARIANTs by value using the host ABI.</summary>
    /// <param name="node">The native client node.</param>
    /// <param name="items">The managed lookup provider.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertItemLookup(nint node, FakeUiaPatterns items)
    {
        nint pattern = 0;
        nint first = 0;
        nint second = 0;
        try
        {
            await Assert.That(NativeMethods.UiaGetPatternProvider(node, ItemContainerPatternIdentifiers.Pattern.Id, out pattern)).IsEqualTo(OleConstants.Ok);
            await Assert.That(pattern).IsNotEqualTo((nint)0);
            var name = AutomationElementIdentifiers.NameProperty.Id;
            var type = AutomationElementIdentifiers.ControlTypeProperty.Id;
            var number = ControlType.Button.Id;
            using var label = ComVariant.Create("Item Ω");
            using var control = ComVariant.Create(number);
            await Assert.That(NativeMethods.FindItem(pattern, 0, name, label, out first)).IsEqualTo(OleConstants.Ok);
            await Assert.That(first).IsNotEqualTo((nint)0);
            await Assert.That(NativeMethods.FindItem(pattern, first, type, control, out second)).IsEqualTo(OleConstants.Ok);
            await Assert.That(second).IsNotEqualTo((nint)0);
            await Assert.That(items.Log).IsEquivalentTo([$"find False {name} Item Ω", $"find True {type} {number}"]);
        }
        finally
        {
            if (second != 0)
            {
                _ = NativeMethods.UiaNodeRelease(second);
            }

            if (first != 0)
            {
                _ = NativeMethods.UiaNodeRelease(first);
            }

            if (pattern != 0)
            {
                _ = NativeMethods.UiaPatternRelease(pattern);
            }
        }
    }

    /// <summary>Copies the bounds while the OLE array is locked.</summary>
    /// <param name="array">The native array.</param>
    /// <returns>Coordinates in screen order.</returns>
    private static unsafe double[] ReadBounds(nint array)
    {
        var services = Win32UiaServices.Instance;
        ArgumentOutOfRangeException.ThrowIfZero(array);
        void* values = services.AccessVector(array);
        if ((nint)values == 0)
        {
            throw new InvalidOperationException("Could not lock the SAFEARRAY.");
        }

        try
        {
            return new ReadOnlySpan<double>(values, services.VectorLength(array)).ToArray();
        }
        finally
        {
            services.UnaccessVector(array);
        }
    }

    /// <summary>Native UI Automation client entry points.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Requests an item through the UI Automation client API.</summary>
        /// <param name="pattern">The item container pattern.</param>
        /// <param name="after">The previous item or zero.</param>
        /// <param name="property">The property identifier.</param>
        /// <param name="value">The value to match.</param>
        /// <param name="found">Receives the matching node.</param>
        /// <returns>The HRESULT.</returns>
        internal static unsafe int FindItem(nint pattern, nint after, int property, ComVariant value, out nint found)
        {
            var library = NativeLibrary.Load("UIAutomationCore.dll", typeof(NativeMethods).Assembly, DllImportSearchPath.System32);
            try
            {
                var find = (delegate* unmanaged[Stdcall]<nint, nint, int, ComVariant, nint*, int>)NativeLibrary.GetExport(library, "ItemContainerPattern_FindItemByProperty");
                nint result = 0;
                var status = find(pattern, after, property, value, &result);
                found = result;
                return status;
            }
            finally
            {
                NativeLibrary.Free(library);
            }
        }

        /// <summary>Calls <c>UiaNodeFromProvider</c> on Windows.</summary>
        /// <param name="provider">The raw element provider.</param>
        /// <param name="node">The UI Automation node.</param>
        /// <returns>The HRESULT.</returns>
        [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaNodeFromProvider")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int UiaNodeFromProvider(nint provider, out nint node);

        /// <summary>Calls <c>UiaGetPatternProvider</c> on Windows.</summary>
        /// <param name="node">The UI Automation node.</param>
        /// <param name="pattern">The requested pattern.</param>
        /// <param name="handle">Receives the pattern handle.</param>
        /// <returns>The HRESULT.</returns>
        [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaGetPatternProvider")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int UiaGetPatternProvider(nint node, int pattern, out nint handle);

        /// <summary>Calls <c>TextPattern_get_DocumentRange</c> on Windows.</summary>
        /// <param name="pattern">The requested pattern.</param>
        /// <param name="range">The document range.</param>
        /// <returns>The HRESULT.</returns>
        [LibraryImport("UIAutomationCore.dll", EntryPoint = "TextPattern_get_DocumentRange")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetDocumentRange(nint pattern, out nint range);

        /// <summary>Calls <c>TextRange_GetText</c> on Windows.</summary>
        /// <param name="range">The document range.</param>
        /// <param name="maximum">Maximum characters or minus one for all text.</param>
        /// <param name="text">Receives the text as a BSTR.</param>
        /// <returns>The HRESULT.</returns>
        [LibraryImport("UIAutomationCore.dll", EntryPoint = "TextRange_GetText")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetText(nint range, int maximum, out nint text);

        /// <summary>Calls <c>TextRange_GetBoundingRectangles</c> on Windows.</summary>
        /// <param name="range">The document range.</param>
        /// <param name="rectangles">Receives the array of screen coordinates.</param>
        /// <returns>The HRESULT.</returns>
        [LibraryImport("UIAutomationCore.dll", EntryPoint = "TextRange_GetBoundingRectangles")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetBoundingRectangles(nint range, out nint rectangles);

        /// <summary>Calls <c>UiaTextRangeRelease</c> on Windows.</summary>
        /// <param name="range">The document range.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaTextRangeRelease")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int UiaTextRangeRelease(nint range);

        /// <summary>Calls <c>UiaPatternRelease</c> on Windows.</summary>
        /// <param name="pattern">The requested pattern.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaPatternRelease")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int UiaPatternRelease(nint pattern);

        /// <summary>Calls <c>UiaNodeRelease</c> on Windows.</summary>
        /// <param name="node">The UI Automation node.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaNodeRelease")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int UiaNodeRelease(nint node);

        /// <summary>Calls <c>SafeArrayDestroy</c> on Windows.</summary>
        /// <param name="array">The array to release.</param>
        /// <returns>The HRESULT.</returns>
        [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayDestroy")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int SafeArrayDestroy(nint array);
    }
}
