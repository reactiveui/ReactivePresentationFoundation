// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard.Portable.OtherPlatforms;

/// <summary>Declares interop whose platform attributes rule Windows out, so the scanner must keep it unreported.</summary>
internal static partial class NativeMethods
{
    /// <summary>Loads a library by a computed name where Windows is unsupported.</summary>
    /// <param name="library">The library name.</param>
    /// <returns>true when the library loads.</returns>
    [UnsupportedOSPlatform("windows")]
    internal static bool TryLoad(string library) => NativeLibrary.TryLoad(library, out _);

    /// <summary>Declares a macOS framework, whose binary has no extension.</summary>
    [SupportedOSPlatform("macos")]
    internal static partial class Framework
    {
        /// <summary>Declares a framework import with a generated marshalling body.</summary>
        /// <param name="value">The value to release.</param>
        /// <returns>The import result.</returns>
        [LibraryImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int Release(Span<nint> value);
    }
}
