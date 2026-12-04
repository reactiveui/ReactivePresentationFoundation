// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/TableItemProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>ITableItemProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaTableItemPattern
{
    /// <summary>The interface id of <c>ITableItemProvider</c>.</summary>
    internal static readonly Guid Iid = new("b9734fa6-771f-4d78-9c90-2517999349cd");

    /// <summary>The number of methods of <c>ITableItemProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 2;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="ITableItemProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is ITableItemProvider typed ? new(new UiaPattern<ITableItemProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>ITableItemProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetRowHeaderItems);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetColumnHeaderItems);
        return builder.Table;
    }

    /// <summary>The <c>ITableItemProvider::GetRowHeaderItems</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the array.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetRowHeaderItems(nint self, nint* result) =>
        UiaThunk.GetElements<UiaPattern<ITableItemProvider>>(self, result, static t => t.Provider.GetRowHeaderItems());

    /// <summary>The <c>ITableItemProvider::GetColumnHeaderItems</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the array.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetColumnHeaderItems(nint self, nint* result) =>
        UiaThunk.GetElements<UiaPattern<ITableItemProvider>>(self, result, static t => t.Provider.GetColumnHeaderItems());
}
