// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Direct3D12;

/// <summary>Calls COM methods by virtual table slot, which is all the device bring-up needs.</summary>
internal static unsafe class ComObject
{
    /// <summary>The virtual table slot of IUnknown::Release.</summary>
    private const int ReleaseSlot = 2;

    /// <summary>Releases one reference.</summary>
    /// <param name="instance">The COM pointer; zero is ignored.</param>
    internal static void Release(nint instance)
    {
        if (instance == 0)
        {
            return;
        }

        _ = ((delegate* unmanaged[MemberFunction]<nint, uint>)Slot(instance, ReleaseSlot))(instance);
    }

    /// <summary>Reads a virtual table entry.</summary>
    /// <param name="instance">The COM pointer.</param>
    /// <param name="slot">The slot index.</param>
    /// <returns>The function address.</returns>
    internal static void* Slot(nint instance, int slot) => (*(void***)instance)[slot];
}
