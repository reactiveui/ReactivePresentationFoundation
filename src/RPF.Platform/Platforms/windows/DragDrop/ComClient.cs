// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Calls the methods of native interfaces through their function tables, without the built-in COM interop.</summary>
internal static unsafe class ComClient
{
    /// <summary>The slot of <c>IDataObject::GetData</c>.</summary>
    internal const int DataGetSlot = 3;

    /// <summary>The slot of <c>IDataObject::GetDataHere</c>.</summary>
    internal const int DataGetHereSlot = 4;

    /// <summary>The slot of <c>IDataObject::QueryGetData</c>.</summary>
    internal const int DataQuerySlot = 5;

    /// <summary>The slot of <c>IDataObject::GetCanonicalFormatEtc</c>.</summary>
    internal const int DataCanonicalSlot = 6;

    /// <summary>The slot of <c>IDataObject::SetData</c>.</summary>
    internal const int DataSetSlot = 7;

    /// <summary>The slot of <c>IDataObject::EnumFormatEtc</c>.</summary>
    internal const int DataEnumerateSlot = 8;

    /// <summary>The slot of <c>IDataObject::DAdvise</c>.</summary>
    internal const int DataAdviseSlot = 9;

    /// <summary>The slot of <c>IDataObject::DUnadvise</c>.</summary>
    internal const int DataUnadviseSlot = 10;

    /// <summary>The slot of <c>IDataObject::EnumDAdvise</c>.</summary>
    internal const int DataEnumerateAdviseSlot = 11;

    /// <summary>The number of slots of <c>IDataObject</c>.</summary>
    internal const int DataObjectSlots = 12;

    /// <summary>The slot of <c>IEnumFORMATETC::Next</c>.</summary>
    internal const int EnumNextSlot = 3;

    /// <summary>The slot of <c>IEnumFORMATETC::Skip</c>.</summary>
    internal const int EnumSkipSlot = 4;

    /// <summary>The slot of <c>IEnumFORMATETC::Reset</c>.</summary>
    internal const int EnumResetSlot = 5;

    /// <summary>The slot of <c>IEnumFORMATETC::Clone</c>.</summary>
    internal const int EnumCloneSlot = 6;

    /// <summary>The number of slots of <c>IEnumFORMATETC</c>.</summary>
    internal const int EnumSlots = 7;

    /// <summary>The slot of <c>ISequentialStream::Read</c>.</summary>
    internal const int StreamReadSlot = 3;

    /// <summary>The slot of <c>ISequentialStream::Write</c>.</summary>
    internal const int StreamWriteSlot = 4;

    /// <summary>The slot of <c>IDragSourceHelper::InitializeFromBitmap</c>.</summary>
    internal const int SourceHelperBitmapSlot = 3;

    /// <summary>The slot of <c>IDropTargetHelper::DragEnter</c>.</summary>
    internal const int TargetHelperEnterSlot = 3;

    /// <summary>The slot of <c>IDropTargetHelper::DragLeave</c>.</summary>
    internal const int TargetHelperLeaveSlot = 4;

    /// <summary>The slot of <c>IDropTargetHelper::DragOver</c>.</summary>
    internal const int TargetHelperOverSlot = 5;

    /// <summary>The slot of <c>IDropTargetHelper::Drop</c>.</summary>
    internal const int TargetHelperDropSlot = 6;

    /// <summary>The slot of <c>IDropTarget::DragEnter</c>.</summary>
    internal const int TargetEnterSlot = 3;

    /// <summary>The slot of <c>IDropTarget::DragOver</c>.</summary>
    internal const int TargetOverSlot = 4;

    /// <summary>The slot of <c>IDropTarget::DragLeave</c>.</summary>
    internal const int TargetLeaveSlot = 5;

    /// <summary>The slot of <c>IDropTarget::Drop</c>.</summary>
    internal const int TargetDropSlot = 6;

    /// <summary>The number of slots of <c>IDropTarget</c>.</summary>
    internal const int DropTargetSlots = 7;

    /// <summary>The slot of <c>IDropSource::QueryContinueDrag</c>.</summary>
    internal const int SourceQuerySlot = 3;

