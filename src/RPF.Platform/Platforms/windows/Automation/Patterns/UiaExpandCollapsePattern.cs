// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/ExpandCollapseProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IExpandCollapseProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaExpandCollapsePattern
{
    /// <summary>The interface id of <c>IExpandCollapseProvider</c>.</summary>
    internal static readonly Guid Iid = new("d847d3a5-cab0-4a98-8c32-ecb45c59ad24");

    /// <summary>The number of methods of <c>IExpandCollapseProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 3;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IExpandCollapseProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IExpandCollapseProvider typed ? new(new UiaPattern<IExpandCollapseProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IExpandCollapseProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&Expand);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&Collapse);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetExpandCollapseState);
        return builder.Table;
    }

    /// <summary>The <c>IExpandCollapseProvider::Expand</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Expand(nint self) =>
        UiaThunk.Call<UiaPattern<IExpandCollapseProvider>>(self, static t => t.Provider.Expand());

    /// <summary>The <c>IExpandCollapseProvider::Collapse</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Collapse(nint self) =>
        UiaThunk.Call<UiaPattern<IExpandCollapseProvider>>(self, static t => t.Provider.Collapse());

    /// <summary>The <c>IExpandCollapseProvider::get_ExpandCollapseState</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetExpandCollapseState(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IExpandCollapseProvider>, int>(self, result, static t => (int)t.Provider.ExpandCollapseState);
}
