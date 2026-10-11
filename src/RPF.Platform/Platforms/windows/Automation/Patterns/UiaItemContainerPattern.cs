// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/ItemContainerProviderWrapper.cs.

using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The native <c>IItemContainerProvider</c> over a managed provider, with the calls marshalled to the thread of the provider.</summary>
/// <remarks>
/// <c>FindItemByProperty</c> receives a <c>VARIANT</c> by value. On x64 and ARM64 the caller passes the address of a copy; on 32-bit Windows the 16 bytes of the <c>VARIANT</c>
/// are on the stack, which the table for 32-bit Windows reads. The table for the running platform is chosen when the object is created.
/// </remarks>
internal static unsafe class UiaItemContainerPattern
{
    /// <summary>The interface id of <c>IItemContainerProvider</c>.</summary>
    internal static readonly Guid Iid = new("e747770b-39ce-4382-ab30-d8fb3f336f24");

    /// <summary>The number of methods of <c>IItemContainerProvider</c> after the methods of <c>IUnknown</c>.</summary>
    private const int Methods = 1;

    /// <summary>The function table for platforms that pass a <c>VARIANT</c> by reference.</summary>
    private static readonly nint* ReferenceVtable = BuildVtable(false);

    /// <summary>The function table for 32-bit Windows, which passes the <c>VARIANT</c> on the stack.</summary>
    private static readonly nint* InlineVtable = BuildVtable(true);

    /// <summary>Wraps a managed provider.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IItemContainerProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider) => Create(bridge, provider, sizeof(nint) == UiaConstants.X86PointerSize);

    /// <summary>Wraps a managed provider for a platform.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider, which may not implement the interface.</param>
    /// <param name="inlineVariant"><see langword="true"/> for the calling convention of 32-bit Windows.</param>
    /// <returns>The native object, or null when the provider does not implement <see cref="IItemContainerProvider"/>.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, object? provider, bool inlineVariant) =>
        provider is IItemContainerProvider typed ? new(new UiaPattern<IItemContainerProvider>(bridge, typed), Iid, inlineVariant ? InlineVtable : ReferenceVtable) : null;

    /// <summary>Builds the function table of <c>IItemContainerProvider</c>.</summary>
    /// <param name="inlineVariant"><see langword="true"/> for the calling convention of 32-bit Windows.</param>
    /// <returns>The table.</returns>
    private static nint* BuildVtable(bool inlineVariant)
    {
        UiaVtableBuilder builder = new(Methods);
        builder.Add(inlineVariant
            ? (nint)(delegate* unmanaged[Stdcall]<nint, nint, int, UiaVariantInline, nint*, int>)&FindItemByPropertyInline
            : (nint)(delegate* unmanaged[Stdcall]<nint, nint, int, UiaVariant*, nint*, int>)&FindItemByProperty);
        return builder.Table;
    }

    /// <summary>The <c>IItemContainerProvider::FindItemByProperty</c> call of platforms that pass the <c>VARIANT</c> by reference.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="startAfter">The <c>IRawElementProviderSimple</c> pointer of the item after which to search, or zero.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <param name="value">The address of the value to look for.</param>
    /// <param name="result">Receives the <c>IRawElementProviderSimple</c> pointer of the item, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int FindItemByProperty(nint self, nint startAfter, int propertyId, UiaVariant* value, nint* result) =>
        value is null ? OleConstants.InvalidPointer : Find(self, startAfter, propertyId, *value, result);

    /// <summary>The <c>IItemContainerProvider::FindItemByProperty</c> call of 32-bit Windows, which receives the <c>VARIANT</c> on the stack.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="startAfter">The <c>IRawElementProviderSimple</c> pointer of the item after which to search, or zero.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <param name="value">The value to look for.</param>
    /// <param name="result">Receives the <c>IRawElementProviderSimple</c> pointer of the item, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int FindItemByPropertyInline(nint self, nint startAfter, int propertyId, UiaVariantInline value, nint* result) =>
        Find(self, startAfter, propertyId, value.Widen(), result);

    /// <summary>Finds an item on the thread of the provider.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="startAfter">The <c>IRawElementProviderSimple</c> pointer of the item after which to search, or zero.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <param name="value">The value to look for.</param>
    /// <param name="result">Receives the <c>IRawElementProviderSimple</c> pointer of the item, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private static int Find(nint self, nint startAfter, int propertyId, UiaVariant value, nint* result) =>
        UiaThunk.GetWith<UiaPattern<IItemContainerProvider>, (nint StartAfter, int PropertyId, UiaVariant Value), nint>(
            self,
            (startAfter, propertyId, value),
            result,
            static (t, query) => t.Bridge.Pointer(
                t.Provider.FindItemByProperty(t.Bridge.ProviderOf(query.StartAfter)!, query.PropertyId, UiaValueConverter.Read(t.Bridge.Services, query.Value)!),
                UiaElementVtables.SimpleIid));
}
