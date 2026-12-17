// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Converts the values of automation properties between managed objects and <c>VARIANT</c>s, with the types that UI Automation expects.</summary>
/// <remarks>Numbers, strings, flags, arrays of numbers and providers.</remarks>
internal static unsafe class UiaValueConverter
{
    /// <summary>Writes a managed value into a variant; the caller clears the variant with <see cref="IUiaServices.ClearVariant"/>.</summary>
    /// <param name="bridge">The bridge, which supplies the services and the native objects of providers.</param>
    /// <param name="value">The value; null and values of unknown types give an empty variant.</param>
    /// <param name="variant">Receives the variant.</param>
    internal static void Write(UiaBridge bridge, object? value, UiaVariant* variant)
    {
        *variant = default;
        if (!WriteScalar(bridge.Services, value, variant) && !WriteArray(bridge.Services, value, variant) && value is IRawElementProviderSimple provider)
        {
            var pointer = bridge.Pointer(provider, UiaElementVtables.SimpleIid);
            _ = Set(variant, pointer == 0 ? UiaConstants.VtEmpty : UiaConstants.VtUnknown, pointer);
        }
    }

    /// <summary>Writes the value of a text attribute into a variant; the caller clears the variant with <see cref="IUiaServices.ClearVariant"/>.</summary>
    /// <remarks>The mixed value of a range and the not supported value are the reserved objects of UI Automation, which stand for them in a <c>VT_UNKNOWN</c> variant.</remarks>
    /// <param name="bridge">The bridge, which supplies the services and the native objects of providers.</param>
    /// <param name="value">The value, which may be <see cref="TextPatternIdentifiers.MixedAttributeValue"/> or <see cref="AutomationElementIdentifiers.NotSupported"/>.</param>
    /// <param name="variant">Receives the variant.</param>
    internal static void WriteAttribute(UiaBridge bridge, object? value, UiaVariant* variant)
    {
        *variant = default;
        if (ReferenceEquals(value, TextPatternIdentifiers.MixedAttributeValue))
        {
            WriteReserved(variant, bridge.Services.GetReservedMixedValue(out var mixed), mixed);
        }
        else if (ReferenceEquals(value, AutomationElementIdentifiers.NotSupported))
        {
            WriteReserved(variant, bridge.Services.GetReservedNotSupportedValue(out var unsupported), unsupported);
        }
        else
        {
            Write(bridge, value, variant);
        }
    }

    /// <summary>Writes a managed value that is passed to a native provider into a variant; the caller clears the variant with <see cref="IUiaServices.ClearVariant"/>.</summary>
    /// <remarks>
    /// Null gives an empty variant, <see cref="TextPatternIdentifiers.MixedAttributeValue"/> and <see cref="AutomationElementIdentifiers.NotSupported"/> give the reserved
    /// objects of UI Automation, and the managed views of native providers and native text ranges give their interface pointers.
    /// </remarks>
    /// <param name="services">The operating system services.</param>
    /// <param name="value">The value.</param>
    /// <param name="variant">Receives the variant.</param>
    /// <returns><see langword="false"/> when the value has no variant form that a native provider can read; the variant is then empty.</returns>
    internal static bool WriteNative(IUiaServices services, object? value, UiaVariant* variant)
    {
        *variant = default;
        if (value is null || WriteScalar(services, value, variant) || WriteArray(services, value, variant))
        {
            return true;
        }

        if (ReferenceEquals(value, TextPatternIdentifiers.MixedAttributeValue))
        {
            WriteReserved(variant, services.GetReservedMixedValue(out var mixed), mixed);
            return variant->Type == UiaConstants.VtUnknown;
        }

        if (ReferenceEquals(value, AutomationElementIdentifiers.NotSupported))
        {
            WriteReserved(variant, services.GetReservedNotSupportedValue(out var unsupported), unsupported);
            return variant->Type == UiaConstants.VtUnknown;
        }

        var pointer = value switch
        {
            UiaNativeProvider provider => provider.Pointer,
            UiaNativeTextRange range => range.Pointer,
            _ => 0,
        };
        if (pointer == 0)
        {
            return false;
        }

        _ = ComClient.AddRef(pointer);
        return Set(variant, UiaConstants.VtUnknown, pointer);
    }

