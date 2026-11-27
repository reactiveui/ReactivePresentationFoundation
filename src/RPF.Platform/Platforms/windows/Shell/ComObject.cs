// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Shell;

/// <summary>A COM interface pointer, called through the function pointers of its table. This needs no runtime marshalling of COM objects, so it works with Native AOT.</summary>
internal readonly unsafe record struct ComObject
{
    /// <summary>The <c>S_OK</c> result.</summary>
    internal const int Ok = 0;

    /// <summary>The slot of <c>QueryInterface</c> in every table.</summary>
    private const int QueryInterfaceSlot = 0;

    /// <summary>The slot of <c>Release</c> in every table.</summary>
    private const int ReleaseSlot = 2;

    /// <summary>Initializes a new instance of the <see cref="ComObject"/> struct.</summary>
    /// <param name="handle">The interface pointer, which is the handle that the table is reached through.</param>
    internal ComObject(nint handle) => Handle = handle;

    /// <summary>Gets the interface pointer, which is the handle that the table is reached through.</summary>
    internal nint Handle { get; }

    /// <summary>Gets whether there is no object.</summary>
    internal bool IsNull => Handle == 0;

    /// <summary>Reads a slot of the function table.</summary>
    /// <param name="slot">The index of the method in the table; the three methods of <c>IUnknown</c> come first.</param>
    /// <returns>The address of the method.</returns>
    internal void* Method(int slot) => (*(void***)Handle)[slot];

    /// <summary>Asks the object for another interface.</summary>
    /// <param name="interfaceId">The interface identifier.</param>
    /// <param name="result">Receives the interface.</param>
    /// <returns>An HRESULT.</returns>
    internal int QueryInterface(in Guid interfaceId, out ComObject result)
    {
        nint pointer = 0;
        int hr;
        fixed (Guid* id = &interfaceId)
        {
            hr = ((delegate* unmanaged[MemberFunction]<nint, Guid*, nint*, int>)Method(QueryInterfaceSlot))(Handle, id, &pointer);
        }

        result = new(hr >= Ok ? pointer : 0);
        return hr;
    }

    /// <summary>Releases the object. Releasing no object does nothing.</summary>
    internal void Release()
    {
        if (IsNull)
        {
            return;
        }

        _ = ((delegate* unmanaged[MemberFunction]<nint, uint>)Method(ReleaseSlot))(Handle);
    }
}
