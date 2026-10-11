// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>A native pattern interface of a native provider and the calls through its function table, with the failures turned into the exceptions of the managed pattern interfaces.</summary>
internal sealed unsafe class UiaNativePattern : IDisposable
{
    /// <summary>The operating system services.</summary>
    private readonly IUiaServices _services;

    /// <summary>The reference to the native pattern object.</summary>
    private readonly ComReference _reference;

    /// <summary>Initializes a new instance of the <see cref="UiaNativePattern"/> class.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="pointer">The interface pointer; this instance takes its own reference.</param>
    internal UiaNativePattern(IUiaServices services, nint pointer)
        : this(services, pointer, ComReference.Acquire(pointer))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UiaNativePattern"/> class.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="pointer">The interface pointer.</param>
    /// <param name="reference">The owner of the reference that this instance holds.</param>
    private UiaNativePattern(IUiaServices services, nint pointer, ComReference reference)
    {
        _services = services;
        Pointer = pointer;
        _reference = reference;
    }

    /// <summary>Gets a value indicating whether the running platform passes a <c>VARIANT</c> argument by value on the stack, as 32-bit Windows does, instead of by reference to a copy.</summary>
    internal static bool PassesVariantInline => sizeof(nint) == UiaConstants.X86PointerSize;

    /// <summary>Gets the native interface pointer, which stays valid until this instance is disposed.</summary>
    internal nint Pointer { get; }

    /// <summary>Gets the operating system services.</summary>
    internal IUiaServices Services => _services;

    /// <inheritdoc/>
    public void Dispose() => _reference.Dispose();

    /// <summary>Wraps an interface pointer whose reference the caller hands over.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="pointer">The interface pointer, which is not zero; this instance releases the reference.</param>
    /// <returns>The pattern.</returns>
    internal static UiaNativePattern Adopt(IUiaServices services, nint pointer) => new(services, pointer, ComReference.Adopt(pointer));

    /// <summary>Turns a failed <c>HRESULT</c> into the exception that the managed pattern interfaces use for it.</summary>
    /// <param name="hresult">The <c>HRESULT</c>.</param>
    /// <exception cref="ElementNotAvailableException">The element is gone.</exception>
    /// <exception cref="ElementNotEnabledException">The element is disabled.</exception>
    /// <exception cref="NotSupportedException">The operation is not supported.</exception>
    /// <exception cref="ArgumentException">An argument was rejected.</exception>
    /// <exception cref="InvalidOperationException">The operation is not valid now, or another failure; <see cref="Exception.HResult"/> carries its code.</exception>
    internal static void Check(int hresult)
    {
        if (hresult >= 0)
        {
            return;
        }

        throw hresult switch
        {
            UiaConstants.ElementNotAvailable => new ElementNotAvailableException(),
            UiaConstants.ElementNotEnabled => new ElementNotEnabledException(),
            UiaConstants.NotSupported => new NotSupportedException("The native provider does not support the operation."),
            UiaConstants.InvalidOperation => new InvalidOperationException("The native provider rejected the operation."),
            OleConstants.InvalidArgument => new ArgumentException("The native provider rejected an argument."),
            _ => new InvalidOperationException("The native provider failed.") { HResult = hresult },
        };
    }

    /// <summary>Reads the providers of a <c>SAFEARRAY</c> of <c>IUnknown</c> pointers; the array stays with the caller.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="array">The array, which is not zero.</param>
    /// <returns>The providers; an element that is zero stays null.</returns>
    internal static IRawElementProviderSimple[] ReadProviders(IUiaServices services, nint array)
    {
        var providers = new IRawElementProviderSimple[services.VectorLength(array)];
        var data = (nint*)services.AccessVector(array);
        if (data is null)
        {
            return providers;
        }

        for (var index = 0; index < providers.Length; index++)
        {
            if (data[index] != 0)
            {
                _ = ComClient.AddRef(data[index]);
                providers[index] = UiaNativeProvider.Wrap(services, data[index]);
            }
        }

        services.UnaccessVector(array);
        return providers;
    }

    /// <summary>Calls a method without arguments.</summary>
    /// <param name="slot">The slot of the method.</param>
    internal void Call(int slot) => Check(((delegate* unmanaged[Stdcall]<nint, int>)Slot(slot))(Pointer));

    /// <summary>Calls a method that takes a 32-bit integer.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="argument">The argument.</param>
    internal void CallInt(int slot, int argument) => Check(((delegate* unmanaged[Stdcall]<nint, int, int>)Slot(slot))(Pointer, argument));

    /// <summary>Calls a method that takes two 32-bit integers.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    internal void CallInts(int slot, int first, int second) => Check(((delegate* unmanaged[Stdcall]<nint, int, int, int>)Slot(slot))(Pointer, first, second));

    /// <summary>Calls a method that takes two <c>double</c> values.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    internal void CallDoubles(int slot, double first, double second) =>
        Check(((delegate* unmanaged[Stdcall]<nint, double, double, int>)Slot(slot))(Pointer, first, second));

    /// <summary>Calls a method that takes an integer and reads a <c>BOOL</c>.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The value.</returns>
    internal bool GetBoolWith(int slot, int argument) => ReadIntWith(slot, argument) != 0;

    /// <summary>Calls a method that reads a 32-bit integer.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The value.</returns>
    internal int GetInt(int slot)
    {
        var value = 0;
        Check(((delegate* unmanaged[Stdcall]<nint, int*, int>)Slot(slot))(Pointer, &value));
        return value;
    }

    /// <summary>Calls a method that reads a <c>BOOL</c>.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The value.</returns>
    internal bool GetBool(int slot) => GetInt(slot) != 0;

