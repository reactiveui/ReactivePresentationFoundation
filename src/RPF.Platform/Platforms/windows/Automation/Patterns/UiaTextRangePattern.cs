// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/TextRangeProviderWrapper.cs.

using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The native <c>ITextRangeProvider</c> and <c>ITextRangeProvider2</c> over a managed text range, with the calls marshalled to the thread of the provider.</summary>
/// <remarks>
/// <c>FindAttribute</c> receives a <c>VARIANT</c> by value. On x64 and ARM64 the caller passes the address of a copy; on 32-bit Windows the 16 bytes of the <c>VARIANT</c>
/// are on the stack, which the table for 32-bit Windows reads. The table for the running platform is chosen when the object is created.
/// </remarks>
internal static unsafe class UiaTextRangePattern
{
    /// <summary>The interface id of <c>ITextRangeProvider</c>.</summary>
    internal static readonly Guid Iid = new("5347ad7b-c355-46f8-aff5-909033582f63");

    /// <summary>The interface id of <c>ITextRangeProvider2</c>.</summary>
    internal static readonly Guid Iid2 = new("9bbce42c-1921-4f18-89ca-dba1910a0386");

    /// <summary>The number of methods of <c>ITextRangeProvider2</c> after the methods of <c>IUnknown</c>: the eighteen of <c>ITextRangeProvider</c> and <c>ShowContextMenu</c>.</summary>
    private const int Methods = 19;

    /// <summary>The function table for platforms that pass a <c>VARIANT</c> by reference.</summary>
    private static readonly nint* ReferenceVtable = BuildVtable(false);

    /// <summary>The function table for 32-bit Windows, which passes the <c>VARIANT</c> on the stack.</summary>
    private static readonly nint* InlineVtable = BuildVtable(true);

    /// <summary>Wraps a managed text range for the running platform.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="range">The managed range.</param>
    /// <returns>The native object.</returns>
    internal static UiaComObject Create(UiaBridge bridge, ITextRangeProvider range) => Create(bridge, range, sizeof(nint) == UiaConstants.X86PointerSize);

    /// <summary>Wraps a managed text range for a platform.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="range">The managed range.</param>
    /// <param name="inlineVariant"><see langword="true"/> for the calling convention of 32-bit Windows.</param>
    /// <returns>The native object, which answers <c>ITextRangeProvider</c> and <c>ITextRangeProvider2</c>.</returns>
    internal static UiaComObject Create(UiaBridge bridge, ITextRangeProvider range, bool inlineVariant)
    {
        var table = (nint)(inlineVariant ? InlineVtable : ReferenceVtable);
        return new(new UiaTextRange(bridge, range), [(Iid, table), (Iid2, table)]);
    }

