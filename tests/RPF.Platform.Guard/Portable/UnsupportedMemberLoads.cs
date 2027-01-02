// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard.Portable;

/// <summary>Loads libraries in members with their own platform declaration, so the scanner must accept only the one that is unsupported on Windows.</summary>
internal static class UnsupportedMemberLoads
{
    /// <summary>Tries to load the ICU library where Windows is not supported.</summary>
    /// <returns>true when the library loads.</returns>
    [UnsupportedOSPlatform("windows")]
    internal static bool TryLoadOutsideWindows() => NativeLibrary.TryLoad("libicuuc.so", out _);

    /// <summary>Tries to load a library where only Linux is unsupported, which leaves Windows reachable.</summary>
    /// <returns>true when the library loads.</returns>
    [UnsupportedOSPlatform("linux")]
    internal static bool TryLoadOutsideLinux() => NativeLibrary.TryLoad("user32.dll", out _);
}
