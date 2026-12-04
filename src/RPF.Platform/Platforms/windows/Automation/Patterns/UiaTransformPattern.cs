// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/TransformProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>ITransformProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaTransformPattern
{
    /// <summary>The interface id of <c>ITransformProvider</c>.</summary>
    internal static readonly Guid Iid = new("6829ddc4-4f91-4ffa-b86f-bd3e2987cb4c");

    /// <summary>The number of methods of <c>ITransformProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 6;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="ITransformProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is ITransformProvider typed ? new(new UiaPattern<ITransformProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>ITransformProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double, double, int>)&Move);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double, double, int>)&Resize);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double, int>)&Rotate);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetCanMove);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetCanResize);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetCanRotate);
        return builder.Table;
    }

    /// <summary>The <c>ITransformProvider::Move</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="x">The x value.</param>
    /// <param name="y">The y value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Move(nint self, double x, double y) =>
        UiaThunk.Call<UiaPattern<ITransformProvider>, (double X, double Y)>(self, (x, y), static (t, v) => t.Provider.Move(v.X, v.Y));

    /// <summary>The <c>ITransformProvider::Resize</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="width">The width value.</param>
    /// <param name="height">The height value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Resize(nint self, double width, double height) =>
        UiaThunk.Call<UiaPattern<ITransformProvider>, (double Width, double Height)>(self, (width, height), static (t, v) => t.Provider.Resize(v.Width, v.Height));

    /// <summary>The <c>ITransformProvider::Rotate</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="value">The value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Rotate(nint self, double value) =>
        UiaThunk.Call<UiaPattern<ITransformProvider>, double>(self, value, static (t, v) => t.Provider.Rotate(v));

    /// <summary>The <c>ITransformProvider::get_CanMove</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetCanMove(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<ITransformProvider>>(self, result, static t => t.Provider.CanMove);

    /// <summary>The <c>ITransformProvider::get_CanResize</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetCanResize(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<ITransformProvider>>(self, result, static t => t.Provider.CanResize);

    /// <summary>The <c>ITransformProvider::get_CanRotate</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetCanRotate(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<ITransformProvider>>(self, result, static t => t.Provider.CanRotate);
}
