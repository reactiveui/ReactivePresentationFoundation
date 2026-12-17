// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>A reference to a native COM object that is released when the handle is disposed.</summary>
internal sealed class ComReference : SafeHandle
{
    /// <summary>Initializes a new instance of the <see cref="ComReference"/> class.</summary>
    /// <param name="pointer">The interface pointer; the reference that this instance owns must already be counted.</param>
    private ComReference(nint pointer)
        : base(0, ownsHandle: true) => SetHandle(pointer);

    /// <inheritdoc/>
    public override bool IsInvalid => handle == 0;

    /// <summary>Adds a reference to an interface pointer and owns it.</summary>
    /// <param name="pointer">The interface pointer.</param>
    /// <returns>The owner of the new reference.</returns>
    internal static ComReference Acquire(nint pointer)
    {
        _ = ComClient.AddRef(pointer);
        return new(pointer);
    }

    /// <summary>Owns a reference that the caller hands over, without adding one.</summary>
    /// <param name="pointer">The interface pointer.</param>
    /// <returns>The owner of the reference.</returns>
    internal static ComReference Adopt(nint pointer) => new(pointer);

    /// <inheritdoc/>
    protected override bool ReleaseHandle()
    {
        _ = ComClient.Release(handle);
        return true;
    }
}
