// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the UI Automation core calls for providers and the OLE automation calls for strings and arrays; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Answers a <c>WM_GETOBJECT</c> request with the provider of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="wordParameter">The first message parameter.</param>
    /// <param name="longParameter">The second message parameter.</param>
    /// <param name="provider">The <c>IRawElementProviderSimple</c> interface pointer, or zero.</param>
    /// <returns>The value to return from the window procedure.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaReturnRawElementProvider")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint UiaReturnRawElementProvider(nint window, nuint wordParameter, nint longParameter, nint provider);

    /// <summary>Gets the provider that UI Automation keeps for a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="provider">Receives the <c>IRawElementProviderSimple</c> interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaHostProviderFromHwnd")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UiaHostProviderFromHwnd(nint window, nint* provider);

    /// <summary>Tells whether a UI Automation client listens for events.</summary>
    /// <returns>Nonzero when a client listens.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaClientsAreListening")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UiaClientsAreListening();

    /// <summary>Raises an automation event.</summary>
    /// <param name="provider">The <c>IRawElementProviderSimple</c> interface pointer.</param>
    /// <param name="eventId">The event identifier.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaRaiseAutomationEvent")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UiaRaiseAutomationEvent(nint provider, int eventId);

    /// <summary>Raises a property changed event.</summary>
    /// <param name="provider">The <c>IRawElementProviderSimple</c> interface pointer.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The new value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaRaiseAutomationPropertyChangedEvent")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UiaRaiseAutomationPropertyChangedEvent(nint provider, int propertyId, UiaVariant oldValue, UiaVariant newValue);

    /// <summary>Raises a property changed event on 32-bit Windows, where each <c>VARIANT</c> that is passed by value is 16 bytes on the stack.</summary>
    /// <param name="provider">The <c>IRawElementProviderSimple</c> interface pointer.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The new value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaRaiseAutomationPropertyChangedEvent")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UiaRaiseAutomationPropertyChangedEventInline(nint provider, int propertyId, UiaVariantInline oldValue, UiaVariantInline newValue);

    /// <summary>Raises a structure changed event.</summary>
    /// <param name="provider">The <c>IRawElementProviderSimple</c> interface pointer.</param>
    /// <param name="changeType">The <c>StructureChangeType</c>.</param>
    /// <param name="runtimeId">The runtime identifier of the changed element.</param>
    /// <param name="runtimeIdLength">The number of values of the runtime identifier.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaRaiseStructureChangedEvent")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UiaRaiseStructureChangedEvent(nint provider, int changeType, int* runtimeId, int runtimeIdLength);

    /// <summary>Raises the event for content that finished loading.</summary>
    /// <param name="provider">The <c>IRawElementProviderSimple</c> interface pointer.</param>
    /// <param name="state">The <c>AsyncContentLoadedState</c>.</param>
    /// <param name="percentComplete">The percentage of content that has loaded.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaRaiseAsyncContentLoadedEvent")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UiaRaiseAsyncContentLoadedEvent(nint provider, int state, double percentComplete);

    /// <summary>Raises a notification event.</summary>
    /// <param name="provider">The <c>IRawElementProviderSimple</c> interface pointer.</param>
    /// <param name="kind">The <c>NotificationKind</c>.</param>
    /// <param name="processing">The <c>NotificationProcessing</c>.</param>
    /// <param name="displayString">The text, a <c>BSTR</c>.</param>
    /// <param name="activityId">The activity identifier, a <c>BSTR</c>.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaRaiseNotificationEvent")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UiaRaiseNotificationEvent(nint provider, int kind, int processing, nint displayString, nint activityId);

    /// <summary>Tells UI Automation that a provider is no longer available.</summary>
    /// <param name="provider">The <c>IRawElementProviderSimple</c> interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaDisconnectProvider")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UiaDisconnectProvider(nint provider);

    /// <summary>Gets the value that a text range reports for an attribute whose value differs within the range.</summary>
    /// <param name="value">Receives the <c>IUnknown</c> pointer of the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaGetReservedMixedAttributeValue")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UiaGetReservedMixedAttributeValue(nint* value);

    /// <summary>Gets the value that a text range reports for an attribute that it does not support.</summary>
    /// <param name="value">Receives the <c>IUnknown</c> pointer of the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("UIAutomationCore.dll", EntryPoint = "UiaGetReservedNotSupportedValue")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UiaGetReservedNotSupportedValue(nint* value);

    /// <summary>Allocates a <c>BSTR</c> with a copy of a string.</summary>
    /// <param name="text">The characters, ending with a null character.</param>
    /// <returns>The <c>BSTR</c>, or zero.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SysAllocString")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SysAllocString(char* text);

    /// <summary>Frees a <c>BSTR</c>.</summary>
    /// <param name="text">The <c>BSTR</c>.</param>
    [LibraryImport("oleaut32.dll", EntryPoint = "SysFreeString")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial void SysFreeString(nint text);

    /// <summary>Creates a one-dimensional <c>SAFEARRAY</c>.</summary>
    /// <param name="type">The <c>VT_</c> type of the elements.</param>
    /// <param name="lowerBound">The index of the first element.</param>
    /// <param name="length">The number of elements.</param>
    /// <returns>The array, or zero.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayCreateVector")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SafeArrayCreateVector(ushort type, int lowerBound, uint length);

    /// <summary>Locks an array and gets a pointer to its data.</summary>
    /// <param name="array">The array.</param>
    /// <param name="data">Receives the pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayAccessData")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SafeArrayAccessData(nint array, void** data);

    /// <summary>Unlocks an array.</summary>
    /// <param name="array">The array.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayUnaccessData")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SafeArrayUnaccessData(nint array);

    /// <summary>Stores an element in an array; interface pointers are copied with a new reference.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index of the element.</param>
    /// <param name="value">The element, or for interface pointers the pointer itself.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayPutElement")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SafeArrayPutElement(nint array, int* index, void* value);

    /// <summary>Gets the upper bound of a dimension of an array.</summary>
    /// <param name="array">The array.</param>
    /// <param name="dimension">The dimension, counted from one.</param>
    /// <param name="bound">Receives the bound.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayGetUBound")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SafeArrayGetUBound(nint array, uint dimension, int* bound);

    /// <summary>Gets the lower bound of a dimension of an array.</summary>
    /// <param name="array">The array.</param>
    /// <param name="dimension">The dimension, counted from one.</param>
    /// <param name="bound">Receives the bound.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayGetLBound")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SafeArrayGetLBound(nint array, uint dimension, int* bound);

    /// <summary>Frees what a variant holds and makes it empty.</summary>
    /// <param name="value">The variant.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "VariantClear")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int VariantClear(UiaVariant* value);
}
