// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard.Guarded;

/// <summary>Looks up exports of a loaded library under a Windows platform declaration, so the scanner must accept them.</summary>
[SupportedOSPlatform("windows")]
internal static class NativeExports
{
    /// <summary>Resolves an export that must exist.</summary>
    /// <param name="library">The library handle.</param>
    /// <param name="name">The export name.</param>
    /// <returns>The export address.</returns>
    internal static nint ResolveExport(nint library, string name) => NativeLibrary.GetExport(library, name);

    /// <summary>Tries to resolve an export.</summary>
    /// <param name="library">The library handle.</param>
    /// <param name="name">The export name.</param>
    /// <returns>The export address, or zero when the export is absent.</returns>
    internal static nint TryResolveExport(nint library, string name) =>
        NativeLibrary.TryGetExport(library, name, out var address) ? address : 0;
}
