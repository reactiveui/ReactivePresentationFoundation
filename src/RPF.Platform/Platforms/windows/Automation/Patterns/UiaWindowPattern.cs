// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/WindowProviderWrapper.cs.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IWindowProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaWindowPattern
{
    /// <summary>The interface id of <c>IWindowProvider</c>.</summary>
    internal static readonly Guid Iid = new("987df77b-db06-4d77-8f8a-86a9c3bb90b9");

    /// <summary>The number of methods of <c>IWindowProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 9;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IWindowProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IWindowProvider typed ? new(new UiaPattern<IWindowProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IWindowProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, int>)&SetVisualState);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&Close);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, int*, int>)&WaitForInputIdle);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetMaximizable);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetMinimizable);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetIsModal);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetVisualState);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetInteractionState);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetIsTopmost);
        return builder.Table;
    }

    /// <summary>The <c>IWindowProvider::SetVisualState</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="state">The state.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetVisualState(nint self, int state) =>
        UiaThunk.Call<UiaPattern<IWindowProvider>, int>(self, state, static (t, v) => t.Provider.SetVisualState((WindowVisualState)v));

    /// <summary>The <c>IWindowProvider::Close</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Close(nint self) =>
        UiaThunk.Call<UiaPattern<IWindowProvider>>(self, static t => t.Provider.Close());

    /// <summary>The <c>IWindowProvider::WaitForInputIdle</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="milliseconds">The time to wait.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int WaitForInputIdle(nint self, int milliseconds, int* result) =>
        UiaThunk.GetBool<UiaPattern<IWindowProvider>, int>(self, milliseconds, result, static (t, v) => t.Provider.WaitForInputIdle(v));

    /// <summary>The <c>IWindowProvider::get_Maximizable</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetMaximizable(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<IWindowProvider>>(self, result, static t => t.Provider.Maximizable);

    /// <summary>The <c>IWindowProvider::get_Minimizable</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetMinimizable(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<IWindowProvider>>(self, result, static t => t.Provider.Minimizable);

    /// <summary>The <c>IWindowProvider::get_IsModal</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetIsModal(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<IWindowProvider>>(self, result, static t => t.Provider.IsModal);

    /// <summary>The <c>IWindowProvider::get_VisualState</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetVisualState(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IWindowProvider>, int>(self, result, static t => (int)t.Provider.VisualState);

    /// <summary>The <c>IWindowProvider::get_InteractionState</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetInteractionState(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IWindowProvider>, int>(self, result, static t => (int)t.Provider.InteractionState);

    /// <summary>The <c>IWindowProvider::get_IsTopmost</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetIsTopmost(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<IWindowProvider>>(self, result, static t => t.Provider.IsTopmost);
}
