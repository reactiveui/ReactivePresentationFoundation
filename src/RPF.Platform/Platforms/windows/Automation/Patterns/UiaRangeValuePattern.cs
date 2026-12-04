// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/RangeValueProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IRangeValueProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaRangeValuePattern
{
    /// <summary>The interface id of <c>IRangeValueProvider</c>.</summary>
    internal static readonly Guid Iid = new("36dc7aef-33e6-4691-afe1-2be7274b3d33");

    /// <summary>The number of methods of <c>IRangeValueProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 7;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IRangeValueProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IRangeValueProvider typed ? new(new UiaPattern<IRangeValueProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IRangeValueProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double, int>)&SetValue);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&GetValue);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetIsReadOnly);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&GetMaximum);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&GetMinimum);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&GetLargeChange);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&GetSmallChange);
        return builder.Table;
    }

    /// <summary>The <c>IRangeValueProvider::SetValue</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="value">The value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetValue(nint self, double value) =>
        UiaThunk.Call<UiaPattern<IRangeValueProvider>, double>(self, value, static (t, v) => t.Provider.SetValue(v));

    /// <summary>The <c>IRangeValueProvider::get_Value</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetValue(nint self, double* result) =>
        UiaThunk.Get<UiaPattern<IRangeValueProvider>, double>(self, result, static t => t.Provider.Value);

    /// <summary>The <c>IRangeValueProvider::get_IsReadOnly</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetIsReadOnly(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<IRangeValueProvider>>(self, result, static t => t.Provider.IsReadOnly);

    /// <summary>The <c>IRangeValueProvider::get_Maximum</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetMaximum(nint self, double* result) =>
        UiaThunk.Get<UiaPattern<IRangeValueProvider>, double>(self, result, static t => t.Provider.Maximum);

    /// <summary>The <c>IRangeValueProvider::get_Minimum</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetMinimum(nint self, double* result) =>
        UiaThunk.Get<UiaPattern<IRangeValueProvider>, double>(self, result, static t => t.Provider.Minimum);

    /// <summary>The <c>IRangeValueProvider::get_LargeChange</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetLargeChange(nint self, double* result) =>
        UiaThunk.Get<UiaPattern<IRangeValueProvider>, double>(self, result, static t => t.Provider.LargeChange);

    /// <summary>The <c>IRangeValueProvider::get_SmallChange</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetSmallChange(nint self, double* result) =>
        UiaThunk.Get<UiaPattern<IRangeValueProvider>, double>(self, result, static t => t.Provider.SmallChange);
}
