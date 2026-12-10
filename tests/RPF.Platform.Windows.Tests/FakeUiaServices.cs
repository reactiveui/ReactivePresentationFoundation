// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>A replaced UI Automation core: it records the calls that the bridge makes, keeps strings and arrays in native memory and counts what is still allocated.</summary>
internal sealed unsafe class FakeUiaServices : IUiaServices
{
    /// <summary>The size of the header of a fake array: the element type, the length and padding.</summary>
    private const int ArrayHeader = 16;

    /// <summary>The offset of the length in the header of a fake array.</summary>
    private const int LengthOffset = 4;

    /// <summary>The size of a 32-bit integer element.</summary>
    private const int IntSize = 4;

    /// <summary>The size of a double or a pointer element.</summary>
    private const int WideSize = 8;

    /// <summary>The reserved object that stands for a mixed attribute value.</summary>
    private readonly UiaComObject _mixed = FakeReservedValue.Create();

    /// <summary>The reserved object that stands for an attribute that is not supported.</summary>
    private readonly UiaComObject _unsupported = FakeReservedValue.Create();

    /// <summary>The live strings, by address.</summary>
    private readonly HashSet<nint> _strings = [];

    /// <summary>The live arrays, by address.</summary>
    private readonly HashSet<nint> _arrays = [];

    /// <inheritdoc/>
    public bool ClientsAreListening => Listening;

    /// <summary>Gets the calls that raised events, as readable text.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the changed text of the text edit text changed events; null when the event carried none.</summary>
    internal List<string[]?> TextEditData { get; } = [];

    /// <summary>Gets the interface pointers that the bridge passed to the core, in order.</summary>
    internal List<nint> Providers { get; } = [];

    /// <summary>Gets the values of the property changed events: the property, the old value and the new value.</summary>
    internal List<(int Property, object? Old, object? New)> Properties { get; } = [];

    /// <summary>Gets the runtime identifiers of the structure changed events.</summary>
    internal List<int[]> RuntimeIds { get; } = [];

    /// <summary>Gets the window requests that the bridge answered: the window, the two parameters and the interface pointer, to which a reference was added.</summary>
    internal List<(nint Window, nuint Word, nint Long, nint Provider)> Answers { get; } = [];

    /// <summary>Gets the text ranges of the active text position events, to which a reference was added.</summary>
    internal List<nint> ActiveRanges { get; } = [];

    /// <summary>Gets the interface pointer that stands for a mixed attribute value; each read adds a reference.</summary>
    internal nint MixedValue => _mixed.Acquire(OleConstants.IUnknown);

    /// <summary>Gets the interface pointer that stands for an attribute that is not supported; each read adds a reference.</summary>
    internal nint UnsupportedValue => _unsupported.Acquire(OleConstants.IUnknown);

    /// <summary>Gets or sets a value indicating whether a client listens.</summary>
    internal bool Listening { get; set; } = true;

    /// <summary>Gets or sets the interface pointer of the provider that the core keeps for every window, or zero for none.</summary>
    internal nint Host { get; set; }

    /// <summary>Gets or sets the screen position of the left edge of every client area.</summary>
    internal double OriginX { get; set; }

    /// <summary>Gets or sets the screen position of the top edge of every client area.</summary>
    internal double OriginY { get; set; }

    /// <summary>Gets or sets the pixels per device-independent unit.</summary>
    internal double Scale { get; set; } = 1;

    /// <summary>Gets the number of strings that were allocated and not freed.</summary>
    internal int LiveStrings => _strings.Count;

    /// <summary>Gets the number of arrays that were created and not freed.</summary>
    internal int LiveArrays => _arrays.Count;

    /// <inheritdoc/>
    public nint ReturnRawElementProvider(nint window, nuint wordParameter, nint longParameter, nint provider)
    {
        if (provider != 0)
        {
            _ = ComClient.AddRef(provider);
        }

        Answers.Add((window, wordParameter, longParameter, provider));
        return window + 1;
    }

