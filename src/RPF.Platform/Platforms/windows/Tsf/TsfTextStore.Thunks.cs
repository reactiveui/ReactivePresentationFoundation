// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextStore.cs.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The function tables and the calls of the text services into <see cref="TsfTextStore"/>.</summary>
internal sealed unsafe partial class TsfTextStore
{
    /// <summary>Builds the function table of <c>ITextStoreACP</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildStoreVtable()
    {
        var table = ComCallable.NewVtable(TsfConstants.StoreSlots);
        table[TsfConstants.StoreAdviseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint, uint, int>)&AdviseSinkThunk;
        table[TsfConstants.StoreUnadviseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&UnadviseSinkThunk;
        table[TsfConstants.StoreRequestLockSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int*, int>)&RequestLockThunk;
        table[TsfConstants.StoreGetStatusSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, TsfStatus*, int>)&GetStatusThunk;
        table[TsfConstants.StoreQueryInsertSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int, int, uint, int*, int*, int>)&QueryInsertThunk;
        table[TsfConstants.StoreGetSelectionSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, uint, TsfSelection*, uint*, int>)&GetSelectionThunk;
        table[TsfConstants.StoreSetSelectionSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, TsfSelection*, int>)&SetSelectionThunk;
        table[TsfConstants.StoreGetTextSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int, int, char*, uint, uint*, TsfRunInfo*, uint, uint*, int*, int>)&GetTextThunk;
        table[TsfConstants.StoreSetTextSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int, int, char*, uint, TsfTextChange*, int>)&SetTextThunk;
        table[TsfConstants.StoreGetFormattedTextSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int, int, nint*, int>)&GetFormattedTextThunk;
        table[TsfConstants.StoreGetEmbeddedSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int, Guid*, Guid*, nint*, int>)&GetEmbeddedThunk;
        table[TsfConstants.StoreQueryInsertEmbeddedSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint, int*, int>)&QueryInsertEmbeddedThunk;
        table[TsfConstants.StoreInsertEmbeddedSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int, int, nint, TsfTextChange*, int>)&InsertEmbeddedThunk;
        table[TsfConstants.StoreInsertTextAtSelectionSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, char*, uint, int*, int*, TsfTextChange*, int>)&InsertTextAtSelectionThunk;
        table[TsfConstants.StoreInsertEmbeddedAtSelectionSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint, int*, int*, TsfTextChange*, int>)&InsertEmbeddedAtSelectionThunk;
        table[TsfConstants.StoreRequestSupportedAttrsSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, uint, Guid*, int>)&RequestSupportedAttrsThunk;
        table[TsfConstants.StoreRequestAttrsAtPositionSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int, uint, Guid*, uint, int>)&RequestAttrsAtPositionThunk;
        table[TsfConstants.StoreRequestAttrsTransitioningSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int, uint, Guid*, uint, int>)&RequestAttrsAtPositionThunk;
        table[TsfConstants.StoreFindNextAttrTransitionSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int, int, uint, Guid*, uint, int*, int*, int*, int>)&FindNextAttrTransitionThunk;
        table[TsfConstants.StoreRetrieveRequestedAttrsSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint, uint*, int>)&RetrieveRequestedAttrsThunk;
        table[TsfConstants.StoreGetEndSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetEndThunk;
        table[TsfConstants.StoreGetActiveViewSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint*, int>)&GetActiveViewThunk;
        table[TsfConstants.StoreGetAcpFromPointSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint, uint, int*, int>)&GetAcpFromPointThunk;
        table[TsfConstants.StoreGetTextExtSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int, int, NativeRect*, int*, int>)&GetTextExtThunk;
        table[TsfConstants.StoreGetScreenExtSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, NativeRect*, int>)&GetScreenExtThunk;
        table[TsfConstants.StoreGetWndSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&GetWndThunk;
        return table;
    }

    /// <summary>Builds the function table of <c>ITfContextOwnerCompositionSink</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildCompositionVtable()
    {
        var table = ComCallable.NewVtable(TsfConstants.CompositionSinkSlots);
        table[TsfConstants.CompositionStartSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int*, int>)&StartCompositionThunk;
        table[TsfConstants.CompositionUpdateSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, nint, int>)&UpdateCompositionThunk;
        table[TsfConstants.CompositionEndSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&EndCompositionThunk;
        return table;
    }

    /// <summary>The <c>ITextStoreACP::AdviseSink</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="interfaceId">The interface of the sink.</param>
    /// <param name="sink">The sink.</param>
    /// <param name="mask">The events the sink wants.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int AdviseSinkThunk(nint self, Guid* interfaceId, nint sink, uint mask)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            return store is null || interfaceId is null || sink == 0 ? OleConstants.InvalidPointer : store.AdviseSink(*interfaceId, sink);
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::UnadviseSink</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="sink">The sink.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int UnadviseSinkThunk(nint self, nint sink)
    {
        try
        {
            return sink == 0 ? OleConstants.InvalidPointer : ComCallable.Resolve<TsfTextStore>(self)?.UnadviseSink() ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::RequestLock</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="flags">The lock flags.</param>
    /// <param name="session">Receives the result of the lock session.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int RequestLockThunk(nint self, uint flags, int* session)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || session is null)
            {
                return OleConstants.InvalidPointer;
            }

            var hr = store.RequestLock((int)flags, out var result);
            *session = result;
            return hr;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::GetStatus</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="status">Receives the status.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetStatusThunk(nint self, TsfStatus* status)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || status is null)
            {
                return OleConstants.InvalidPointer;
            }

            status->Dynamic = (uint)store.Model.DynamicStatus;
            status->Static = TsfConstants.StatusNoHiddenText;
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::QueryInsert</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="start">The start of the range that the text would replace.</param>
    /// <param name="end">The end of that range.</param>
    /// <param name="length">The length of the text.</param>
    /// <param name="resultStart">Receives the start of the range that the text would replace.</param>
    /// <param name="resultEnd">Receives the end of that range.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int QueryInsertThunk(nint self, int start, int end, uint length, int* resultStart, int* resultEnd)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || resultStart is null || resultEnd is null)
            {
                return OleConstants.InvalidPointer;
            }

            var hr = store.Model.QueryInsert(start, end, (int)length, out var first, out var last);
            *resultStart = first;
            *resultEnd = last;
            return hr;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::GetSelection</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="index">The index of the selection, or the default selection.</param>
    /// <param name="count">The number of selections asked for.</param>
    /// <param name="selection">Receives the selections.</param>
    /// <param name="fetched">Receives the number of selections written.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetSelectionThunk(nint self, uint index, uint count, TsfSelection* selection, uint* fetched)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || selection is null || fetched is null)
            {
                return OleConstants.InvalidPointer;
            }

            *fetched = 0;
            if (count == 0 || (index != 0 && (int)index != TsfConstants.DefaultSelection))
            {
                return OleConstants.InvalidArgument;
            }

            var hr = store.Model.GetSelection(out var start, out var end, out var activeEnd);
            if (hr != OleConstants.Ok)
            {
                return hr;
            }

            *selection = new() { Start = start, End = end, ActiveEnd = activeEnd };
            *fetched = 1;
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::SetSelection</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="count">The number of selections.</param>
    /// <param name="selection">The selections.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetSelectionThunk(nint self, uint count, TsfSelection* selection)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || selection is null)
            {
                return OleConstants.InvalidPointer;
            }

            return count == 0 ? OleConstants.InvalidArgument : store.Model.SetSelection(selection->Start, selection->End, selection->ActiveEnd);
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::GetText</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range, or -1.</param>
    /// <param name="plain">Receives the text.</param>
    /// <param name="plainRequested">The size of the buffer in code units.</param>
    /// <param name="plainReturned">Receives the number of code units copied.</param>
    /// <param name="runs">Receives the runs.</param>
    /// <param name="runsRequested">The number of runs the buffer takes.</param>
    /// <param name="runsReturned">Receives the number of runs written.</param>
    /// <param name="next">Receives the position after the text.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "The parameter list is fixed by the COM ITextStoreACP::GetText vtable contract of Text Services Framework.")]
    private static int GetTextThunk(nint self, int start, int end, char* plain, uint plainRequested, uint* plainReturned, TsfRunInfo* runs, uint runsRequested, uint* runsReturned, int* next)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || plainReturned is null || runsReturned is null || next is null)
            {
                return OleConstants.InvalidPointer;
            }

            var hr = store.Model.GetText(start, end, new(plain, plain is null ? 0 : (int)plainRequested), out var copied, out var after);
            *plainReturned = (uint)copied;
            *next = after;
            *runsReturned = 0;
            if (hr == OleConstants.Ok && runs is not null && runsRequested != 0 && copied > 0)
            {
                *runs = new() { Count = (uint)copied, Type = 0 };
                *runsReturned = 1;
            }

            return hr;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::SetText</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="flags">The flags.</param>
    /// <param name="start">The start of the range to replace.</param>
    /// <param name="end">The end of the range to replace.</param>
    /// <param name="text">The new text.</param>
    /// <param name="length">The length of the new text.</param>
    /// <param name="change">Receives the change.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetTextThunk(nint self, uint flags, int start, int end, char* text, uint length, TsfTextChange* change)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || (text is null && length != 0))
            {
                return OleConstants.InvalidPointer;
            }

            var hr = store.Model.SetText(start, end, new(text, (int)length), out var newEnd, out var oldEnd);
            if (hr == OleConstants.Ok && change is not null)
            {
                *change = new() { Start = start, OldEnd = oldEnd, NewEnd = newEnd };
            }

            return hr;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::GetFormattedText</c> call, which is not supported.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <param name="data">Receives the data object.</param>
    /// <returns><c>E_NOTIMPL</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetFormattedTextThunk(nint self, int start, int end, nint* data) => OleConstants.NotImplemented;

    /// <summary>The <c>ITextStoreACP::GetEmbedded</c> call: the document has no embedded objects.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="position">The position of the object.</param>
    /// <param name="service">The service.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="embedded">Receives the object.</param>
    /// <returns><c>TS_E_FORMAT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetEmbeddedThunk(nint self, int position, Guid* service, Guid* interfaceId, nint* embedded) => TsfConstants.Format;

    /// <summary>The <c>ITextStoreACP::QueryInsertEmbedded</c> call: embedded objects cannot be inserted.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="service">The service.</param>
    /// <param name="format">The format.</param>
    /// <param name="insertable">Receives whether the object can be inserted.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int QueryInsertEmbeddedThunk(nint self, Guid* service, nint format, int* insertable)
    {
        if (insertable is not null)
        {
            *insertable = 0;
        }

        return OleConstants.Ok;
    }

    /// <summary>The <c>ITextStoreACP::InsertEmbedded</c> call, which is not supported.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="flags">The flags.</param>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <param name="data">The object.</param>
    /// <param name="change">Receives the change.</param>
    /// <returns><c>TS_E_FORMAT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int InsertEmbeddedThunk(nint self, uint flags, int start, int end, nint data, TsfTextChange* change) => TsfConstants.Format;

    /// <summary>The <c>ITextStoreACP::InsertTextAtSelection</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="flags">The flags.</param>
    /// <param name="text">The new text.</param>
    /// <param name="length">The length of the text.</param>
    /// <param name="start">Receives the start of the inserted text.</param>
    /// <param name="end">Receives the end of the inserted text.</param>
    /// <param name="change">Receives the change.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int InsertTextAtSelectionThunk(nint self, uint flags, char* text, uint length, int* start, int* end, TsfTextChange* change)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || (text is null && length != 0))
            {
                return OleConstants.InvalidPointer;
            }

            var query = (flags & TsfConstants.InsertQueryOnly) != 0;
            var hr = store.Model.InsertTextAtSelection(new(text, (int)length), query, out var first, out var last, out var oldEnd);
            if (hr != OleConstants.Ok)
            {
                return hr;
            }

            if (start is not null)
            {
                *start = first;
            }

            if (end is not null)
            {
                *end = last;
            }

            if (change is not null && !query)
            {
                *change = new() { Start = first, OldEnd = oldEnd, NewEnd = last };
            }

            return hr;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::InsertEmbeddedAtSelection</c> call, which is not supported.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="flags">The flags.</param>
    /// <param name="data">The object.</param>
    /// <param name="start">Receives the start.</param>
    /// <param name="end">Receives the end.</param>
    /// <param name="change">Receives the change.</param>
    /// <returns><c>TS_E_FORMAT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int InsertEmbeddedAtSelectionThunk(nint self, uint flags, nint data, int* start, int* end, TsfTextChange* change) => TsfConstants.Format;

    /// <summary>The <c>ITextStoreACP::RequestSupportedAttrs</c> call: no attribute is supported.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="flags">The flags.</param>
    /// <param name="count">The number of attributes.</param>
    /// <param name="attributes">The attributes.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int RequestSupportedAttrsThunk(nint self, uint flags, uint count, Guid* attributes) => OleConstants.Ok;

    /// <summary>The <c>ITextStoreACP::RequestAttrsAtPosition</c> and <c>RequestAttrsTransitioningAtPosition</c> calls: no attribute is supported.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="position">The position.</param>
    /// <param name="count">The number of attributes.</param>
    /// <param name="attributes">The attributes.</param>
    /// <param name="flags">The flags.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int RequestAttrsAtPositionThunk(nint self, int position, uint count, Guid* attributes, uint flags) => OleConstants.Ok;

    /// <summary>The <c>ITextStoreACP::FindNextAttrTransition</c> call: no attribute changes, so there is no transition.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="start">The start of the search.</param>
    /// <param name="halt">The position where the search stops.</param>
    /// <param name="count">The number of attributes.</param>
    /// <param name="attributes">The attributes.</param>
    /// <param name="flags">The flags.</param>
    /// <param name="next">Receives the position of the transition.</param>
    /// <param name="found">Receives whether a transition was found.</param>
    /// <param name="offset">Receives the offset of the transition.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "The parameter list is fixed by the COM ITextStoreACP::FindNextAttrTransition vtable contract of TSF.")]
    private static int FindNextAttrTransitionThunk(nint self, int start, int halt, uint count, Guid* attributes, uint flags, int* next, int* found, int* offset)
    {
        if (next is not null)
        {
            *next = halt;
        }

        if (found is not null)
        {
            *found = 0;
        }

        if (offset is not null)
        {
            *offset = 0;
        }

        return OleConstants.Ok;
    }

    /// <summary>The <c>ITextStoreACP::RetrieveRequestedAttrs</c> call: none were requested.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="count">The size of the buffer.</param>
    /// <param name="values">The buffer.</param>
    /// <param name="fetched">Receives the number of attributes written.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int RetrieveRequestedAttrsThunk(nint self, uint count, nint values, uint* fetched)
    {
        if (fetched is not null)
        {
            *fetched = 0;
        }

        return OleConstants.Ok;
    }

    /// <summary>The <c>ITextStoreACP::GetEndACP</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="end">Receives the length of the document.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetEndThunk(nint self, int* end)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || end is null)
            {
                return OleConstants.InvalidPointer;
            }

            if ((store.Model.Lock & TsfConstants.LockRead) == 0)
            {
                return TsfConstants.NoLock;
            }

            *end = store.Model.Length;
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::GetActiveView</c> call: the document has one view.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="view">Receives the view cookie.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetActiveViewThunk(nint self, uint* view)
    {
        if (view is null)
        {
            return OleConstants.InvalidPointer;
        }

        *view = 0;
        return OleConstants.Ok;
    }

    /// <summary>The <c>ITextStoreACP::GetACPFromPoint</c> call, which is not supported: the control gives no hit testing to the text services.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="view">The view cookie.</param>
    /// <param name="point">The point.</param>
    /// <param name="flags">The flags.</param>
    /// <param name="position">Receives the position.</param>
    /// <returns><c>TS_E_NOLAYOUT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetAcpFromPointThunk(nint self, uint view, nint point, uint flags, int* position) => TsfConstants.NoLayout;

    /// <summary>The <c>ITextStoreACP::GetTextExt</c> call: every range has the rectangle of the caret, because the control reports only that.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="view">The view cookie.</param>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <param name="rectangle">Receives the rectangle in screen pixels.</param>
    /// <param name="clipped">Receives whether the range is clipped.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetTextExtThunk(nint self, uint view, int start, int end, NativeRect* rectangle, int* clipped)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || rectangle is null || clipped is null)
            {
                return OleConstants.InvalidPointer;
            }

            if ((store.Model.Lock & TsfConstants.LockRead) == 0)
            {
                return TsfConstants.NoLock;
            }

            if (store.CaretScreenRectangle is not { } caret)
            {
                return TsfConstants.NoLayout;
            }

            *rectangle = caret;
            *clipped = 0;
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::GetScreenExt</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="view">The view cookie.</param>
    /// <param name="rectangle">Receives the client area of the window in screen pixels.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetScreenExtThunk(nint self, uint view, NativeRect* rectangle)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || rectangle is null)
            {
                return OleConstants.InvalidPointer;
            }

            *rectangle = store.ClientScreenRectangle;
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITextStoreACP::GetWnd</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="view">The view cookie.</param>
    /// <param name="window">Receives the window handle.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetWndThunk(nint self, uint view, nint* window)
    {
        var store = ComCallable.Resolve<TsfTextStore>(self);
        if (store is null || window is null)
        {
            return OleConstants.InvalidPointer;
        }

        *window = store.Window;
        return OleConstants.Ok;
    }

    /// <summary>The <c>ITfContextOwnerCompositionSink::OnStartComposition</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="view">The composition view.</param>
    /// <param name="accepted">Receives whether the composition may start.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int StartCompositionThunk(nint self, nint view, int* accepted)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null || accepted is null)
            {
                return OleConstants.InvalidPointer;
            }

            var extent = store.ReadViewExtent(view, true);
            *accepted = extent is { } range && store.Model.StartComposition(range.Start, range.End) ? 1 : 0;
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITfContextOwnerCompositionSink::OnUpdateComposition</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="view">The composition view.</param>
    /// <param name="range">The new range of the composition, or null when it did not move.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int UpdateCompositionThunk(nint self, nint view, nint range)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null)
            {
                return OleConstants.InvalidPointer;
            }

            var extent = range == 0 ? store.ReadViewExtent(view, true) : store.ReadViewExtent(range, false);
            if (extent is { } updated)
            {
                store.Model.UpdateComposition(updated.Start, updated.End);
            }

            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>ITfContextOwnerCompositionSink::OnEndComposition</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="view">The composition view.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int EndCompositionThunk(nint self, nint view)
    {
        try
        {
            var store = ComCallable.Resolve<TsfTextStore>(self);
            if (store is null)
            {
                return OleConstants.InvalidPointer;
            }

            // The range of the view may already be collapsed here, so the range of the last update is the result.
            store.Model.EndComposition();
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }
}
