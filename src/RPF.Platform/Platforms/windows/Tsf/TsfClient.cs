// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Win32/UnsafeNativeMethodsTextServices.cs.
namespace RPF.Platform.Windows;

/// <summary>Calls the Text Services Framework interfaces through their function tables, without the built-in COM interop; the slots follow <c>msctf.h</c> and <c>textstor.h</c>.</summary>
internal static unsafe class TsfClient
{
    /// <summary>The slot of <c>ITfThreadMgr::Activate</c>.</summary>
    internal const int ThreadActivateSlot = 3;

    /// <summary>The slot of <c>ITfThreadMgr::Deactivate</c>.</summary>
    internal const int ThreadDeactivateSlot = 4;

    /// <summary>The slot of <c>ITfThreadMgr::CreateDocumentMgr</c>.</summary>
    internal const int ThreadCreateDocumentSlot = 5;

    /// <summary>The slot of <c>ITfThreadMgr::SetFocus</c>.</summary>
    internal const int ThreadSetFocusSlot = 8;

    /// <summary>The slot of <c>ITfThreadMgr::AssociateFocus</c>.</summary>
    internal const int ThreadAssociateFocusSlot = 9;

    /// <summary>The slot of <c>ITfThreadMgr::GetFunctionProvider</c>.</summary>
    internal const int ThreadFunctionProviderSlot = 11;

    /// <summary>The slot of <c>ITfThreadMgr::GetGlobalCompartment</c>.</summary>
    internal const int ThreadGlobalCompartmentSlot = 13;

    /// <summary>The slot of <c>ITfDocumentMgr::CreateContext</c>.</summary>
    internal const int DocumentCreateContextSlot = 3;

    /// <summary>The slot of <c>ITfDocumentMgr::Push</c>.</summary>
    internal const int DocumentPushSlot = 4;

    /// <summary>The slot of <c>ITfDocumentMgr::Pop</c>.</summary>
    internal const int DocumentPopSlot = 5;

    /// <summary>The slot of <c>ITfContext::RequestEditSession</c>.</summary>
    internal const int ContextRequestEditSessionSlot = 3;

    /// <summary>The slot of <c>ITfContext::GetSelection</c>.</summary>
    internal const int ContextGetSelectionSlot = 5;

    /// <summary>The slot of <c>ITfContext::GetStart</c>.</summary>
    internal const int ContextGetStartSlot = 7;

    /// <summary>The slot of <c>ITfContext::GetProperty</c>.</summary>
    internal const int ContextGetPropertySlot = 12;

    /// <summary>The slot of <c>ITfCompositionView::GetRange</c>.</summary>
    internal const int ViewGetRangeSlot = 4;

    /// <summary>The slot of <c>ITfRange::GetContext</c>.</summary>
    internal const int RangeGetContextSlot = 24;

    /// <summary>The slot of <c>ITfRangeACP::GetExtent</c>.</summary>
    internal const int RangeGetExtentSlot = 25;

    /// <summary>The slot of <c>ITfRangeACP::SetExtent</c>.</summary>
    internal const int RangeSetExtentSlot = 26;

    /// <summary>The slot of <c>ITfProperty::EnumRanges</c>.</summary>
    internal const int PropertyEnumRangesSlot = 4;

    /// <summary>The slot of <c>ITfProperty::GetValue</c>.</summary>
    internal const int PropertyGetValueSlot = 5;

    /// <summary>The slot of <c>IEnumTfRanges::Next</c>.</summary>
    internal const int RangesNextSlot = 4;

    /// <summary>The slot of <c>ITfCompartmentMgr::GetCompartment</c>.</summary>
    internal const int CompartmentMgrGetSlot = 3;

    /// <summary>The slot of <c>ITfCompartment::SetValue</c>.</summary>
    internal const int CompartmentSetValueSlot = 3;

    /// <summary>The slot of <c>ITfCompartment::GetValue</c>.</summary>
    internal const int CompartmentGetValueSlot = 4;

    /// <summary>The slot of <c>ITfSource::AdviseSink</c>.</summary>
    internal const int SourceAdviseSlot = 3;

    /// <summary>The slot of <c>ITfSource::UnadviseSink</c>.</summary>
    internal const int SourceUnadviseSlot = 4;

