// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32.SafeHandles;

namespace RPF.Gpu.Direct3D12;

/// <summary>Owns one reference to a COM object and releases it when disposed or finalized.</summary>
internal sealed class ComHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="ComHandle"/> class that owns nothing yet.</summary>
    internal ComHandle()
        : base(true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ComHandle"/> class over an owned reference.</summary>
    /// <param name="instance">The COM pointer whose reference this handle takes over.</param>
    internal ComHandle(nint instance)
        : base(true) => SetHandle(instance);

    /// <summary>Gets the COM pointer for calls made while the owner is alive.</summary>
    internal nint Pointer => handle;

    /// <inheritdoc />
    protected override bool ReleaseHandle()
    {
        ComObject.Release(handle);
        return true;
    }
}