    /// <summary>Reads a variant that a native provider returned for a text attribute into a managed value.</summary>
    /// <remarks>
    /// The reserved objects of UI Automation become <see cref="TextPatternIdentifiers.MixedAttributeValue"/> and <see cref="AutomationElementIdentifiers.NotSupported"/>,
    /// other interface pointers become managed views of native text ranges or providers, and arrays of interface pointers become arrays of providers.
    /// The variant stays with the caller.
    /// </remarks>
    /// <param name="services">The operating system services.</param>
    /// <param name="variant">The variant.</param>
    /// <param name="inlineVariant"><see langword="true"/> when text ranges that are read pass variants by value on the stack.</param>
    /// <returns>The value; an empty variant and unknown types give null.</returns>
    internal static object? ReadNative(IUiaServices services, UiaVariant variant, bool inlineVariant)
    {
        var pointer = (nint)variant.Value;
        return variant.Type switch
        {
            UiaConstants.VtUnknown => ReadUnknown(services, pointer, inlineVariant),
            UiaConstants.VtUnknown | UiaConstants.VtArray => pointer == 0 ? null : UiaNativePattern.ReadProviders(services, pointer),
            _ => Read(services, variant),
        };
    }

    /// <summary>Reads a variant into a managed value.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="variant">The variant.</param>
    /// <returns>The value; an empty variant, an interface pointer and unknown types give null.</returns>
    internal static object? Read(IUiaServices services, UiaVariant variant)
    {
        var array = (variant.Type & UiaConstants.VtArray) != 0;
        return (ushort)(variant.Type & ~UiaConstants.VtArray) switch
        {
            UiaConstants.VtInt when array => ReadArray<int>(services, (nint)variant.Value),
            UiaConstants.VtDouble when array => ReadArray<double>(services, (nint)variant.Value),
            _ when array => null,
            UiaConstants.VtInt => (int)variant.Value,
            UiaConstants.VtBool => variant.Value != 0,
            UiaConstants.VtDouble => BitConverter.Int64BitsToDouble(variant.Value),
            UiaConstants.VtString => services.ReadString((nint)variant.Value),
            _ => null,
        };
    }

    /// <summary>Reads a <c>SAFEARRAY</c> of numbers.</summary>
    /// <typeparam name="T">The type of the numbers.</typeparam>
    /// <param name="services">The operating system services.</param>
    /// <param name="array">The array.</param>
    /// <returns>The numbers, or null when the array cannot be read.</returns>
    internal static T[]? ReadArray<T>(IUiaServices services, nint array)
        where T : unmanaged
    {
        var length = services.VectorLength(array);
        var data = array == 0 ? null : services.AccessVector(array);
        if (data is null)
        {
            return null;
        }

        var values = new T[length];
        new ReadOnlySpan<T>(data, length).CopyTo(values);
        services.UnaccessVector(array);
        return values;
    }

    /// <summary>Reads an interface pointer that a native provider returned as an attribute value.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="pointer">The interface pointer, which stays with the caller.</param>
    /// <param name="inlineVariant"><see langword="true"/> when text ranges that are read pass variants by value on the stack.</param>
    /// <returns>The managed value, or null.</returns>
    private static object? ReadUnknown(IUiaServices services, nint pointer, bool inlineVariant)
    {
        if (pointer == 0)
        {
            return null;
        }

        if (IsReserved(services.GetReservedMixedValue(out var mixed), mixed, pointer))
        {
            return TextPatternIdentifiers.MixedAttributeValue;
        }

        if (IsReserved(services.GetReservedNotSupportedValue(out var unsupported), unsupported, pointer))
        {
            return AutomationElementIdentifiers.NotSupported;
        }

        if (ComClient.QueryInterface(pointer, UiaTextRangePattern.Iid, out var range) >= 0 && range != 0)
        {
            return UiaNativeTextRange.Adopt(services, range, inlineVariant);
        }

        return ComClient.QueryInterface(pointer, UiaElementVtables.SimpleIid, out var element) >= 0 && element != 0 ? UiaNativeProvider.Wrap(services, element) : null;
    }

