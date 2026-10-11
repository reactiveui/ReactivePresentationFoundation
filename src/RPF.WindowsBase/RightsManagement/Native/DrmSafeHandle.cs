// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/SafeRightsManagementHandle.cs.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace MS.Internal.Security.RightsManagement;

/// <summary>Owns a 32-bit AD RMS client handle and closes it with the function that belongs to its kind.</summary>
[SupportedOSPlatform("windows")]
internal sealed class DrmSafeHandle : SafeHandle
{
    /// <summary>The kind of handle, which selects the closing function.</summary>
    private readonly DrmHandleKind _kind;

    /// <summary>The handle value that the client returned, kept for passing to the client.</summary>
    private readonly uint _value;

    /// <summary>Initializes a new instance of the <see cref="DrmSafeHandle"/> class that owns a handle.</summary>
    /// <param name="kind">The kind of handle.</param>
    /// <param name="value">The handle value that the client returned.</param>
    internal DrmSafeHandle(DrmHandleKind kind, uint value)
        : base(IntPtr.Zero, ownsHandle: true)
    {
        _kind = kind;
        _value = value;
        SetHandle((nint)value);
    }

    /// <summary>Gets a value that indicates whether the handle value is zero, the value that the client uses for no handle.</summary>
    public override bool IsInvalid => handle == IntPtr.Zero;

    /// <summary>Gets the handle value to pass to the client.</summary>
    internal uint Value => _value;

    /// <summary>Creates a handle object for a function result, or <see langword="null"/> for the value zero.</summary>
    /// <param name="kind">The kind of handle.</param>
    /// <param name="value">The handle value that the client returned.</param>
    /// <returns>The owning handle object, or <see langword="null"/>.</returns>
    internal static DrmSafeHandle? Wrap(DrmHandleKind kind, uint value) => value == 0 ? null : new DrmSafeHandle(kind, value);

    /// <summary>Returns the value of a handle that may be absent.</summary>
    /// <param name="handle">The handle, or <see langword="null"/>.</param>
    /// <returns>The handle value, or zero.</returns>
    internal static uint ValueOf(DrmSafeHandle? handle) => handle is null || handle.IsClosed ? 0 : handle.Value;

    /// <summary>Closes the handle with the function of its kind.</summary>
    /// <returns><see langword="true"/> when the client closed the handle.</returns>
    protected override bool ReleaseHandle()
    {
        var value = (uint)handle;
        var result = _kind switch
        {
            DrmHandleKind.Session => NativeMethods.DRMCloseSession(value),
            DrmHandleKind.Query => NativeMethods.DRMCloseQueryHandle(value),
            DrmHandleKind.Environment => NativeMethods.DRMCloseEnvironmentHandle(value),
            DrmHandleKind.Publishing => NativeMethods.DRMClosePubHandle(value),
            _ => NativeMethods.DRMCloseHandle(value),
        };
        return result >= 0;
    }
}