    /// <summary>The slot of <c>IDropSource::GiveFeedback</c>.</summary>
    internal const int SourceFeedbackSlot = 4;

    /// <summary>The number of slots of <c>IDropSource</c>.</summary>
    internal const int DropSourceSlots = 5;

    /// <summary>Adds a reference to an interface pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The new count.</returns>
    internal static uint AddRef(nint self) => ((delegate* unmanaged[Stdcall]<nint, uint>)Slot(self, ComCallable.AddRefSlot))(self);

    /// <summary>Releases a reference to an interface pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The new count.</returns>
    internal static uint Release(nint self) => ((delegate* unmanaged[Stdcall]<nint, uint>)Slot(self, ComCallable.ReleaseSlot))(self);

    /// <summary>Asks an object for another interface.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="iid">The interface id.</param>
    /// <param name="result">Receives the interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int QueryInterface(nint self, Guid iid, out nint result)
    {
        nint found = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Slot(self, ComCallable.QueryInterfaceSlot))(self, &iid, &found);
        result = found;
        return hr;
    }

    /// <summary>Calls <c>IDataObject::GetData</c>.</summary>
    /// <param name="self">The data object.</param>
    /// <param name="format">The format asked for.</param>
    /// <param name="medium">Receives the data.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetData(nint self, FormatEtc* format, StgMedium* medium) =>
        ((delegate* unmanaged[Stdcall]<nint, FormatEtc*, StgMedium*, int>)Slot(self, DataGetSlot))(self, format, medium);

    /// <summary>Calls <c>IDataObject::QueryGetData</c>.</summary>
    /// <param name="self">The data object.</param>
    /// <param name="format">The format asked about.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int QueryGetData(nint self, FormatEtc* format) =>
        ((delegate* unmanaged[Stdcall]<nint, FormatEtc*, int>)Slot(self, DataQuerySlot))(self, format);

    /// <summary>Calls <c>IDataObject::SetData</c>.</summary>
    /// <param name="self">The data object.</param>
    /// <param name="format">The format of the data.</param>
    /// <param name="medium">The data.</param>
    /// <param name="release">Whether the data object releases the medium.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int SetData(nint self, FormatEtc* format, StgMedium* medium, bool release) =>
        ((delegate* unmanaged[Stdcall]<nint, FormatEtc*, StgMedium*, int, int>)Slot(self, DataSetSlot))(self, format, medium, release ? 1 : 0);

    /// <summary>Calls <c>IDataObject::EnumFormatEtc</c>.</summary>
    /// <param name="self">The data object.</param>
    /// <param name="direction">The direction, <c>DATADIR_GET</c> for the formats it offers.</param>
    /// <param name="enumerator">Receives the enumerator.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int EnumFormatEtc(nint self, uint direction, nint* enumerator) =>
        ((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Slot(self, DataEnumerateSlot))(self, direction, enumerator);

    /// <summary>Calls <c>IEnumFORMATETC::Next</c>.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="count">The number of formats asked for.</param>
    /// <param name="formats">Receives the formats.</param>
    /// <param name="fetched">Receives the number of formats written.</param>
    /// <returns>The <c>HRESULT</c>: <c>S_OK</c> when all were returned, <c>S_FALSE</c> at the end.</returns>
    internal static int Next(nint self, uint count, FormatEtc* formats, uint* fetched) =>
        ((delegate* unmanaged[Stdcall]<nint, uint, FormatEtc*, uint*, int>)Slot(self, EnumNextSlot))(self, count, formats, fetched);

    /// <summary>Gets the next format of an enumerator.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="format">Receives the format.</param>
    /// <returns><see langword="true"/> when a format was returned.</returns>
    internal static bool NextFormat(nint self, out FormatEtc format)
    {
        FormatEtc found = default;
        var result = Next(self, 1, &found, null);
        format = found;
        return result == OleConstants.Ok;
    }

    /// <summary>Calls <c>IDataObject::EnumFormatEtc</c> and returns the enumerator.</summary>
    /// <param name="self">The data object.</param>
    /// <param name="direction">The direction, <c>DATADIR_GET</c> for the formats it offers.</param>
    /// <param name="enumerator">Receives the enumerator.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int EnumerateFormats(nint self, uint direction, out nint enumerator)
    {
        nint found = 0;
        var result = EnumFormatEtc(self, direction, &found);
        enumerator = found;
        return result;
    }

    /// <summary>Reads from a stream.</summary>
    /// <param name="self">The stream.</param>
    /// <param name="buffer">Receives the bytes.</param>
    /// <param name="count">The size of the buffer.</param>
    /// <param name="read">Receives the number of bytes read.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int ReadBytes(nint self, byte* buffer, int count, out int read)
    {
        uint bytes = 0;
        var result = Read(self, buffer, (uint)count, &bytes);
        read = (int)bytes;
        return result;
    }

    /// <summary>Calls <c>ISequentialStream::Read</c>.</summary>
    /// <param name="self">The stream.</param>
    /// <param name="buffer">Receives the bytes.</param>
    /// <param name="count">The size of the buffer.</param>
    /// <param name="read">Receives the number of bytes read.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Read(nint self, byte* buffer, uint count, uint* read) =>
        ((delegate* unmanaged[Stdcall]<nint, byte*, uint, uint*, int>)Slot(self, StreamReadSlot))(self, buffer, count, read);

    /// <summary>Calls <c>ISequentialStream::Write</c>.</summary>
    /// <param name="self">The stream.</param>
    /// <param name="buffer">The bytes.</param>
    /// <param name="count">The number of bytes.</param>
    /// <param name="written">Receives the number of bytes written.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Write(nint self, byte* buffer, uint count, out uint written)
    {
        uint result;
        var hr = ((delegate* unmanaged[Stdcall]<nint, byte*, uint, uint*, int>)Slot(self, StreamWriteSlot))(self, buffer, count, &result);
        written = result;
        return hr;
    }

    /// <summary>Calls <c>IDragSourceHelper::InitializeFromBitmap</c>.</summary>
    /// <param name="self">The helper.</param>
    /// <param name="image">The drag image; the helper owns its bitmap when the call succeeds.</param>
    /// <param name="dataObject">The data object that the drag carries.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int InitializeFromBitmap(nint self, ShellDragImage* image, nint dataObject) =>
        ((delegate* unmanaged[Stdcall]<nint, ShellDragImage*, nint, int>)Slot(self, SourceHelperBitmapSlot))(self, image, dataObject);

    /// <summary>Calls <c>IDropTargetHelper::DragEnter</c>.</summary>
    /// <param name="self">The helper.</param>
    /// <param name="window">The window that is the target.</param>
    /// <param name="dataObject">The data object of the drag.</param>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The <c>DROPEFFECT_</c> the target applies.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int HelperDragEnter(nint self, nint window, nint dataObject, PointL* point, uint effect) =>
        ((delegate* unmanaged[Stdcall]<nint, nint, nint, PointL*, uint, int>)Slot(self, TargetHelperEnterSlot))(self, window, dataObject, point, effect);

    /// <summary>Calls <c>IDropTargetHelper::DragLeave</c>.</summary>
    /// <param name="self">The helper.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int HelperDragLeave(nint self) =>
        ((delegate* unmanaged[Stdcall]<nint, int>)Slot(self, TargetHelperLeaveSlot))(self);

    /// <summary>Calls <c>IDropTargetHelper::DragOver</c>.</summary>
    /// <param name="self">The helper.</param>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The <c>DROPEFFECT_</c> the target applies.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int HelperDragOver(nint self, PointL* point, uint effect) =>
        ((delegate* unmanaged[Stdcall]<nint, PointL*, uint, int>)Slot(self, TargetHelperOverSlot))(self, point, effect);

    /// <summary>Calls <c>IDropTargetHelper::Drop</c>.</summary>
    /// <param name="self">The helper.</param>
    /// <param name="dataObject">The data object of the drag.</param>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The <c>DROPEFFECT_</c> the target applied.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int HelperDrop(nint self, nint dataObject, PointL* point, uint effect) =>
        ((delegate* unmanaged[Stdcall]<nint, nint, PointL*, uint, int>)Slot(self, TargetHelperDropSlot))(self, dataObject, point, effect);

    /// <summary>Reads the function pointer in a slot of an interface.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>The function pointer.</returns>
    private static nint Slot(nint self, int slot) => (*(nint**)self)[slot];
}