    /// <summary>Tells whether an interface pointer is a reserved object of UI Automation, and releases the reserved object.</summary>
    /// <param name="result">The <c>HRESULT</c> of the call that supplied the reserved object.</param>
    /// <param name="reserved">The <c>IUnknown</c> pointer of the reserved object, which is released.</param>
    /// <param name="pointer">The interface pointer to compare.</param>
    /// <returns><see langword="true"/> when the pointer is the reserved object.</returns>
    private static bool IsReserved(int result, nint reserved, nint pointer)
    {
        if (result < 0 || reserved == 0)
        {
            return false;
        }

        var same = pointer == reserved;
        if (!same && ComClient.QueryInterface(pointer, OleConstants.IUnknown, out var identity) >= 0 && identity != 0)
        {
            same = identity == reserved;
            _ = ComClient.Release(identity);
        }

        _ = ComClient.Release(reserved);
        return same;
    }

    /// <summary>Writes a reserved object of UI Automation into a variant.</summary>
    /// <param name="variant">Receives the variant; it stays empty when the core could not supply the object.</param>
    /// <param name="result">The <c>HRESULT</c> of the call that supplied the object.</param>
    /// <param name="pointer">The <c>IUnknown</c> pointer of the object, which the variant owns.</param>
    private static void WriteReserved(UiaVariant* variant, int result, nint pointer)
    {
        if (result >= 0 && pointer != 0)
        {
            _ = Set(variant, UiaConstants.VtUnknown, pointer);
        }
    }

    /// <summary>Writes a value that fits in the union of a variant.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="value">The value.</param>
    /// <param name="variant">Receives the variant.</param>
    /// <returns><see langword="true"/> when the value was of a scalar type.</returns>
    private static bool WriteScalar(IUiaServices services, object? value, UiaVariant* variant) =>
        value switch
        {
            string text => Set(variant, UiaConstants.VtString, services.AllocateString(text)),
            bool flag => Set(variant, UiaConstants.VtBool, flag ? UiaConstants.VariantTrue : 0),
            int number => Set(variant, UiaConstants.VtInt, number),
            double real => Set(variant, UiaConstants.VtDouble, BitConverter.DoubleToInt64Bits(real)),
            ControlType controlType => Set(variant, UiaConstants.VtInt, controlType.Id),
            CultureInfo culture => Set(variant, UiaConstants.VtInt, culture.LCID),
            Enum => Set(variant, UiaConstants.VtInt, Convert.ToInt32(value, CultureInfo.InvariantCulture)),
            _ => false,
        };

    /// <summary>Writes a value that is an array of numbers.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="value">The value.</param>
    /// <param name="variant">Receives the variant.</param>
    /// <returns><see langword="true"/> when the value was an array or a rectangle.</returns>
    private static bool WriteArray(IUiaServices services, object? value, UiaVariant* variant) =>
        value switch
        {
            double[] reals => SetArray(services, variant, UiaConstants.VtDouble, reals),
            int[] numbers => SetArray(services, variant, UiaConstants.VtInt, numbers),
            Rect rect => SetRect(services, variant, rect),
            _ => false,
        };

    /// <summary>Sets the type and the union of a variant.</summary>
    /// <param name="variant">The variant.</param>
    /// <param name="type">The <c>VT_</c> type.</param>
    /// <param name="value">The union.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool Set(UiaVariant* variant, ushort type, long value)
    {
        variant->Type = type;
        variant->Value = value;
        return true;
    }

    /// <summary>Writes a rectangle as an array of four numbers into a variant.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="variant">The variant.</param>
    /// <param name="rect">The rectangle.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool SetRect(IUiaServices services, UiaVariant* variant, Rect rect) =>
        SetArray(services, variant, UiaConstants.VtDouble, rect.IsEmpty ? new double[UiaConstants.RectangleLength] : [rect.X, rect.Y, rect.Width, rect.Height]);

    /// <summary>Writes an array of numbers as a <c>SAFEARRAY</c> into a variant.</summary>
    /// <typeparam name="T">The type of the numbers.</typeparam>
    /// <param name="services">The operating system services.</param>
    /// <param name="variant">The variant.</param>
    /// <param name="type">The <c>VT_</c> type of the numbers.</param>
    /// <param name="values">The numbers.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool SetArray<T>(IUiaServices services, UiaVariant* variant, ushort type, T[] values)
        where T : unmanaged
    {
        var array = services.CreateVector(type, values.Length);
        if (array == 0)
        {
            return true;
        }

        var data = services.AccessVector(array);
        if (data is not null)
        {
            values.AsSpan().CopyTo(new(data, values.Length));
            services.UnaccessVector(array);
        }

        return Set(variant, (ushort)(type | UiaConstants.VtArray), array);
    }
}