    /// <summary>Calls a method that reads a <c>double</c>.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The value.</returns>
    internal double GetDouble(int slot)
    {
        var value = 0.0;
        Check(((delegate* unmanaged[Stdcall]<nint, double*, int>)Slot(slot))(Pointer, &value));
        return value;
    }

    /// <summary>Calls a method that sets a <c>double</c>.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="value">The value.</param>
    internal void SetDouble(int slot, double value) => Check(((delegate* unmanaged[Stdcall]<nint, double, int>)Slot(slot))(Pointer, value));

    /// <summary>Calls a method that reads a <c>BSTR</c>.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The text; the <c>BSTR</c> is freed.</returns>
    internal string GetString(int slot)
    {
        nint text = 0;
        Check(((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(slot))(Pointer, &text));
        var value = _services.ReadString(text) ?? string.Empty;
        _services.FreeString(text);
        return value;
    }

    /// <summary>Calls a method that takes a string.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="value">The text.</param>
    internal void SetString(int slot, string value)
    {
        fixed (char* text = value)
        {
            Check(((delegate* unmanaged[Stdcall]<nint, char*, int>)Slot(slot))(Pointer, text));
        }
    }

    /// <summary>Calls a method that takes an integer and reads a <c>BSTR</c>.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The text; the <c>BSTR</c> is freed.</returns>
    internal string GetStringWith(int slot, int argument)
    {
        nint text = 0;
        Check(((delegate* unmanaged[Stdcall]<nint, int, nint*, int>)Slot(slot))(Pointer, argument, &text));
        var value = _services.ReadString(text) ?? string.Empty;
        _services.FreeString(text);
        return value;
    }

    /// <summary>Calls a method that takes two integers and reads an interface pointer.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <returns>The interface pointer, which the caller releases, or zero.</returns>
    internal nint GetPointerWith(int slot, int first, int second)
    {
        nint value = 0;
        Check(((delegate* unmanaged[Stdcall]<nint, int, int, nint*, int>)Slot(slot))(Pointer, first, second, &value));
        return value;
    }

    /// <summary>Calls a method that reads a <c>SAFEARRAY</c> of providers.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The providers, or null when the native provider returned no array.</returns>
    internal IRawElementProviderSimple[]? GetProviders(int slot)
    {
        var array = GetPointer(slot);
        if (array == 0)
        {
            return null;
        }

        try
        {
            return ReadProviders(_services, array);
        }
        finally
        {
            Destroy(array, UiaConstants.VtUnknown);
        }
    }

    /// <summary>Calls a method that reads a <c>SAFEARRAY</c> of 32-bit integers.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The integers, or null when the native provider returned no array.</returns>
    internal int[]? GetInts(int slot) => GetNumbers<int>(slot, UiaConstants.VtInt);

    /// <summary>Calls a method that reads a <c>SAFEARRAY</c> of <c>double</c> values.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The numbers, or null when the native provider returned no array.</returns>
    internal double[]? GetDoubles(int slot) => GetNumbers<double>(slot, UiaConstants.VtDouble);

    /// <summary>Destroys an array that the native provider returned, with the elements it holds.</summary>
    /// <param name="array">The array.</param>
    /// <param name="type">The <c>VT_</c> type of its elements.</param>
    internal void Destroy(nint array, ushort type)
    {
        UiaVariant variant = new() { Type = (ushort)(type | UiaConstants.VtArray), Value = array };
        _services.ClearVariant(&variant);
    }

    /// <summary>Reads the function pointer in a slot of the native object.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The function pointer.</returns>
    internal nint Slot(int slot) => (*(nint**)Pointer)[slot];

    /// <summary>Calls a method that reads an interface pointer.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The interface pointer, which the caller releases, or zero.</returns>
    internal nint GetPointer(int slot)
    {
        nint value = 0;
        Check(((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(slot))(Pointer, &value));
        return value;
    }

    /// <summary>Asks the native pattern object for another pattern interface that it implements.</summary>
    /// <param name="iid">The interface id.</param>
    /// <returns>The pattern, or null when the object lacks the interface.</returns>
    internal UiaNativePattern? Query(Guid iid)
    {
        if (ComClient.QueryInterface(Pointer, iid, out var pointer) < 0 || pointer == 0)
        {
            return null;
        }

        UiaNativePattern result = new(_services, pointer);
        _ = ComClient.Release(pointer);
        return result;
    }

    /// <summary>Calls a method that reads a <c>SAFEARRAY</c> of numbers.</summary>
    /// <typeparam name="T">The type of the numbers.</typeparam>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="type">The <c>VT_</c> type of the numbers.</param>
    /// <returns>The numbers, or null when the native provider returned no array.</returns>
    private T[]? GetNumbers<T>(int slot, ushort type)
        where T : unmanaged
    {
        var array = GetPointer(slot);
        if (array == 0)
        {
            return null;
        }

        try
        {
            var values = new T[_services.VectorLength(array)];
            var data = _services.AccessVector(array);
            if (data is not null)
            {
                new ReadOnlySpan<T>(data, values.Length).CopyTo(values);
                _services.UnaccessVector(array);
            }

            return values;
        }
        finally
        {
            Destroy(array, type);
        }
    }

    /// <summary>Calls a method that takes an integer and reads a 32-bit integer.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The value.</returns>
    private int ReadIntWith(int slot, int argument)
    {
        var value = 0;
        Check(((delegate* unmanaged[Stdcall]<nint, int, int*, int>)Slot(slot))(Pointer, argument, &value));
        return value;
    }
}