    /// <summary>The slot of <c>ITfFunctionProvider::GetFunction</c>.</summary>
    internal const int ProviderGetFunctionSlot = 5;

    /// <summary>The slot of <c>ITfFnReconversion::QueryRange</c>.</summary>
    internal const int ReconversionQuerySlot = 4;

    /// <summary>The slot of <c>ITfFnReconversion::Reconvert</c>.</summary>
    internal const int ReconversionReconvertSlot = 6;

    /// <summary>The slot of <c>ITfCategoryMgr::GetGUID</c>.</summary>
    internal const int CategoryGetGuidSlot = 15;

    /// <summary>The slot of <c>ITfDisplayAttributeMgr::GetDisplayAttributeInfo</c>.</summary>
    internal const int DisplayManagerGetInfoSlot = 5;

    /// <summary>The slot of <c>ITfDisplayAttributeInfo::GetAttributeInfo</c>.</summary>
    internal const int DisplayInfoGetAttributeSlot = 5;

    /// <summary>The slot of <c>ITextStoreACPSink::OnLockGranted</c>.</summary>
    internal const int SinkOnLockGrantedSlot = TsfConstants.SinkLockGrantedSlot;

    /// <summary>Gets the address of a method in the function table of an interface pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>The function pointer.</returns>
    internal static nint Slot(nint self, int slot) => (*(nint**)self)[slot];

    /// <summary>Calls a method that takes no argument but the interface pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call(nint self, int slot) => ((delegate* unmanaged[Stdcall]<nint, int>)Slot(self, slot))(self);

    /// <summary>Calls a method that takes one pointer argument.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call(nint self, int slot, nint argument) => ((delegate* unmanaged[Stdcall]<nint, nint, int>)Slot(self, slot))(self, argument);

    /// <summary>Calls a method that takes two pointer arguments.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call(nint self, int slot, nint first, nint second) => ((delegate* unmanaged[Stdcall]<nint, nint, nint, int>)Slot(self, slot))(self, first, second);

    /// <summary>Calls <c>ITextStoreACPSink::OnLockGranted</c>.</summary>
    /// <param name="sink">The sink.</param>
    /// <param name="flags">The lock flags that were granted.</param>
    /// <returns>The <c>HRESULT</c> of the sink.</returns>
    internal static int OnLockGranted(nint sink, int flags) => ((delegate* unmanaged[Stdcall]<nint, uint, int>)Slot(sink, SinkOnLockGrantedSlot))(sink, (uint)flags);

    /// <summary>Calls <c>ITextStoreACPSink::OnSelectionChange</c>.</summary>
    /// <param name="sink">The sink.</param>
    /// <returns>The <c>HRESULT</c> of the sink.</returns>
    internal static int OnSelectionChange(nint sink) => Call(sink, TsfConstants.SinkSelectionChangeSlot);

    /// <summary>Calls <c>ITextStoreACPSink::OnLayoutChange</c> with the layout of the document having changed.</summary>
    /// <param name="sink">The sink.</param>
    /// <param name="view">The view cookie.</param>
    /// <returns>The <c>HRESULT</c> of the sink.</returns>
    internal static int OnLayoutChange(nint sink, uint view) =>
        ((delegate* unmanaged[Stdcall]<nint, int, uint, int>)Slot(sink, TsfConstants.SinkLayoutChangeSlot))(sink, 0, view);

    /// <summary>Calls <c>ITextStoreACPSink::OnTextChange</c>.</summary>
    /// <param name="sink">The sink.</param>
    /// <param name="start">The start of the changed range.</param>
    /// <param name="oldEnd">The end of the range before the change.</param>
    /// <param name="newEnd">The end of the range after the change.</param>
    /// <returns>The <c>HRESULT</c> of the sink.</returns>
    internal static int OnTextChange(nint sink, int start, int oldEnd, int newEnd)
    {
        var change = new TsfTextChange { Start = start, OldEnd = oldEnd, NewEnd = newEnd };
        return ((delegate* unmanaged[Stdcall]<nint, uint, TsfTextChange*, int>)Slot(sink, TsfConstants.SinkTextChangeSlot))(sink, 0, &change);
    }
}
