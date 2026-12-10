// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The services of the operating system that the UI Automation bridge uses: the UI Automation core, strings, arrays and window geometry.</summary>
internal unsafe interface IUiaServices
{
    /// <summary>Gets a value indicating whether a UI Automation client listens for events.</summary>
    bool ClientsAreListening { get; }

    /// <summary>Answers a <c>WM_GETOBJECT</c> request.</summary>
    /// <param name="window">The window.</param>
    /// <param name="wordParameter">The first message parameter.</param>
    /// <param name="longParameter">The second message parameter.</param>
    /// <param name="provider">The <c>IRawElementProviderSimple</c> interface pointer, or zero to disconnect.</param>
    /// <returns>The value to return from the window procedure.</returns>
    nint ReturnRawElementProvider(nint window, nuint wordParameter, nint longParameter, nint provider);

    /// <summary>Gets the provider that UI Automation keeps for a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="provider">Receives the interface pointer, which the caller releases.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int HostProviderFromWindow(nint window, out nint provider);

    /// <summary>Raises an automation event.</summary>
    /// <param name="provider">The interface pointer of the provider.</param>
    /// <param name="eventId">The event identifier.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int RaiseAutomationEvent(nint provider, int eventId);

    /// <summary>Raises a property changed event.</summary>
    /// <param name="provider">The interface pointer of the provider.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The new value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int RaisePropertyChangedEvent(nint provider, int propertyId, UiaVariant oldValue, UiaVariant newValue);

    /// <summary>Raises a structure changed event.</summary>
    /// <param name="provider">The interface pointer of the provider.</param>
    /// <param name="changeType">The kind of change.</param>
    /// <param name="runtimeId">The runtime identifier of the changed element.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int RaiseStructureChangedEvent(nint provider, int changeType, ReadOnlySpan<int> runtimeId);

    /// <summary>Raises the event for content that finished loading.</summary>
    /// <param name="provider">The interface pointer of the provider.</param>
    /// <param name="state">The state of the load.</param>
    /// <param name="percentComplete">The percentage that has loaded.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int RaiseAsyncContentLoadedEvent(nint provider, int state, double percentComplete);

    /// <summary>Raises a notification event.</summary>
    /// <param name="provider">The interface pointer of the provider.</param>
    /// <param name="kind">The kind of notification.</param>
    /// <param name="processing">How the notification is ordered.</param>
    /// <param name="displayString">The text, a <c>BSTR</c>.</param>
    /// <param name="activityId">The activity identifier, a <c>BSTR</c>.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int RaiseNotificationEvent(nint provider, int kind, int processing, nint displayString, nint activityId);

    /// <summary>Raises the event that the active text position of a text control changed.</summary>
    /// <param name="provider">The interface pointer of the provider of the text control.</param>
    /// <param name="range">The <c>ITextRangeProvider</c> pointer of the range where the position changed, or zero for the whole text.</param>
    /// <returns>The <c>HRESULT</c>; <c>E_NOTIMPL</c> when the operating system has no such event.</returns>
    int RaiseActiveTextPositionChangedEvent(nint provider, nint range);

    /// <summary>Raises the event that the text of a text edit control changed.</summary>
    /// <param name="provider">The interface pointer of the provider of the text edit control.</param>
    /// <param name="changeType">The <c>TextEditChangeType</c>.</param>
    /// <param name="changedData">A <c>SAFEARRAY</c> of <c>BSTR</c> with the text that changed, or zero; the caller keeps ownership.</param>
    /// <returns>The <c>HRESULT</c>; <c>E_NOTIMPL</c> when the operating system has no such event.</returns>
    int RaiseTextEditTextChangedEvent(nint provider, int changeType, nint changedData);

    /// <summary>Gets the value that a text range reports for an attribute whose value differs within the range.</summary>
    /// <param name="value">Receives the <c>IUnknown</c> pointer of the value, which the caller releases.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int GetReservedMixedValue(out nint value);

    /// <summary>Gets the value that a text range reports for an attribute that it does not support.</summary>
    /// <param name="value">Receives the <c>IUnknown</c> pointer of the value, which the caller releases.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int GetReservedNotSupportedValue(out nint value);

    /// <summary>Tells the core that a provider is gone.</summary>
    /// <param name="provider">The interface pointer of the provider.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int DisconnectProvider(nint provider);

    /// <summary>Allocates a <c>BSTR</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The <c>BSTR</c>, which the receiver frees.</returns>
    nint AllocateString(string text);

    /// <summary>Frees a <c>BSTR</c>.</summary>
    /// <param name="text">The <c>BSTR</c>.</param>
    void FreeString(nint text);

    /// <summary>Reads the characters of a <c>BSTR</c>.</summary>
    /// <param name="text">The <c>BSTR</c>.</param>
    /// <returns>The string, or null when the <c>BSTR</c> is null.</returns>
    string? ReadString(nint text);

    /// <summary>Creates a one-dimensional <c>SAFEARRAY</c>.</summary>
    /// <param name="type">The <c>VT_</c> type of the elements.</param>
    /// <param name="length">The number of elements.</param>
    /// <returns>The array, or zero.</returns>
    nint CreateVector(ushort type, int length);

    /// <summary>Locks an array and gets its data.</summary>
    /// <param name="array">The array.</param>
    /// <returns>The pointer to the elements.</returns>
    void* AccessVector(nint array);

    /// <summary>Unlocks an array.</summary>
    /// <param name="array">The array.</param>
    void UnaccessVector(nint array);

    /// <summary>Stores an interface pointer in an array, which adds a reference.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index.</param>
    /// <param name="unknown">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int PutUnknown(nint array, int index, nint unknown);

    /// <summary>Gets the number of elements of an array.</summary>
    /// <param name="array">The array.</param>
    /// <returns>The length, or zero for a null array.</returns>
    int VectorLength(nint array);

    /// <summary>Frees what a variant holds.</summary>
    /// <param name="value">The variant.</param>
    void ClearVariant(UiaVariant* value);

    /// <summary>Gets the position of the client area of a window and the scale of its pixels.</summary>
    /// <param name="window">The window.</param>
    /// <param name="x">Receives the screen position of the left edge.</param>
    /// <param name="y">Receives the screen position of the top edge.</param>
    /// <param name="scale">Receives the number of pixels per device-independent unit.</param>
    /// <returns><see langword="true"/> when the window exists.</returns>
    bool TryGetClientOrigin(nint window, out double x, out double y, out double scale);
}
