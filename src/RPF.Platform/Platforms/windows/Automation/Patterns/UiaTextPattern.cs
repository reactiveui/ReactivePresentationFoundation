// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/TextProviderWrapper.cs.

using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using RPF.Platform.Windows.Interop;
using RPF.UiaCore;

namespace RPF.Platform.Windows;

/// <summary>The native <c>ITextProvider</c> and <c>ITextProvider2</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
/// <remarks>
/// WPF has no managed counterpart of <c>ITextProvider2</c>. A provider that implements <see cref="ITextCaretProvider"/> and <see cref="ITextAnnotationProvider"/>
/// answers <c>GetCaretRange</c> and <c>RangeFromAnnotation</c>. Without them, <c>GetCaretRange</c> reports the start of the first selected range as the caret
/// and <c>RangeFromAnnotation</c> reports that annotations are not supported.
/// </remarks>
internal static unsafe class UiaTextPattern
{
    /// <summary>The interface id of <c>ITextProvider</c>.</summary>
    internal static readonly Guid Iid = new("3589c92c-63f3-4367-99bb-ada653b77cf2");

    /// <summary>The interface id of <c>ITextProvider2</c>.</summary>
    internal static readonly Guid Iid2 = new("0dc5e6ed-3e16-4bf1-8f9a-a979878bc195");

    /// <summary>The number of methods of <c>ITextProvider2</c> after the methods of <c>IUnknown</c>: the six of <c>ITextProvider</c> and two more.</summary>
    private const int Methods = 8;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="ITextProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is ITextProvider typed ? new(new UiaPattern<ITextProvider>(bridge, typed), [(Iid, (nint)Vtable), (Iid2, (nint)Vtable)]) : null;

