// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/SelectionProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>ISelectionProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaSelectionPattern
{
    /// <summary>The interface id of <c>ISelectionProvider</c>.</summary>
    internal static readonly Guid Iid = new("fb8b03af-3bdf-48d4-bd36-1a65793be168");

    /// <summary>The number of methods of <c>ISelectionProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 3;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="ISelectionProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is ISelectionProvider typed ? new(new UiaPattern<ISelectionProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>ISelectionProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetSelection);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetCanSelectMultiple);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetIsSelectionRequired);
        return builder.Table;
    }

    /// <summary>The <c>ISelectionProvider::GetSelection</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the array.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetSelection(nint self, nint* result) =>
        UiaThunk.GetElements<UiaPattern<ISelectionProvider>>(self, result, static t => t.Provider.GetSelection());

    /// <summary>The <c>ISelectionProvider::get_CanSelectMultiple</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetCanSelectMultiple(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<ISelectionProvider>>(self, result, static t => t.Provider.CanSelectMultiple);

    /// <summary>The <c>ISelectionProvider::get_IsSelectionRequired</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetIsSelectionRequired(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<ISelectionProvider>>(self, result, static t => t.Provider.IsSelectionRequired);
}
