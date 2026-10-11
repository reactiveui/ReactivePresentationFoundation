// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/GridItemProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IGridItemProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaGridItemPattern
{
    /// <summary>The interface id of <c>IGridItemProvider</c>.</summary>
    internal static readonly Guid Iid = new("d02541f1-fb81-4d64-ae32-f520f8a6dbd1");

    /// <summary>The number of methods of <c>IGridItemProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 5;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IGridItemProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IGridItemProvider typed ? new(new UiaPattern<IGridItemProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IGridItemProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetRow);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetColumn);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetRowSpan);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetColumnSpan);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetContainingGrid);
        return builder.Table;
    }

    /// <summary>The <c>IGridItemProvider::get_Row</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetRow(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IGridItemProvider>, int>(self, result, static t => t.Provider.Row);

    /// <summary>The <c>IGridItemProvider::get_Column</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetColumn(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IGridItemProvider>, int>(self, result, static t => t.Provider.Column);

    /// <summary>The <c>IGridItemProvider::get_RowSpan</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetRowSpan(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IGridItemProvider>, int>(self, result, static t => t.Provider.RowSpan);

    /// <summary>The <c>IGridItemProvider::get_ColumnSpan</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetColumnSpan(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IGridItemProvider>, int>(self, result, static t => t.Provider.ColumnSpan);

    /// <summary>The <c>IGridItemProvider::get_ContainingGrid</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetContainingGrid(nint self, nint* result) =>
        UiaThunk.GetElement<UiaPattern<IGridItemProvider>>(self, result, static t => t.Provider.ContainingGrid);
}
