// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Tests;

/// <summary>A native object that stands for one of the reserved values of UI Automation; it only has the methods of <c>IUnknown</c>.</summary>
internal sealed unsafe class FakeReservedValue : IUiaTarget
{
    /// <summary>The interface id of the fake object.</summary>
    private static readonly Guid Iid = new("8c4f1d6e-5a07-4e0b-9d3c-7a1b2c3d4e5f");

    /// <summary>The function table of the fake object, which has only the methods of <c>IUnknown</c>.</summary>
    private static readonly nint* Vtable = UiaComObject.NewVtable(ComCallable.UnknownSlots);

    /// <inheritdoc/>
    public UiaBridge Bridge => throw new NotSupportedException("A reserved value has no bridge.");

    /// <summary>Creates a native object for a reserved value.</summary>
    /// <returns>The object.</returns>
    internal static UiaComObject Create() => new(new FakeReservedValue(), Iid, Vtable);
}
