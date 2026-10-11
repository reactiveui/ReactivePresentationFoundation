// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard.Guarded;

/// <summary>Declares native interop inside a Windows-only type, directly, through a lambda and through a nested type, so the scanner must accept all of it.</summary>
[SupportedOSPlatform("windows")]
internal static partial class WindowsOnlyContainer
{
    /// <summary>The gdi32 library name.</summary>
    private const string Gdi32 = "gdi32.dll";

    /// <summary>Loads gdi32 from a lambda in a Windows-only type.</summary>
    /// <returns>The library handle.</returns>
    internal static nint LoadFromLambda() => Invoke(static () => NativeLibrary.Load(Gdi32));

    /// <summary>Runs a load delegate.</summary>
    /// <param name="load">The load delegate.</param>
    /// <returns>The library handle.</returns>
    private static nint Invoke(Func<nint> load) => load();

    /// <summary>Declares a user32 import inside a nested type of a Windows-only type.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>Declares a user32 import with no platform declaration of its own.</summary>
        /// <param name="type">The beep type.</param>
        /// <returns>The Win32 result.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int MessageBeep(uint type);
    }
}
