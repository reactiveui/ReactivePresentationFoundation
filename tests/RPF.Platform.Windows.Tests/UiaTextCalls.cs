// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Calls the methods of the native text interfaces whose signatures <see cref="UiaCalls"/> does not cover.</summary>
internal static unsafe class UiaTextCalls
{
    /// <summary>Calls a method that takes a pointer and returns a pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="argument">The pointer argument.</param>
    /// <param name="value">Receives the pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetWithPointer(nint self, int method, nint argument, out nint value)
    {
        nint result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)UiaCalls.Slot(self, method))(self, argument, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls a method that takes a pointer and returns an integer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="argument">The pointer argument.</param>
    /// <param name="value">Receives the integer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetFromPointer(nint self, int method, nint argument, out int value)
    {
        int result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, nint, int*, int>)UiaCalls.Slot(self, method))(self, argument, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls a method that takes a point by value and returns a pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="point">The point.</param>
    /// <param name="value">Receives the pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetWithPoint(nint self, int method, UiaPoint point, out nint value)
    {
        nint result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, UiaPoint, nint*, int>)UiaCalls.Slot(self, method))(self, point, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls <c>CompareEndpoints</c>.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="endpoint">The endpoint of the range.</param>
    /// <param name="target">The other range.</param>
    /// <param name="targetEndpoint">The endpoint of the other range.</param>
    /// <param name="value">Receives the comparison.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int CompareEndpoints(nint self, int method, int endpoint, nint target, int targetEndpoint, out int value)
    {
        int result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int, nint, int, int*, int>)UiaCalls.Slot(self, method))(self, endpoint, target, targetEndpoint, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls <c>MoveEndpointByRange</c>.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="endpoint">The endpoint of the range.</param>
    /// <param name="target">The other range.</param>
    /// <param name="targetEndpoint">The endpoint of the other range.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int MoveEndpointByRange(nint self, int method, int endpoint, nint target, int targetEndpoint) =>
        ((delegate* unmanaged[Stdcall]<nint, int, nint, int, int>)UiaCalls.Slot(self, method))(self, endpoint, target, targetEndpoint);

    /// <summary>Calls <c>Move</c>.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="unit">The text unit.</param>
    /// <param name="count">The number of units.</param>
    /// <param name="value">Receives the number of units moved.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Move(nint self, int method, int unit, int count, out int value)
    {
        int result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int, int, int*, int>)UiaCalls.Slot(self, method))(self, unit, count, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls <c>MoveEndpointByUnit</c>.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="unit">The text unit.</param>
    /// <param name="count">The number of units.</param>
    /// <param name="value">Receives the number of units moved.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int MoveEndpointByUnit(nint self, int method, int endpoint, int unit, int count, out int value)
    {
        int result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int, int, int, int*, int>)UiaCalls.Slot(self, method))(self, endpoint, unit, count, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls <c>FindText</c> with a <c>BSTR</c> that the caller owns.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="text">The text.</param>
    /// <param name="backward">Whether to search backward.</param>
    /// <param name="ignoreCase">Whether to ignore the case.</param>
    /// <param name="value">Receives the found range.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int FindText(nint self, int method, string text, bool backward, bool ignoreCase, out nint value)
    {
        var bstr = System.Runtime.InteropServices.Marshal.StringToBSTR(text);
        try
        {
            nint result = 0;
            var hr = ((delegate* unmanaged[Stdcall]<nint, nint, int, int, nint*, int>)UiaCalls.Slot(self, method))(self, bstr, backward ? 1 : 0, ignoreCase ? 1 : 0, &result);
            value = result;
            return hr;
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FreeBSTR(bstr);
        }
    }

    /// <summary>Calls <c>FindAttribute</c> as x64 and ARM64 do, with the address of the <c>VARIANT</c>.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="attribute">The attribute identifier.</param>
    /// <param name="variant">The value to look for.</param>
    /// <param name="backward">Whether to search backward.</param>
    /// <param name="value">Receives the found range.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int FindAttribute(nint self, int method, int attribute, UiaVariant variant, bool backward, out nint value)
    {
        nint result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int, UiaVariant*, int, nint*, int>)UiaCalls.Slot(self, method))(self, attribute, &variant, backward ? 1 : 0, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls <c>FindAttribute</c> as 32-bit Windows does, with the 16 bytes of the <c>VARIANT</c> on the stack.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="attribute">The attribute identifier.</param>
    /// <param name="variant">The value to look for.</param>
    /// <param name="backward">Whether to search backward.</param>
    /// <param name="value">Receives the found range.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int FindAttributeInline(nint self, int method, int attribute, UiaVariantInline variant, bool backward, out nint value)
    {
        nint result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int, UiaVariantInline, int, nint*, int>)UiaCalls.Slot(self, method))(self, attribute, variant, backward ? 1 : 0, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls <c>FindItemByProperty</c> as x64 and ARM64 do, with the address of the <c>VARIANT</c>.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="startAfter">The item after which to search, or zero.</param>
    /// <param name="property">The property identifier.</param>
    /// <param name="variant">The value to look for.</param>
    /// <param name="value">Receives the found item.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int FindItem(nint self, int method, nint startAfter, int property, UiaVariant variant, out nint value)
    {
        nint result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, nint, int, UiaVariant*, nint*, int>)UiaCalls.Slot(self, method))(self, startAfter, property, &variant, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls <c>FindItemByProperty</c> as 32-bit Windows does, with the 16 bytes of the <c>VARIANT</c> on the stack.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="startAfter">The item after which to search, or zero.</param>
    /// <param name="property">The property identifier.</param>
    /// <param name="variant">The value to look for.</param>
    /// <param name="value">Receives the found item.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int FindItemInline(nint self, int method, nint startAfter, int property, UiaVariantInline variant, out nint value)
    {
        nint result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, nint, int, UiaVariantInline, nint*, int>)UiaCalls.Slot(self, method))(self, startAfter, property, variant, &result);
        value = result;
        return hr;
    }

    /// <summary>Calls <c>GetCaretRange</c>.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="method">The method index.</param>
    /// <param name="active">Receives one when there is a caret.</param>
    /// <param name="range">Receives the range.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetCaret(nint self, int method, out int active, out nint range)
    {
        int isActive = 0;
        nint result = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int*, nint*, int>)UiaCalls.Slot(self, method))(self, &isActive, &result);
        active = isActive;
        range = result;
        return hr;
    }

    /// <summary>Reads the doubles of an array.</summary>
    /// <param name="services">The fake services that created the array.</param>
    /// <param name="array">The array.</param>
    /// <returns>The numbers.</returns>
    internal static double[] ReadDoubles(FakeUiaServices services, nint array)
    {
        var length = services.VectorLength(array);
        var values = new double[length];
        new ReadOnlySpan<double>(services.AccessVector(array), length).CopyTo(values);
        return values;
    }
}
