// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard.Portable;

/// <summary>Loads a library in a type that is declared unsupported on Windows, so the scanner must accept it.</summary>
[UnsupportedOSPlatform("windows")]
internal static class UnsupportedTypeLoads
{
    /// <summary>Tries to load the ICU library by name.</summary>
    /// <returns>true when the library loads.</returns>
    internal static bool TryLoadIcu() => NativeLibrary.TryLoad("libicuuc.so", out _);
}
