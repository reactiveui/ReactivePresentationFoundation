// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using RPF.Presentation.Native.Gdi;

namespace RPF.Presentation.Native;

/// <summary>Calls the Windows Imaging Component through the function tables of its COM objects, which needs no runtime marshalling of COM and so works with Native AOT.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe class WicCom
{
    /// <summary>The <c>CLSCTX_INPROC_SERVER</c> context.</summary>
    private const uint InProcessServer = 1;

    /// <summary>The single-threaded apartment model.</summary>
    private const uint SingleThreadedApartment = 2;

    /// <summary>The slot of <c>Release</c> in every table.</summary>
    private const int ReleaseSlot = 2;

    /// <summary>The <c>CLSID_WICImagingFactory</c> class.</summary>
    private static readonly Guid FactoryClass = new("CACAF262-9370-4615-A13B-9F5539DA4C0A");

    /// <summary>The <c>IID_IWICImagingFactory</c> interface.</summary>
    private static readonly Guid FactoryInterface = new("EC5EC8A9-C395-4314-9C77-54D7A935FF70");

    /// <summary>Creates the imaging factory.</summary>
    /// <returns>The factory, which the caller releases, or zero when the component is not available.</returns>
    internal static nint CreateFactory() => CreateFactory(out _);

    /// <summary>Creates a factory and reports successful apartment entry.</summary>
    /// <param name="apartmentEntered">Whether to balance COM initialization.</param>
    /// <returns>The owned factory.</returns>
    internal static nint CreateFactory(out bool apartmentEntered)
    {
        // A thread that entered another apartment model already keeps it, which is not a problem for an in-process object.
        apartmentEntered = UnsafeNativeMethods.CoInitializeEx(0, SingleThreadedApartment) >= 0;
        nint factory;
        int hr;
        fixed (Guid* clsid = &FactoryClass)
        {
            fixed (Guid* iid = &FactoryInterface)
            {
                hr = UnsafeNativeMethods.CoCreateInstance(clsid, 0, InProcessServer, iid, out factory);
            }
        }

        return hr < 0 ? 0 : factory;
    }

    /// <summary>Creates a WIC object that the factory makes without arguments.</summary>
    /// <param name="factory">The imaging factory.</param>
    /// <param name="slot">The slot of the creating method.</param>
    /// <returns>The object, which the caller releases.</returns>
    internal static nint Create(nint factory, int slot)
    {
        nint created = 0;
        return Check(((delegate* unmanaged[MemberFunction]<nint, nint*, int>)Method(factory, slot))(factory, &created), created);
    }

    /// <summary>Throws the exception of WPF for a failed result.</summary>
    /// <param name="hr">The result.</param>
    /// <param name="value">The value to return when the result is a success.</param>
    /// <returns><paramref name="value"/>.</returns>
    internal static nint Check(int hr, nint value)
    {
        if (hr < 0)
        {
            Marshal.ThrowExceptionForHR(hr);
        }

        return value;
    }

    /// <summary>Reads a slot of the function table of a COM object.</summary>
    /// <param name="instance">The interface pointer.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>The address of the method.</returns>
    internal static void* Method(nint instance, int slot) => (*(void***)instance)[slot];

    /// <summary>Releases a COM object, or does nothing for none.</summary>
    /// <param name="instance">The interface pointer, or zero.</param>
    internal static void Release(nint instance)
    {
        if (instance != 0)
        {
            _ = ((delegate* unmanaged[MemberFunction]<nint, uint>)Method(instance, ReleaseSlot))(instance);
        }
    }
}
