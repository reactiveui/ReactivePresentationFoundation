// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard.Guarded;

/// <summary>Marshals a native function pointer under a method-level Windows platform declaration, so the scanner must accept it.</summary>
internal static class DelegateMarshalling
{
    /// <summary>Native callback signature used by the fixture.</summary>
    /// <returns>The callback result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    internal delegate int NativeCallback();

    /// <summary>Converts a function pointer to a delegate on Windows only.</summary>
    /// <param name="address">The function pointer.</param>
    /// <returns>The delegate that calls the function.</returns>
    [SupportedOSPlatform("windows")]
    internal static NativeCallback ToDelegate(nint address) => Marshal.GetDelegateForFunctionPointer<NativeCallback>(address);
}
