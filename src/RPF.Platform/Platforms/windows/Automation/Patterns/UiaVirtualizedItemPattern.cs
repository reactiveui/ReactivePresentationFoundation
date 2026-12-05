// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/VirtualizedItemProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IVirtualizedItemProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaVirtualizedItemPattern
{
    /// <summary>The interface id of <c>IVirtualizedItemProvider</c>.</summary>
    internal static readonly Guid Iid = new("cb98b665-2d35-4fac-ad35-f3c60d0c0b8b");

    /// <summary>The number of methods of <c>IVirtualizedItemProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 1;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IVirtualizedItemProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IVirtualizedItemProvider typed ? new(new UiaPattern<IVirtualizedItemProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IVirtualizedItemProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&Realize);
        return builder.Table;
    }

    /// <summary>The <c>IVirtualizedItemProvider::Realize</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Realize(nint self) =>
        UiaThunk.Call<UiaPattern<IVirtualizedItemProvider>>(self, static t => t.Provider.Realize());
}
