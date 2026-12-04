// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/TableProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>ITableProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaTablePattern
{
    /// <summary>The interface id of <c>ITableProvider</c>.</summary>
    internal static readonly Guid Iid = new("9c860395-97b3-490a-b52a-858cc22af166");

    /// <summary>The number of methods of <c>ITableProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 3;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="ITableProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is ITableProvider typed ? new(new UiaPattern<ITableProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>ITableProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetRowHeaders);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetColumnHeaders);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetRowOrColumnMajor);
        return builder.Table;
    }

    /// <summary>The <c>ITableProvider::GetRowHeaders</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the array.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetRowHeaders(nint self, nint* result) =>
        UiaThunk.GetElements<UiaPattern<ITableProvider>>(self, result, static t => t.Provider.GetRowHeaders());

    /// <summary>The <c>ITableProvider::GetColumnHeaders</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the array.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetColumnHeaders(nint self, nint* result) =>
        UiaThunk.GetElements<UiaPattern<ITableProvider>>(self, result, static t => t.Provider.GetColumnHeaders());

    /// <summary>The <c>ITableProvider::get_RowOrColumnMajor</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetRowOrColumnMajor(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<ITableProvider>, int>(self, result, static t => (int)t.Provider.RowOrColumnMajor);
}
