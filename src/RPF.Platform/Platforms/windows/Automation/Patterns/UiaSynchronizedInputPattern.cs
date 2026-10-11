// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/SynchronizedInputProviderWrapper.cs.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>ISynchronizedInputProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaSynchronizedInputPattern
{
    /// <summary>The interface id of <c>ISynchronizedInputProvider</c>.</summary>
    internal static readonly Guid Iid = new("29db1a06-02ce-4cf7-9b42-565d4fab20ee");

    /// <summary>The number of methods of <c>ISynchronizedInputProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 2;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="ISynchronizedInputProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is ISynchronizedInputProvider typed ? new(new UiaPattern<ISynchronizedInputProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>ISynchronizedInputProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, int>)&StartListening);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&Cancel);
        return builder.Table;
    }

    /// <summary>The <c>ISynchronizedInputProvider::StartListening</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="inputType">The <c>SynchronizedInputType</c>.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int StartListening(nint self, int inputType) =>
        UiaThunk.Call<UiaPattern<ISynchronizedInputProvider>, int>(self, inputType, static (t, value) => t.Provider.StartListening((SynchronizedInputType)value));

    /// <summary>The <c>ISynchronizedInputProvider::Cancel</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Cancel(nint self) =>
        UiaThunk.Call<UiaPattern<ISynchronizedInputProvider>>(self, static t => t.Provider.Cancel());
}