    /// <summary>Builds the function table of <c>ITextRangeProvider2</c>, which starts with the methods of <c>ITextRangeProvider</c>.</summary>
    /// <param name="inlineVariant"><see langword="true"/> for the calling convention of 32-bit Windows.</param>
    /// <returns>The table.</returns>
    private static nint* BuildVtable(bool inlineVariant)
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&Clone);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint, int*, int>)&Compare);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, nint, int, int*, int>)&CompareEndpoints);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, int>)&ExpandToEnclosingUnit);
        builder.Add(inlineVariant
            ? (nint)(delegate* unmanaged[Stdcall]<nint, int, UiaVariantInline, int, nint*, int>)&FindAttributeInline
            : (nint)(delegate* unmanaged[Stdcall]<nint, int, UiaVariant*, int, nint*, int>)&FindAttribute);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint, int, int, nint*, int>)&FindText);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, UiaVariant*, int>)&GetAttributeValue);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetBoundingRectangles);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetEnclosingElement);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, nint*, int>)&GetText);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, int, int*, int>)&Move);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, int, int, int*, int>)&MoveEndpointByUnit);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, nint, int, int>)&MoveEndpointByRange);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&Select);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&AddToSelection);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&RemoveFromSelection);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, int>)&ScrollIntoView);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetChildren);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&ShowContextMenu);
        return builder.Table;
    }

    /// <summary>The <c>ITextRangeProvider::Clone</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the copy.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Clone(nint self, nint* result) => UiaThunk.Get<UiaTextRange, nint>(self, result, static t => t.Clone());

    /// <summary>The <c>ITextRangeProvider::Compare</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="range">The other range.</param>
    /// <param name="result">Receives one when the ranges are equal.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Compare(nint self, nint range, int* result) =>
        UiaThunk.GetBool<UiaTextRange, nint>(self, range, result, static (t, other) => t.Compare(other));

    /// <summary>The <c>ITextRangeProvider::CompareEndpoints</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="endpoint">The endpoint of this range.</param>
    /// <param name="targetRange">The other range.</param>
    /// <param name="targetEndpoint">The endpoint of the other range.</param>
    /// <param name="result">Receives the comparison.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int CompareEndpoints(nint self, int endpoint, nint targetRange, int targetEndpoint, int* result) =>
        UiaThunk.GetWith<UiaTextRange, (int Endpoint, nint Target, int TargetEndpoint), int>(
            self,
            (endpoint, targetRange, targetEndpoint),
            result,
            static (t, comparison) => t.CompareEndpoints(comparison));

    /// <summary>The <c>ITextRangeProvider::ExpandToEnclosingUnit</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="unit">The <c>TextUnit</c>.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ExpandToEnclosingUnit(nint self, int unit) =>
        UiaThunk.Call<UiaTextRange, int>(self, unit, static (t, value) => t.ExpandToEnclosingUnit(value));

    /// <summary>The <c>ITextRangeProvider::FindAttribute</c> call of platforms that pass the <c>VARIANT</c> by reference.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="attribute">The attribute identifier.</param>
    /// <param name="value">The address of the value to look for.</param>
    /// <param name="backward">One to search backward.</param>
    /// <param name="result">Receives the found range, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int FindAttribute(nint self, int attribute, UiaVariant* value, int backward, nint* result) =>
        value is null ? OleConstants.InvalidPointer : FindByAttribute(self, attribute, *value, backward != 0, result);

    /// <summary>The <c>ITextRangeProvider::FindAttribute</c> call of 32-bit Windows, which receives the <c>VARIANT</c> on the stack.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="attribute">The attribute identifier.</param>
    /// <param name="value">The value to look for.</param>
    /// <param name="backward">One to search backward.</param>
    /// <param name="result">Receives the found range, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int FindAttributeInline(nint self, int attribute, UiaVariantInline value, int backward, nint* result) =>
        FindByAttribute(self, attribute, value.Widen(), backward != 0, result);

    /// <summary>The <c>ITextRangeProvider::FindText</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="text">The <c>BSTR</c> to look for.</param>
    /// <param name="backward">One to search backward.</param>
    /// <param name="ignoreCase">One to ignore the case.</param>
    /// <param name="result">Receives the found range, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int FindText(nint self, nint text, int backward, int ignoreCase, nint* result) =>
        UiaThunk.GetWith<UiaTextRange, (nint Text, bool Backward, bool IgnoreCase), nint>(
            self,
            (text, backward != 0, ignoreCase != 0),
            result,
            static (t, query) => t.FindText(query));

    /// <summary>The <c>ITextRangeProvider::GetAttributeValue</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="attribute">The attribute identifier.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetAttributeValue(nint self, int attribute, UiaVariant* result) =>
        UiaThunk.GetWith<UiaTextRange, int, UiaVariant>(self, attribute, result, static (t, id) => t.ReadAttribute(id));

    /// <summary>The <c>ITextRangeProvider::GetBoundingRectangles</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the <c>SAFEARRAY</c> of doubles.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetBoundingRectangles(nint self, nint* result) => UiaThunk.Get<UiaTextRange, nint>(self, result, static t => t.ReadRectangles());

    /// <summary>The <c>ITextRangeProvider::GetEnclosingElement</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the element.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetEnclosingElement(nint self, nint* result) => UiaThunk.Get<UiaTextRange, nint>(self, result, static t => t.ReadEnclosingElement());

    /// <summary>The <c>ITextRangeProvider::GetText</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="maxLength">The most characters to return, or minus one.</param>
    /// <param name="result">Receives the <c>BSTR</c>.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetText(nint self, int maxLength, nint* result) =>
        UiaThunk.GetWith<UiaTextRange, int, nint>(self, maxLength, result, static (t, length) => t.ReadText(length));

    /// <summary>The <c>ITextRangeProvider::Move</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="unit">The <c>TextUnit</c>.</param>
    /// <param name="count">The number of units.</param>
    /// <param name="result">Receives the number of units moved.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Move(nint self, int unit, int count, int* result) =>
        UiaThunk.GetWith<UiaTextRange, (int Unit, int Count), int>(self, (unit, count), result, static (t, move) => t.Move(move));

    /// <summary>The <c>ITextRangeProvider::MoveEndpointByUnit</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="unit">The <c>TextUnit</c>.</param>
    /// <param name="count">The number of units.</param>
    /// <param name="result">Receives the number of units moved.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int MoveEndpointByUnit(nint self, int endpoint, int unit, int count, int* result) =>
        UiaThunk.GetWith<UiaTextRange, (int Endpoint, int Unit, int Count), int>(
            self,
            (endpoint, unit, count),
            result,
            static (t, move) => t.MoveEndpointByUnit(move));

    /// <summary>The <c>ITextRangeProvider::MoveEndpointByRange</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="endpoint">The endpoint of this range.</param>
    /// <param name="targetRange">The other range.</param>
    /// <param name="targetEndpoint">The endpoint of the other range.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int MoveEndpointByRange(nint self, int endpoint, nint targetRange, int targetEndpoint) =>
        UiaThunk.Call<UiaTextRange, (int Endpoint, nint Target, int TargetEndpoint)>(
            self,
            (endpoint, targetRange, targetEndpoint),
            static (t, move) => t.MoveEndpointByRange(move));

    /// <summary>The <c>ITextRangeProvider::Select</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Select(nint self) => UiaThunk.Call<UiaTextRange>(self, static t => t.Select());

    /// <summary>The <c>ITextRangeProvider::AddToSelection</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int AddToSelection(nint self) => UiaThunk.Call<UiaTextRange>(self, static t => t.AddToSelection());

    /// <summary>The <c>ITextRangeProvider::RemoveFromSelection</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int RemoveFromSelection(nint self) => UiaThunk.Call<UiaTextRange>(self, static t => t.RemoveFromSelection());

    /// <summary>The <c>ITextRangeProvider::ScrollIntoView</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="alignToTop">One to align the range with the top of the view.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ScrollIntoView(nint self, int alignToTop) =>
        UiaThunk.Call<UiaTextRange, bool>(self, alignToTop != 0, static (t, align) => t.ScrollIntoView(align));

    /// <summary>The <c>ITextRangeProvider::GetChildren</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the <c>SAFEARRAY</c> of elements.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetChildren(nint self, nint* result) => UiaThunk.Get<UiaTextRange, nint>(self, result, static t => t.ReadChildren());

    /// <summary>The <c>ITextRangeProvider2::ShowContextMenu</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>, which is <c>UIA_E_NOTSUPPORTED</c> when the managed range does not implement <c>ITextRangeContextMenuProvider</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ShowContextMenu(nint self) => UiaThunk.Call<UiaTextRange>(self, static t => t.ShowContextMenu());

    /// <summary>Finds a range with an attribute value on the thread of the provider.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="attribute">The attribute identifier.</param>
    /// <param name="value">The value to look for.</param>
    /// <param name="backward"><see langword="true"/> to search backward.</param>
    /// <param name="result">Receives the found range, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private static int FindByAttribute(nint self, int attribute, UiaVariant value, bool backward, nint* result) =>
        UiaThunk.GetWith<UiaTextRange, (int Attribute, UiaVariant Value, bool Backward), nint>(
            self,
            (attribute, value, backward),
            result,
            static (t, query) => t.FindAttribute(query));
}
