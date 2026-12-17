// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationProvider/System/Windows/Automation/Provider/IItemContainerProvider.cs.

using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IItemContainerProvider"/> over a native <c>IItemContainerProvider</c>.</summary>
/// <remarks>
/// The value is passed as a <c>VARIANT</c> by value: 16 bytes on the stack on 32-bit Windows and the address of a copy on x64 and ARM64.
/// The item to start after must be null or a managed view of a native provider.
/// </remarks>
/// <param name="pattern">The native pattern.</param>
/// <param name="inlineVariant"><see langword="true"/> for the calling convention of 32-bit Windows.</param>
internal sealed unsafe class UiaNativeItemContainer(UiaNativePattern pattern, bool inlineVariant) : IItemContainerProvider
{
    /// <summary>The slot of <c>IItemContainerProvider::FindItemByProperty</c>.</summary>
    private const int FindSlot = 3;

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">The start item is not a view of a native provider, the value has no <c>VARIANT</c> form, or the native provider refused an argument.</exception>
    public IRawElementProviderSimple FindItemByProperty(IRawElementProviderSimple startAfter, int propertyId, object value)
    {
        var start = UiaNativeProvider.PointerOf(startAfter, nameof(startAfter));
        var services = pattern.Services;
        UiaVariant variant = default;
        if (!UiaValueConverter.WriteNative(services, value, &variant))
        {
            throw new ArgumentException("The value cannot be passed to a native item container.", nameof(value));
        }

        nint found;
        try
        {
            found = Find(start, propertyId, &variant);
        }
        finally
        {
            services.ClearVariant(&variant);
        }

        return found == 0 ? null! : UiaNativeProvider.Wrap(services, found);
    }

    /// <summary>Calls <c>IItemContainerProvider::FindItemByProperty</c> with a copy of the value, in the calling convention of the platform.</summary>
    /// <param name="start">The <c>IRawElementProviderSimple</c> pointer of the item to start after, or zero.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <param name="variant">The value, which stays with the caller.</param>
    /// <returns>The <c>IRawElementProviderSimple</c> pointer of the item, whose reference is handed over, or zero.</returns>
    private nint Find(nint start, int propertyId, UiaVariant* variant)
    {
        nint found = 0;
        var function = pattern.Slot(FindSlot);
        int result;
        if (inlineVariant)
        {
            result = ((delegate* unmanaged[Stdcall]<nint, nint, int, UiaVariantInline, nint*, int>)function)(pattern.Pointer, start, propertyId, UiaVariantInline.Narrow(*variant), &found);
        }
        else
        {
            var copy = *variant;
            result = ((delegate* unmanaged[Stdcall]<nint, nint, int, UiaVariant*, nint*, int>)function)(pattern.Pointer, start, propertyId, &copy, &found);
        }

        UiaNativePattern.Check(result);
        return found;
    }
}
