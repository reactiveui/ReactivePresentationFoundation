// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The function table of <see cref="ManagedDataObject"/>.</summary>
internal sealed unsafe partial class ManagedDataObject
{
    /// <summary>Builds the function table of <c>IDataObject</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        var table = ComCallable.NewVtable(ComClient.DataObjectSlots);
        table[ComClient.DataGetSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, FormatEtc*, StgMedium*, int>)&GetDataThunk;
        table[ComClient.DataGetHereSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, FormatEtc*, StgMedium*, int>)&GetDataHereThunk;
        table[ComClient.DataQuerySlot] = (nint)(delegate* unmanaged[Stdcall]<nint, FormatEtc*, int>)&QueryGetDataThunk;
        table[ComClient.DataCanonicalSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, FormatEtc*, FormatEtc*, int>)&GetCanonicalThunk;
        table[ComClient.DataSetSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, FormatEtc*, StgMedium*, int, int>)&SetDataThunk;
        table[ComClient.DataEnumerateSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&EnumFormatEtcThunk;
        table[ComClient.DataAdviseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, FormatEtc*, uint, nint, uint*, int>)&AdviseThunk;
        table[ComClient.DataUnadviseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&UnadviseThunk;
        table[ComClient.DataEnumerateAdviseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&EnumerateAdviseThunk;
        return table;
    }

    /// <summary>The <c>IDataObject::GetData</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="format">The format asked for.</param>
    /// <param name="medium">Receives the data.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetDataThunk(nint self, FormatEtc* format, StgMedium* medium)
    {
        try
        {
            var target = ComCallable.Resolve<ManagedDataObject>(self);
            return target is null || medium is null ? OleConstants.InvalidPointer : target.GetData(format, medium);
        }
        catch (NotSupportedException error)
        {
            // An object that only BinaryFormatter can write fails for the target as it fails in WPF, with the failure code of the exception.
            return error.HResult;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IDataObject::GetDataHere</c> call, which is not supported.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="format">The format asked for.</param>
    /// <param name="medium">The memory to fill.</param>
    /// <returns><c>E_NOTIMPL</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetDataHereThunk(nint self, FormatEtc* format, StgMedium* medium) => OleConstants.NotImplemented;

    /// <summary>The <c>IDataObject::QueryGetData</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="format">The format asked about.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int QueryGetDataThunk(nint self, FormatEtc* format)
    {
        try
        {
            return ComCallable.Resolve<ManagedDataObject>(self)?.QueryGetData(format) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IDataObject::GetCanonicalFormatEtc</c> call, which answers that every format is its own canonical form.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="format">The format asked about.</param>
    /// <param name="canonical">Receives the canonical format.</param>
    /// <returns><c>DATA_S_SAMEFORMATETC</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetCanonicalThunk(nint self, FormatEtc* format, FormatEtc* canonical)
    {
        if (canonical is not null)
        {
            canonical->Device = 0;
        }

        return OleConstants.DataSameFormat;
    }

    /// <summary>The <c>IDataObject::SetData</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="format">The format of the data.</param>
    /// <param name="medium">The data.</param>
    /// <param name="release">Nonzero when this object releases the medium.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetDataThunk(nint self, FormatEtc* format, StgMedium* medium, int release)
    {
        try
        {
            return ComCallable.Resolve<ManagedDataObject>(self)?.SetData(format, medium, release != 0) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IDataObject::EnumFormatEtc</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="enumerator">Receives the enumerator.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int EnumFormatEtcThunk(nint self, uint direction, nint* enumerator)
    {
        try
        {
            return ComCallable.Resolve<ManagedDataObject>(self)?.EnumFormatEtc(direction, enumerator) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IDataObject::DAdvise</c> call, which is not supported.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="format">The format to watch.</param>
    /// <param name="flags">The advise flags.</param>
    /// <param name="sink">The sink.</param>
    /// <param name="connection">Receives the connection.</param>
    /// <returns><c>OLE_E_ADVISENOTSUPPORTED</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int AdviseThunk(nint self, FormatEtc* format, uint flags, nint sink, uint* connection) => OleConstants.AdviseNotSupported;

    /// <summary>The <c>IDataObject::DUnadvise</c> call, which is not supported.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="connection">The connection.</param>
    /// <returns><c>OLE_E_ADVISENOTSUPPORTED</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int UnadviseThunk(nint self, uint connection) => OleConstants.AdviseNotSupported;

    /// <summary>The <c>IDataObject::EnumDAdvise</c> call, which is not supported.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="enumerator">Receives the enumerator.</param>
    /// <returns><c>OLE_E_ADVISENOTSUPPORTED</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int EnumerateAdviseThunk(nint self, nint* enumerator) => OleConstants.AdviseNotSupported;
}
