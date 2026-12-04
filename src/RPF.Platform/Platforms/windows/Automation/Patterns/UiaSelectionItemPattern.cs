// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/SelectionItemProviderWrapper.cs.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>The native <c>ISelectionItemProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
internal static unsafe class UiaSelectionItemPattern
{
    /// <summary>The interface id of <c>ISelectionItemProvider</c>.</summary>
    internal static readonly Guid Iid = new("2acad808-b2d4-452d-a407-91ff1ad167b2");

    /// <summary>The number of methods of <c>ISelectionItemProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 5;

    /// <summary>The function table shared by every object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="ISelectionItemProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) =>
        provider is ISelectionItemProvider typed ? new(new UiaPattern<ISelectionItemProvider>(bridge, typed), Iid, Vtable) : null;

    /// <summary>Builds the function table of <c>ISelectionItemProvider</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&Select);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&AddToSelection);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&RemoveFromSelection);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetIsSelected);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetSelectionContainer);
        return builder.Table;
    }

    /// <summary>The <c>ISelectionItemProvider::Select</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Select(nint self) =>
        UiaThunk.Call<UiaPattern<ISelectionItemProvider>>(self, static t => t.Provider.Select());

    /// <summary>The <c>ISelectionItemProvider::AddToSelection</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int AddToSelection(nint self) =>
        UiaThunk.Call<UiaPattern<ISelectionItemProvider>>(self, static t => t.Provider.AddToSelection());

    /// <summary>The <c>ISelectionItemProvider::RemoveFromSelection</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int RemoveFromSelection(nint self) =>
        UiaThunk.Call<UiaPattern<ISelectionItemProvider>>(self, static t => t.Provider.RemoveFromSelection());

    /// <summary>The <c>ISelectionItemProvider::get_IsSelected</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetIsSelected(nint self, int* result) =>
        UiaThunk.GetBool<UiaPattern<ISelectionItemProvider>>(self, result, static t => t.Provider.IsSelected);

    /// <summary>The <c>ISelectionItemProvider::get_SelectionContainer</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetSelectionContainer(nint self, nint* result) =>
        UiaThunk.GetElement<UiaPattern<ISelectionItemProvider>>(self, result, static t => t.Provider.SelectionContainer);
}
