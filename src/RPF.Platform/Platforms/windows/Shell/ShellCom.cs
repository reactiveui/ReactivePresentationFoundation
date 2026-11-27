// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Shell;

/// <summary>Creates the shell objects that the taskbar and jump list integration use, and holds their class and interface identifiers.</summary>
internal static unsafe class ShellCom
{
    /// <summary>The <c>CLSID_TaskbarList</c> class.</summary>
    internal static readonly Guid TaskbarListClass = new("56FDF344-FD6D-11d0-958A-006097C9A090");

    /// <summary>The <c>IID_ITaskbarList3</c> interface.</summary>
    internal static readonly Guid TaskbarList3Interface = new("EA1AFB91-9E28-4B86-90E9-9E9F8A5EEFAF");

    /// <summary>The <c>CLSID_DestinationList</c> class.</summary>
    internal static readonly Guid DestinationListClass = new("77F10CF0-3DB5-4966-B520-B7C54FD35ED6");

    /// <summary>The <c>IID_ICustomDestinationList</c> interface.</summary>
    internal static readonly Guid DestinationListInterface = new("6332DEBF-87B5-4670-90C0-5E57B408A49E");

    /// <summary>The <c>CLSID_EnumerableObjectCollection</c> class.</summary>
    internal static readonly Guid ObjectCollectionClass = new("2D3468C1-36A7-43B6-AC24-D3F02FD9607A");

    /// <summary>The <c>IID_IObjectCollection</c> interface.</summary>
    internal static readonly Guid ObjectCollectionInterface = new("5632B1A4-E38A-400A-928A-D4CD63230295");

    /// <summary>The <c>IID_IObjectArray</c> interface.</summary>
    internal static readonly Guid ObjectArrayInterface = new("92CA9DCD-5622-4BBA-A805-5E9F541BD8C9");

    /// <summary>The <c>CLSID_ShellLink</c> class.</summary>
    internal static readonly Guid ShellLinkClass = new("00021401-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IShellLinkW</c> interface.</summary>
    internal static readonly Guid ShellLinkInterface = new("000214F9-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IShellItem</c> interface.</summary>
    internal static readonly Guid ShellItemInterface = new("43826D1E-E718-42EE-BC55-A1E261C37BFE");

    /// <summary>The <c>IID_IPropertyStore</c> interface.</summary>
    internal static readonly Guid PropertyStoreInterface = new("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");

    /// <summary>The <c>IID_IUnknown</c> interface.</summary>
    internal static readonly Guid UnknownInterface = new("00000000-0000-0000-C000-000000000046");

    /// <summary>The <c>CLSCTX_INPROC_SERVER</c> context.</summary>
    private const uint InProcessServer = 1;

    /// <summary>The single-threaded apartment model.</summary>
    private const uint SingleThreadedApartment = 2;

    /// <summary>The slot of <c>HrInit</c> in <c>ITaskbarList</c>.</summary>
    private const int HrInitSlot = 3;

    /// <summary>Creates a taskbar list and initializes it.</summary>
    /// <returns>The <c>ITaskbarList3</c>, or a null object when the shell offers none, such as when no taskbar is running.</returns>
    internal static ComObject CreateTaskbarList()
    {
        var list = Create(TaskbarListClass, TaskbarList3Interface);
        if (list.IsNull)
        {
            return list;
        }

        if (((delegate* unmanaged[MemberFunction]<nint, int>)list.Method(HrInitSlot))(list.Handle) < ComObject.Ok)
        {
            list.Release();
            return default;
        }

        return list;
    }

    /// <summary>Creates a COM object in this process, entering the apartment model of the thread first.</summary>
    /// <param name="classId">The class.</param>
    /// <param name="interfaceId">The interface to return.</param>
    /// <returns>The object, or a null object on failure.</returns>
    internal static ComObject Create(in Guid classId, in Guid interfaceId)
    {
        // A thread that entered another model already keeps it, which is not a problem for an in-process object.
        _ = UnsafeNativeMethods.CoInitializeEx(0, SingleThreadedApartment);
        nint instance;
        int hr;
        fixed (Guid* clsid = &classId)
        {
            fixed (Guid* iid = &interfaceId)
            {
                hr = UnsafeNativeMethods.CoCreateInstance(clsid, 0, InProcessServer, iid, out instance);
            }
        }

        return new(hr >= ComObject.Ok ? instance : 0);
    }
}
