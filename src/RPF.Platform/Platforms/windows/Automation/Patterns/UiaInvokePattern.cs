// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/InvokeProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IInvokeProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaInvokePattern
{
    /// <summary>The interface id of <c>IInvokeProvider</c>.</summary>
    internal static readonly Guid Iid = new("54fcb24b-e18e-47a2-b4d3-eccbe77599a2");

    /// <summary>The number of methods of <c>IInvokeProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 1;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IInvokeProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IInvokeProvider typed ? new(new UiaPattern<IInvokeProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IInvokeProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&Invoke);
        return builder.Table;
    }

    /// <summary>The <c>IInvokeProvider::Invoke</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Invoke(nint self) =>
        UiaThunk.Call<UiaPattern<IInvokeProvider>>(self, static t => t.Provider.Invoke());
}
