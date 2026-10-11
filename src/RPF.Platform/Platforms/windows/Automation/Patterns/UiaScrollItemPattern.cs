// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/ScrollItemProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IScrollItemProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaScrollItemPattern
{
    /// <summary>The interface id of <c>IScrollItemProvider</c>.</summary>
    internal static readonly Guid Iid = new("2360c714-4bf1-4b26-ba65-9b21316127eb");

    /// <summary>The number of methods of <c>IScrollItemProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 1;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IScrollItemProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IScrollItemProvider typed ? new(new UiaPattern<IScrollItemProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IScrollItemProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&ScrollIntoView);
        return builder.Table;
    }

    /// <summary>The <c>IScrollItemProvider::ScrollIntoView</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ScrollIntoView(nint self) =>
        UiaThunk.Call<UiaPattern<IScrollItemProvider>>(self, static t => t.Provider.ScrollIntoView());
}
