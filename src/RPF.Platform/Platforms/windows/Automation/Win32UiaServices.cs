// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The Win32 implementation of <see cref="IUiaServices"/>, which calls <c>UIAutomationCore.dll</c> and <c>oleaut32.dll</c>.</summary>
internal sealed unsafe class Win32UiaServices : IUiaServices
{
    /// <summary>The first dimension of an array, which counts from one.</summary>
    private const uint FirstDimension = 1;

    /// <summary>The name of the export that raises the active text position changed event; older versions of Windows do not have it.</summary>
    private const string ActiveTextPositionExport = "UiaRaiseActiveTextPositionChangedEvent";

    /// <summary>The name of the export that raises the text edit text changed event; older versions of Windows do not have it.</summary>
    private const string TextEditTextChangedExport = "UiaRaiseTextEditTextChangedEvent";

    /// <summary>The address of <c>UiaRaiseActiveTextPositionChangedEvent</c>, or zero when the operating system does not export it.</summary>
    private static readonly nint ActiveTextPositionFunction = FindExport(ActiveTextPositionExport);

    /// <summary>The address of <c>UiaRaiseTextEditTextChangedEvent</c>, or zero when the operating system does not export it.</summary>
    private static readonly nint TextEditTextChangedFunction = FindExport(TextEditTextChangedExport);

    /// <inheritdoc/>
    public bool ClientsAreListening => UnsafeNativeMethods.UiaClientsAreListening() != 0;

    /// <summary>Gets the shared instance.</summary>
    internal static Win32UiaServices Instance { get; } = new();

    /// <inheritdoc/>
    public nint ReturnRawElementProvider(nint window, nuint wordParameter, nint longParameter, nint provider) =>
        UnsafeNativeMethods.UiaReturnRawElementProvider(window, wordParameter, longParameter, provider);

    /// <inheritdoc/>
    public int HostProviderFromWindow(nint window, out nint provider)
    {
        nint found = 0;
        var result = UnsafeNativeMethods.UiaHostProviderFromHwnd(window, &found);
        provider = found;
        return result;
    }

    /// <inheritdoc/>
    public int RaiseAutomationEvent(nint provider, int eventId) => UnsafeNativeMethods.UiaRaiseAutomationEvent(provider, eventId);

    /// <inheritdoc/>
    public int RaisePropertyChangedEvent(nint provider, int propertyId, UiaVariant oldValue, UiaVariant newValue) =>
        sizeof(nint) == UiaConstants.X86PointerSize
            ? UnsafeNativeMethods.UiaRaiseAutomationPropertyChangedEventInline(provider, propertyId, UiaVariantInline.Narrow(oldValue), UiaVariantInline.Narrow(newValue))
            : UnsafeNativeMethods.UiaRaiseAutomationPropertyChangedEvent(provider, propertyId, oldValue, newValue);

    /// <inheritdoc/>
    public int RaiseStructureChangedEvent(nint provider, int changeType, ReadOnlySpan<int> runtimeId)
    {
        fixed (int* id = runtimeId)
        {
            return UnsafeNativeMethods.UiaRaiseStructureChangedEvent(provider, changeType, id, runtimeId.Length);
        }
    }

    /// <inheritdoc/>
    public int RaiseAsyncContentLoadedEvent(nint provider, int state, double percentComplete) =>
        UnsafeNativeMethods.UiaRaiseAsyncContentLoadedEvent(provider, state, percentComplete);

    /// <inheritdoc/>
    public int RaiseNotificationEvent(nint provider, int kind, int processing, nint displayString, nint activityId) =>
        UnsafeNativeMethods.UiaRaiseNotificationEvent(provider, kind, processing, displayString, activityId);

    /// <inheritdoc/>
    public int RaiseActiveTextPositionChangedEvent(nint provider, nint range) =>
        ActiveTextPositionFunction == 0
            ? OleConstants.NotImplemented
            : ((delegate* unmanaged[Stdcall]<nint, nint, int>)ActiveTextPositionFunction)(provider, range);

