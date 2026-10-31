// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard.Guarded;

/// <summary>Loads libraries from lambdas in two overloads of one name, both Windows-only, so the scanner must accept both bodies.</summary>
internal static class OverloadedMembers
{
    /// <summary>Loads a library from a lambda in a Windows-only overload.</summary>
    /// <param name="name">The library name.</param>
    /// <returns>The library handle.</returns>
    [SupportedOSPlatform("windows")]
    internal static nint Load(string name) => Invoke(() => NativeLibrary.Load(name));

    /// <summary>Loads a library from a lambda in a second Windows-only overload of the same name.</summary>
    /// <param name="handle">The number that names the library.</param>
    /// <returns>The library handle.</returns>
    [SupportedOSPlatform("windows")]
    internal static nint Load(int handle) => Invoke(() => NativeLibrary.Load(handle.ToString(CultureInfo.InvariantCulture)));

    /// <summary>Runs a load delegate.</summary>
    /// <param name="load">The load delegate.</param>
    /// <returns>The library handle.</returns>
    private static nint Invoke(Func<nint> load) => load();
}
