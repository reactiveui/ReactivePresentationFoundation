// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/ValueProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IValueProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaValuePattern
{
    /// <summary>The interface id of <c>IValueProvider</c>.</summary>
    internal static readonly Guid Iid = new("c7935180-6fb3-4201-b174-7df73adbf64a");

    /// <summary>The number of methods of <c>IValueProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 3;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IValueProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IValueProvider typed ? new(new UiaPattern<IValueProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IValueProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, char*, int>)&SetValue);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetValue);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetIsReadOnly);
        return builder.Table;
    }

    /// <summary>The <c>IValueProvider::SetValue</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="value">The text.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetValue(nint self, char* value) =>
        UiaThunk.Call<UiaPattern<IValueProvider>, string>(self, UiaThunk.ReadString(value), static (t, v) => t.Provider.SetValue(v));

    /// <summary>The <c>IValueProvider::get_Value</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the string.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetValue(nint self, nint* result) =>
        UiaThunk.GetString<UiaPattern<IValueProvider>>(self, result, static t => t.Provider.Value);

    /// <summary>The <c>IValueProvider::get_IsReadOnly</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetIsReadOnly(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<IValueProvider>>(self, result, static t => t.Provider.IsReadOnly);
}