    /// <inheritdoc/>
    public int RaiseTextEditTextChangedEvent(nint provider, int changeType, nint changedData) =>
        TextEditTextChangedFunction == 0
            ? OleConstants.NotImplemented
            : ((delegate* unmanaged[Stdcall]<nint, int, nint, int>)TextEditTextChangedFunction)(provider, changeType, changedData);

    /// <inheritdoc/>
    public int GetReservedMixedValue(out nint value)
    {
        nint found = 0;
        var result = UnsafeNativeMethods.UiaGetReservedMixedAttributeValue(&found);
        value = found;
        return result;
    }

    /// <inheritdoc/>
    public int GetReservedNotSupportedValue(out nint value)
    {
        nint found = 0;
        var result = UnsafeNativeMethods.UiaGetReservedNotSupportedValue(&found);
        value = found;
        return result;
    }

    /// <inheritdoc/>
    public int DisconnectProvider(nint provider) => UnsafeNativeMethods.UiaDisconnectProvider(provider);

    /// <inheritdoc/>
    public nint AllocateString(string text)
    {
        fixed (char* characters = text)
        {
            return UnsafeNativeMethods.SysAllocString(characters);
        }
    }

    /// <inheritdoc/>
    public void FreeString(nint text) => UnsafeNativeMethods.SysFreeString(text);

    /// <inheritdoc/>
    public string? ReadString(nint text) => text == 0 ? null : Marshal.PtrToStringBSTR(text);

    /// <inheritdoc/>
    public nint CreateVector(ushort type, int length) => UnsafeNativeMethods.SafeArrayCreateVector(type, 0, (uint)length);

    /// <inheritdoc/>
    public void* AccessVector(nint array)
    {
        void* data = null;
        return UnsafeNativeMethods.SafeArrayAccessData(array, &data) < 0 ? null : data;
    }

    /// <inheritdoc/>
    public void UnaccessVector(nint array) => _ = UnsafeNativeMethods.SafeArrayUnaccessData(array);

    /// <inheritdoc/>
    public int PutUnknown(nint array, int index, nint unknown) => UnsafeNativeMethods.SafeArrayPutElement(array, &index, (void*)unknown);

    /// <inheritdoc/>
    public int VectorLength(nint array)
    {
        if (array == 0)
        {
            return 0;
        }

        int lower = 0;
        int upper = 0;
        return UnsafeNativeMethods.SafeArrayGetLBound(array, FirstDimension, &lower) < 0 || UnsafeNativeMethods.SafeArrayGetUBound(array, FirstDimension, &upper) < 0
            ? 0
            : upper - lower + 1;
    }

    /// <inheritdoc/>
    public void ClearVariant(UiaVariant* value) => _ = UnsafeNativeMethods.VariantClear(value);

    /// <inheritdoc/>
    public bool TryGetClientOrigin(nint window, out double x, out double y, out double scale)
    {
        NativePoint origin = default;
        if (UnsafeNativeMethods.ClientToScreen(window, &origin) == 0)
        {
            x = 0;
            y = 0;
            scale = 1;
            return false;
        }

        var dpi = UnsafeNativeMethods.GetDpiForWindow(window);
        x = origin.X;
        y = origin.Y;
        scale = dpi == 0 ? 1 : dpi / UiaConstants.UnitsPerInch;
        return true;
    }

    /// <summary>Looks up an export of the UI Automation core by name, because older versions of Windows do not export every function.</summary>
    /// <param name="name">The name of the export.</param>
    /// <returns>The address, or zero.</returns>
    private static nint FindExport(string name) =>
        NativeLibrary.TryLoad("UIAutomationCore.dll", out var library) && NativeLibrary.TryGetExport(library, name, out var address) ? address : 0;
}
