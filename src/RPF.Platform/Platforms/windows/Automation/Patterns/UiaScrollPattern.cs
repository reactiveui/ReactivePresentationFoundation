// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/ScrollProviderWrapper.cs.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IScrollProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaScrollPattern
{
    /// <summary>The interface id of <c>IScrollProvider</c>.</summary>
    internal static readonly Guid Iid = new("b38b8077-1fc3-42a5-8cae-d40c2215055a");

    /// <summary>The number of methods of <c>IScrollProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 8;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IScrollProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IScrollProvider typed ? new(new UiaPattern<IScrollProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IScrollProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, int, int>)&Scroll);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double, double, int>)&SetScrollPercent);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&GetHorizontalScrollPercent);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&GetVerticalScrollPercent);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&GetHorizontalViewSize);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&GetVerticalViewSize);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetHorizontallyScrollable);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetVerticallyScrollable);
        return builder.Table;
    }

    /// <summary>The <c>IScrollProvider::Scroll</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="horizontal">The horizontal scroll amount.</param>
    /// <param name="vertical">The vertical scroll amount.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Scroll(nint self, int horizontal, int vertical) =>
        UiaThunk.Call<UiaPattern<IScrollProvider>, (int Horizontal, int Vertical)>(
            self,
            (horizontal, vertical),
            static (t, v) => t.Provider.Scroll((ScrollAmount)v.Horizontal, (ScrollAmount)v.Vertical));

    /// <summary>The <c>IScrollProvider::SetScrollPercent</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="horizontal">The horizontal value.</param>
    /// <param name="vertical">The vertical value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetScrollPercent(nint self, double horizontal, double vertical) =>
        UiaThunk.Call<UiaPattern<IScrollProvider>, (double Horizontal, double Vertical)>(self, (horizontal, vertical), static (t, v) => t.Provider.SetScrollPercent(v.Horizontal, v.Vertical));

    /// <summary>The <c>IScrollProvider::get_HorizontalScrollPercent</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetHorizontalScrollPercent(nint self, double* result) =>
        UiaThunk.Get<UiaPattern<IScrollProvider>, double>(self, result, static t => t.Provider.HorizontalScrollPercent);

    /// <summary>The <c>IScrollProvider::get_VerticalScrollPercent</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetVerticalScrollPercent(nint self, double* result) =>
        UiaThunk.Get<UiaPattern<IScrollProvider>, double>(self, result, static t => t.Provider.VerticalScrollPercent);

    /// <summary>The <c>IScrollProvider::get_HorizontalViewSize</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetHorizontalViewSize(nint self, double* result) =>
        UiaThunk.Get<UiaPattern<IScrollProvider>, double>(self, result, static t => t.Provider.HorizontalViewSize);

    /// <summary>The <c>IScrollProvider::get_VerticalViewSize</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetVerticalViewSize(nint self, double* result) =>
        UiaThunk.Get<UiaPattern<IScrollProvider>, double>(self, result, static t => t.Provider.VerticalViewSize);

    /// <summary>The <c>IScrollProvider::get_HorizontallyScrollable</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetHorizontallyScrollable(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<IScrollProvider>>(self, result, static t => t.Provider.HorizontallyScrollable);

    /// <summary>The <c>IScrollProvider::get_VerticallyScrollable</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetVerticallyScrollable(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<IScrollProvider>>(self, result, static t => t.Provider.VerticallyScrollable);
}
