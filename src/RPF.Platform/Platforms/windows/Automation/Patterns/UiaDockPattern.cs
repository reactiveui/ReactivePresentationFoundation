// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/DockProviderWrapper.cs.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IDockProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaDockPattern
{
    /// <summary>The interface id of <c>IDockProvider</c>.</summary>
    internal static readonly Guid Iid = new("159bc72c-4ad3-485e-9637-d7052edf0146");

    /// <summary>The number of methods of <c>IDockProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 2;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IDockProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IDockProvider typed ? new(new UiaPattern<IDockProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IDockProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, int>)&SetDockPosition);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetDockPosition);
        return builder.Table;
    }

    /// <summary>The <c>IDockProvider::SetDockPosition</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="position">The <c>DockPosition</c>.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetDockPosition(nint self, int position) =>
        UiaThunk.Call<UiaPattern<IDockProvider>, int>(self, position, static (t, value) => t.Provider.SetDockPosition((DockPosition)value));

    /// <summary>The <c>IDockProvider::get_DockPosition</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the <c>DockPosition</c>.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetDockPosition(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IDockProvider>, int>(self, result, static t => (int)t.Provider.DockPosition);
}
