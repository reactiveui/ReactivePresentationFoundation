// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard.Guarded;

/// <summary>Converts a delegate to a native function pointer under a method-level Windows platform declaration, so the scanner must accept it.</summary>
internal static class FunctionPointers
{
    /// <summary>Converts a delegate to a native function pointer on Windows only.</summary>
    /// <param name="callback">The delegate to convert.</param>
    /// <returns>The function pointer.</returns>
    [SupportedOSPlatform("windows")]
    internal static nint ToPointer(Delegate callback) => Marshal.GetFunctionPointerForDelegate(callback);
}
