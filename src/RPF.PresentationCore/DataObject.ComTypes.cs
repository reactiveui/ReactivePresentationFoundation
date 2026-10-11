// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices.ComTypes;

namespace System.Windows;

/// <summary>The <see cref="System.Runtime.InteropServices.ComTypes.IDataObject"/> contract of <see cref="DataObject"/>.</summary>
public sealed partial class DataObject : System.Runtime.InteropServices.ComTypes.IDataObject
{
    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST1305", Justification = "Preserve canonical public parameter names.")]
    int System.Runtime.InteropServices.ComTypes.IDataObject.DAdvise(ref FORMATETC pFormatetc, ADVF advf, IAdviseSink adviseSink, out int connection)
    {
        connection = 0;
        return DataObjectOle.OleEAdviseNotSupported;
    }

    /// <inheritdoc/>
    void System.Runtime.InteropServices.ComTypes.IDataObject.DUnadvise(int connection) => throw DataObjectOle.AdviseNotSupported();

    /// <inheritdoc/>
    int System.Runtime.InteropServices.ComTypes.IDataObject.EnumDAdvise(out IEnumSTATDATA? enumAdvise)
    {
        enumAdvise = null;
        return DataObjectOle.OleEAdviseNotSupported;
    }

    /// <inheritdoc/>
    IEnumFORMATETC System.Runtime.InteropServices.ComTypes.IDataObject.EnumFormatEtc(DATADIR direction) =>
        direction == DATADIR.DATADIR_GET ? new DataObjectFormatEnumerator(DataObjectOle.Enumerate(this)) : throw DataObjectOle.NotImplemented();

    /// <inheritdoc/>
    int System.Runtime.InteropServices.ComTypes.IDataObject.GetCanonicalFormatEtc(ref FORMATETC formatIn, out FORMATETC formatOut)
    {
        formatOut = formatIn;
        formatOut.ptd = IntPtr.Zero;
        return DataObjectOle.DataSSameFormatEtc;
    }

    /// <inheritdoc/>
    void System.Runtime.InteropServices.ComTypes.IDataObject.GetData(ref FORMATETC format, out STGMEDIUM medium) =>
        medium = DataObjectOle.Render(this, format);

    /// <inheritdoc/>
    void System.Runtime.InteropServices.ComTypes.IDataObject.GetDataHere(ref FORMATETC format, ref STGMEDIUM medium) =>
        throw DataObjectOle.NotImplemented();

    /// <inheritdoc/>
    int System.Runtime.InteropServices.ComTypes.IDataObject.QueryGetData(ref FORMATETC format) => DataObjectOle.Query(this, format);

    /// <inheritdoc/>
    void System.Runtime.InteropServices.ComTypes.IDataObject.SetData(ref FORMATETC formatIn, ref STGMEDIUM medium, bool release) =>
        DataObjectOle.Store(this, formatIn, ref medium, release);
}
