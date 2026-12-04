// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/ToggleProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IToggleProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaTogglePattern
{
    /// <summary>The interface id of <c>IToggleProvider</c>.</summary>
    internal static readonly Guid Iid = new("56d00bd0-c4f4-433c-a836-1a52a57e0892");

    /// <summary>The number of methods of <c>IToggleProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 2;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IToggleProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IToggleProvider typed ? new(new UiaPattern<IToggleProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IToggleProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&Toggle);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetToggleState);
        return builder.Table;
    }

    /// <summary>The <c>IToggleProvider::Toggle</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Toggle(nint self) =>
        UiaThunk.Call<UiaPattern<IToggleProvider>>(self, static t => t.Provider.Toggle());

    /// <summary>The <c>IToggleProvider::get_ToggleState</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetToggleState(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IToggleProvider>, int>(self, result, static t => (int)t.Provider.ToggleState);
}