    /// <inheritdoc/>
    public int HostProviderFromWindow(nint window, out nint provider)
    {
        provider = Host;
        if (Host != 0)
        {
            _ = ComClient.AddRef(Host);
        }

        return Host == 0 ? OleConstants.InvalidArgument : OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int RaiseAutomationEvent(nint provider, int eventId)
    {
        Providers.Add(provider);
        Calls.Add($"event {eventId}");
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int RaisePropertyChangedEvent(nint provider, int propertyId, UiaVariant oldValue, UiaVariant newValue)
    {
        Providers.Add(provider);
        Properties.Add((propertyId, UiaValueConverter.Read(this, oldValue), UiaValueConverter.Read(this, newValue)));
        Calls.Add($"property {propertyId}");
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int RaiseStructureChangedEvent(nint provider, int changeType, ReadOnlySpan<int> runtimeId)
    {
        Providers.Add(provider);
        RuntimeIds.Add(runtimeId.ToArray());
        Calls.Add($"structure {changeType}");
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int RaiseAsyncContentLoadedEvent(nint provider, int state, double percentComplete)
    {
        Providers.Add(provider);
        Calls.Add($"loaded {state} {percentComplete}");
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int RaiseNotificationEvent(nint provider, int kind, int processing, nint displayString, nint activityId)
    {
        Providers.Add(provider);
        Calls.Add($"notification {kind} {processing} {ReadString(displayString)} {ReadString(activityId)}");
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int RaiseActiveTextPositionChangedEvent(nint provider, nint range)
    {
        Providers.Add(provider);
        if (range != 0)
        {
            _ = ComClient.AddRef(range);
        }

        ActiveRanges.Add(range);
        Calls.Add("active text position");
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int RaiseTextEditTextChangedEvent(nint provider, int changeType, nint changedData)
    {
        Providers.Add(provider);
        List<string> data = [];
        for (var index = 0; index < VectorLength(changedData); index++)
        {
            data.Add(ReadString(((nint*)(changedData + ArrayHeader))[index]) ?? string.Empty);
        }

        TextEditData.Add(changedData == 0 ? null : [.. data]);
        Calls.Add($"text edit {changeType}");
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int GetReservedMixedValue(out nint value)
    {
        value = _mixed.Acquire(OleConstants.IUnknown);
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int GetReservedNotSupportedValue(out nint value)
    {
        value = _unsupported.Acquire(OleConstants.IUnknown);
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int DisconnectProvider(nint provider)
    {
        Providers.Add(provider);
        Calls.Add("disconnect");
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public nint AllocateString(string text)
    {
        var text2 = Marshal.StringToBSTR(text);
        _ = _strings.Add(text2);
        return text2;
    }

    /// <inheritdoc/>
    public void FreeString(nint text)
    {
        if (!_strings.Remove(text))
        {
            return;
        }

        Marshal.FreeBSTR(text);
    }

    /// <inheritdoc/>
    public string? ReadString(nint text) => text == 0 ? null : Marshal.PtrToStringBSTR(text);

    /// <inheritdoc/>
    public nint CreateVector(ushort type, int length)
    {
        var size = type == UiaConstants.VtInt ? IntSize : WideSize;
        var array = (nint)NativeMemory.AllocZeroed((nuint)(ArrayHeader + (size * length)));
        *(ushort*)array = type;
        *(int*)(array + LengthOffset) = length;
        _ = _arrays.Add(array);
        return array;
    }

    /// <inheritdoc/>
    public void* AccessVector(nint array) => (void*)(array + ArrayHeader);

    /// <inheritdoc/>
    public void UnaccessVector(nint array)
    {
    }

    /// <inheritdoc/>
    public int PutUnknown(nint array, int index, nint unknown)
    {
        _ = ComClient.AddRef(unknown);
        ((nint*)(array + ArrayHeader))[index] = unknown;
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int VectorLength(nint array) => array == 0 ? 0 : *(int*)(array + LengthOffset);

    /// <inheritdoc/>
    public void ClearVariant(UiaVariant* value)
    {
        var type = value->Type;
        var pointer = (nint)value->Value;
        if (type == UiaConstants.VtString)
        {
            FreeString(pointer);
        }
        else if (type == UiaConstants.VtUnknown)
        {
            _ = ComClient.Release(pointer);
        }
        else if ((type & UiaConstants.VtArray) != 0)
        {
            FreeArray(pointer);
        }

        *value = default;
    }

    /// <inheritdoc/>
    public bool TryGetClientOrigin(nint window, out double x, out double y, out double scale)
    {
        x = OriginX;
        y = OriginY;
        scale = Scale;
        return true;
    }

    /// <summary>Frees an array that a bridge call returned, and releases the interface pointers it holds.</summary>
    /// <param name="array">The array.</param>
    internal void FreeArray(nint array)
    {
        if (!_arrays.Remove(array))
        {
            return;
        }

        if (*(ushort*)array == UiaConstants.VtUnknown)
        {
            var length = *(int*)(array + LengthOffset);
            for (var index = 0; index < length; index++)
            {
                _ = ComClient.Release(((nint*)(array + ArrayHeader))[index]);
            }
        }
        else if (*(ushort*)array == UiaConstants.VtString)
        {
            var length = *(int*)(array + LengthOffset);
            for (var index = 0; index < length; index++)
            {
                FreeString(((nint*)(array + ArrayHeader))[index]);
            }
        }

        NativeMemory.Free((void*)array);
    }

    /// <summary>Reads the interface pointers of an array.</summary>
    /// <param name="array">The array.</param>
    /// <returns>The pointers.</returns>
    internal nint[] ReadPointers(nint array)
    {
        var length = VectorLength(array);
        var result = new nint[length];
        for (var index = 0; index < length; index++)
        {
            result[index] = ((nint*)(array + ArrayHeader))[index];
        }

        return result;
    }
}
