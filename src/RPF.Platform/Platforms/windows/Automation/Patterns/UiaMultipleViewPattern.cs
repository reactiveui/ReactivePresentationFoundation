// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/MultipleViewProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IMultipleViewProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaMultipleViewPattern
{
    /// <summary>The interface id of <c>IMultipleViewProvider</c>.</summary>
    internal static readonly Guid Iid = new("6278cab1-b556-4a1a-b4e0-418acc523201");

    /// <summary>The number of methods of <c>IMultipleViewProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 4;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IMultipleViewProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is IMultipleViewProvider typed ? new(new UiaPattern<IMultipleViewProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>IMultipleViewProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, nint*, int>)&GetViewName);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, int>)&SetCurrentView);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetCurrentView);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetSupportedViews);
        return builder.Table;
    }

    /// <summary>The <c>IMultipleViewProvider::GetViewName</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="viewId">The view identifier.</param>
    /// <param name="result">Receives the <c>BSTR</c>, which the caller frees.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetViewName(nint self, int viewId, nint* result) =>
        UiaThunk.GetWith<UiaPattern<IMultipleViewProvider>, int, nint>(
            self,
            viewId,
            result,
            static (t, id) => t.Provider.GetViewName(id) is { } name ? t.Bridge.Services.AllocateString(name) : 0);

    /// <summary>The <c>IMultipleViewProvider::SetCurrentView</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="viewId">The view identifier.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetCurrentView(nint self, int viewId) =>
        UiaThunk.Call<UiaPattern<IMultipleViewProvider>, int>(self, viewId, static (t, id) => t.Provider.SetCurrentView(id));

    /// <summary>The <c>IMultipleViewProvider::get_CurrentView</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the view identifier.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetCurrentView(nint self, int* result) =>
        UiaThunk.Get<UiaPattern<IMultipleViewProvider>, int>(self, result, static t => t.Provider.CurrentView);

    /// <summary>The <c>IMultipleViewProvider::GetSupportedViews</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the <c>SAFEARRAY</c> of view identifiers, which the caller frees.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetSupportedViews(nint self, nint* result) =>
        UiaThunk.Get<UiaPattern<IMultipleViewProvider>, nint>(self, result, static t => t.Bridge.IntArray(t.Provider.GetSupportedViews()));
}
