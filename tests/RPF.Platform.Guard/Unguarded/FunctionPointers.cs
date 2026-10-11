// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Guard.Unguarded;

/// <summary>Converts a delegate to a native function pointer with no platform declaration, so the scanner must report it.</summary>
internal static class FunctionPointers
{
    /// <summary>Converts a delegate to a native function pointer.</summary>
    /// <param name="callback">The delegate to convert.</param>
    /// <returns>The function pointer.</returns>
    internal static nint ToPointer(Delegate callback) => Marshal.GetFunctionPointerForDelegate(callback);
}