    /// <summary>Builds the function table of <c>ITextProvider2</c>, which starts with the methods of <c>ITextProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetSelection);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetVisibleRanges);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)&RangeFromChild);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, UiaPoint, nint*, int>)&RangeFromPoint);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetDocumentRange);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetSupportedTextSelection);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)&RangeFromAnnotation);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, nint*, int>)&GetCaretRange);
        return builder.Table;
    }

    /// <summary>The <c>ITextProvider::GetSelection</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the <c>SAFEARRAY</c> of text ranges.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetSelection(nint self, nint* result) =>
        UiaThunk.Get<UiaPattern<ITextProvider>, nint>(self, result, static t => t.Bridge.RangeArray(t.Provider.GetSelection()));

    /// <summary>The <c>ITextProvider::GetVisibleRanges</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the <c>SAFEARRAY</c> of text ranges.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetVisibleRanges(nint self, nint* result) =>
        UiaThunk.Get<UiaPattern<ITextProvider>, nint>(self, result, static t => t.Bridge.RangeArray(t.Provider.GetVisibleRanges()));

    /// <summary>The <c>ITextProvider::RangeFromChild</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="child">The <c>IRawElementProviderSimple</c> pointer of the child element.</param>
    /// <param name="result">Receives the text range.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int RangeFromChild(nint self, nint child, nint* result) =>
        UiaThunk.GetWith<UiaPattern<ITextProvider>, nint, nint>(
            self,
            child,
            result,
            static (t, element) => t.Bridge.RangePointer(t.Provider.RangeFromChild(t.Bridge.ProviderOf(element) ?? throw new ArgumentException("The child is missing.", nameof(element)))));

    /// <summary>The <c>ITextProvider::RangeFromPoint</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="point">The point in screen pixels.</param>
    /// <param name="result">Receives the text range.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int RangeFromPoint(nint self, UiaPoint point, nint* result) =>
        UiaThunk.GetWith<UiaPattern<ITextProvider>, UiaPoint, nint>(
            self,
            point,
            result,
            static (t, location) => t.Bridge.RangePointer(t.Provider.RangeFromPoint(new(location.X, location.Y))));

    /// <summary>The <c>ITextProvider::get_DocumentRange</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the text range.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetDocumentRange(nint self, nint* result) =>
        UiaThunk.Get<UiaPattern<ITextProvider>, nint>(self, result, static t => t.Bridge.RangePointer(t.Provider.DocumentRange));

    /// <summary>The <c>ITextProvider::get_SupportedTextSelection</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the <c>SupportedTextSelection</c>.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetSupportedTextSelection(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<ITextProvider>, int>(self, result, static t => (int)t.Provider.SupportedTextSelection);

    /// <summary>The <c>ITextProvider2::RangeFromAnnotation</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="annotation">The <c>IRawElementProviderSimple</c> pointer of the annotation.</param>
    /// <param name="result">Receives the text range.</param>
    /// <returns>The <c>HRESULT</c>, which is <c>UIA_E_NOTSUPPORTED</c> when the provider does not implement <c>ITextAnnotationProvider</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int RangeFromAnnotation(nint self, nint annotation, nint* result) =>
        UiaThunk.GetWith<UiaPattern<ITextProvider>, nint, nint>(
            self,
            annotation,
            result,
            ReadAnnotationRange);

    /// <summary>The <c>ITextProvider2::GetCaretRange</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="isActive">Receives one when there is a caret.</param>
    /// <param name="result">Receives the degenerate range at the caret, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetCaretRange(nint self, int* isActive, nint* result)
    {
        if (isActive is null)
        {
            return OleConstants.InvalidPointer;
        }

        *isActive = 0;
        return UiaThunk.GetWith<UiaPattern<ITextProvider>, nint, nint>(self, (nint)isActive, result, ReadCaret);
    }

    /// <summary>Reads the range that an annotation covers.</summary>
    /// <param name="target">The text pattern.</param>
    /// <param name="annotation">The <c>IRawElementProviderSimple</c> pointer of the annotation.</param>
    /// <returns>The <c>ITextRangeProvider</c> pointer, which the receiver releases.</returns>
    /// <exception cref="NotSupportedException">The provider does not implement <see cref="ITextAnnotationProvider"/>.</exception>
    /// <exception cref="ArgumentException">The annotation is missing.</exception>
    private static nint ReadAnnotationRange(UiaPattern<ITextProvider> target, nint annotation)
    {
        if (target.Provider is not ITextAnnotationProvider provider)
        {
            throw new NotSupportedException("The managed text provider has no annotations.");
        }

        var element = target.Bridge.ProviderOf(annotation) ?? throw new ArgumentException("The annotation is missing.", nameof(annotation));
        return target.Bridge.RangePointer(provider.RangeFromAnnotation(element));
    }

    /// <summary>Reads the caret from the provider, or as the empty range at the start of the first selected range.</summary>
    /// <param name="target">The text pattern.</param>
    /// <param name="active">The address of the <c>BOOL</c> that receives whether there is a caret.</param>
    /// <returns>The <c>ITextRangeProvider</c> pointer, which the receiver releases, or zero when there is no caret.</returns>
    private static nint ReadCaret(UiaPattern<ITextProvider> target, nint active)
    {
        if (target.Provider is ITextCaretProvider caretProvider)
        {
            var reported = caretProvider.GetCaretRange(out var isActive);
            var pointer = target.Bridge.RangePointer(reported);
            *(int*)active = isActive && pointer != 0 ? 1 : 0;
            return pointer;
        }

        var selection = target.Provider.GetSelection();
        if (selection is not { Length: > 0 } || selection[0] is not { } first)
        {
            return 0;
        }

        var caret = first.Clone();
        caret.MoveEndpointByRange(TextPatternRangeEndpoint.End, caret, TextPatternRangeEndpoint.Start);
        var caretPointer = target.Bridge.RangePointer(caret);
        *(int*)active = caretPointer != 0 ? 1 : 0;
        return caretPointer;
    }
}
