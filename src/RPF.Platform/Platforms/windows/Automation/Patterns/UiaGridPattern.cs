// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/GridProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IGridProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaGridPattern
{
    /// <summary>The interface id of <c>IGridProvider</c>.</summary>
    internal static readonly Guid Iid = new("b17d6187-0907-464b-a168-0ef17a1572b1");

    /// <summary>The number of methods of <c>IGridProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 3;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IGridProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IGridProvider typed ? new(new UiaPattern<IGridProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IGridProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, int, nint*, int>)&GetItem);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetRowCount);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetColumnCount);
        return builder.Table;
    }

    /// <summary>The <c>IGridProvider::GetItem</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="row">The row.</param>
    /// <param name="column">The column.</param>
    /// <param name="result">Receives the interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetItem(nint self, int row, int column, nint* result) =>
        UiaThunk.GetElement<UiaPattern<IGridProvider>, (int Row, int Column)>(self, (row, column), result, static (t, v) => t.Provider.GetItem(v.Row, v.Column));

    /// <summary>The <c>IGridProvider::get_RowCount</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetRowCount(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IGridProvider>, int>(self, result, static t => t.Provider.RowCount);

    /// <summary>The <c>IGridProvider::get_ColumnCount</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetColumnCount(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IGridProvider>, int>(self, result, static t => t.Provider.ColumnCount);
}
