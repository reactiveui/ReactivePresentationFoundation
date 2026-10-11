// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Calls the methods of native UI Automation interfaces through their function tables, as the UI Automation core does.</summary>
/// <remarks>A method index counts from the first method after <c>IUnknown</c>.</remarks>
internal static unsafe class UiaCalls
{
    /// <summary>Calls a method without arguments.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call(nint self, int method) => ((delegate* unmanaged[Stdcall]<nint, int>)Slot(self, method))(self);

    /// <summary>Calls a method with an integer argument.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call(nint self, int method, int argument) => ((delegate* unmanaged[Stdcall]<nint, int, int>)Slot(self, method))(self, argument);

    /// <summary>Calls a method with two integer arguments.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call(nint self, int method, int first, int second) =>
        ((delegate* unmanaged[Stdcall]<nint, int, int, int>)Slot(self, method))(self, first, second);

    /// <summary>Calls a method with a floating point argument.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call(nint self, int method, double argument) => ((delegate* unmanaged[Stdcall]<nint, double, int>)Slot(self, method))(self, argument);

    /// <summary>Calls a method with two floating point arguments.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call(nint self, int method, double first, double second) =>
        ((delegate* unmanaged[Stdcall]<nint, double, double, int>)Slot(self, method))(self, first, second);

    /// <summary>Calls a method with a string argument.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="argument">The text.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int CallText(nint self, int method, string argument)
    {
        fixed (char* text = argument)
        {
            return ((delegate* unmanaged[Stdcall]<nint, char*, int>)Slot(self, method))(self, text);
        }
    }

    /// <summary>Reads an integer property.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Get(nint self, int method, out int value)
    {
        int result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int*, int>)Slot(self, method))(self, &result);
        value = result;
        return hr;
    }

    /// <summary>Reads a floating point property.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Get(nint self, int method, out double value)
    {
        double result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, double*, int>)Slot(self, method))(self, &result);
        value = result;
        return hr;
    }

    /// <summary>Reads a pointer property.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="value">Receives the pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Get(nint self, int method, out nint value)
    {
        nint result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(self, method))(self, &result);
        value = result;
        return hr;
    }

    /// <summary>Reads a rectangle property.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="value">Receives the rectangle.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Get(nint self, int method, out UiaRect value)
    {
        UiaRect result = default;
        var hr = ((delegate* unmanaged[Stdcall]<nint, UiaRect*, int>)Slot(self, method))(self, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls a method that takes an integer and returns a pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="value">Receives the pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetWith(nint self, int method, int argument, out nint value)
    {
        nint result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int, nint*, int>)Slot(self, method))(self, argument, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls a method that takes two integers and returns a pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <param name="value">Receives the pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetWith(nint self, int method, int first, int second, out nint value)
    {
        nint result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int, int, nint*, int>)Slot(self, method))(self, first, second, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls a method that takes two floating point numbers and returns a pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <param name="value">Receives the pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetWith(nint self, int method, double first, double second, out nint value)
    {
        nint result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, double, double, nint*, int>)Slot(self, method))(self, first, second, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls a method that takes an integer and returns an integer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="value">Receives the integer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetWith(nint self, int method, int argument, out int value)
    {
        int result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int, int*, int>)Slot(self, method))(self, argument, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls a method that takes an integer and returns a variant.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="value">Receives the variant.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetWith(nint self, int method, int argument, out UiaVariant value)
    {
        UiaVariant result = default;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int, UiaVariant*, int>)Slot(self, method))(self, argument, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls a method that passes an event and an array.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="eventId">The event identifier.</param>
    /// <param name="array">The array, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int CallWithArray(nint self, int method, int eventId, nint array) =>
        ((delegate* unmanaged[Stdcall]<nint, int, nint, int>)Slot(self, method))(self, eventId, array);

    /// <summary>Reads the integers of an array.</summary>
    /// <param name="services">The fake services that created the array.</param>
    /// <param name="array">The array.</param>
    /// <returns>The integers.</returns>
    internal static int[] ReadInts(FakeUiaServices services, nint array)
    {
        var length = services.VectorLength(array);
        var values = new int[length];
        new ReadOnlySpan<int>(services.AccessVector(array), length).CopyTo(values);
        return values;
    }

    /// <summary>Gets an interface of an object.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="iid">The interface id.</param>
    /// <returns>The interface pointer, which the caller releases, or zero.</returns>
    internal static nint Query(nint self, Guid iid) => ComClient.QueryInterface(self, iid, out var found) < 0 ? 0 : found;

    /// <summary>Reads the function pointer in a slot of an interface.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index, counted after <c>IUnknown</c>.</param>
    /// <returns>The function pointer.</returns>
    internal static nint Slot(nint self, int method) => (*(nint**)self)[ComCallable.UnknownSlots + method];
}
