// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Guard.Unguarded;

/// <summary>Loads Windows libraries at run time with no platform declaration, so the scanner must report each loader.</summary>
internal static class NativeLibraryLoads
{
    /// <summary>Initializes the type by loading user32, so the scanner must report the static constructor too.</summary>
    static NativeLibraryLoads()
    {
        _ = NativeLibrary.TryLoad("user32.dll", out _);
    }

    /// <summary>Tries to load kernel32 by name.</summary>
    /// <returns>true when the library loads.</returns>
    internal static bool TryLoadKernel32() => NativeLibrary.TryLoad("kernel32.dll", out _);

    /// <summary>Loads gdi32 by name.</summary>
    /// <returns>The library handle.</returns>
    internal static nint LoadGdi32() => NativeLibrary.Load("gdi32.dll");
}
