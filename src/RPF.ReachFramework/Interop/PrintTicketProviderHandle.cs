// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32.SafeHandles;

namespace System.Printing.Interop;

/// <summary>Owns the handle of a print ticket provider and closes it once, when it is disposed or collected.</summary>
internal sealed class PrintTicketProviderHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>The operating system functions.</summary>
    private readonly IPrintTicketNative _native;

    /// <summary>Initializes a new instance of the <see cref="PrintTicketProviderHandle"/> class.</summary>
    /// <param name="native">The operating system functions.</param>
    /// <param name="provider">The handle of the provider.</param>
    internal PrintTicketProviderHandle(IPrintTicketNative native, nint provider)
        : base(true)
    {
        _native = native;
        SetHandle(provider);
    }

    /// <inheritdoc/>
    protected override bool ReleaseHandle()
    {
        _native.CloseProvider(handle);
        return true;
    }
}
