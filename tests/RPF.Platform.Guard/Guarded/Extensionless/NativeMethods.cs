// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard.Guarded.Extensionless;

/// <summary>Declares a Windows import whose name has no extension and carries its platform, so the scanner must accept it.</summary>
[SupportedOSPlatform("windows")]
internal static partial class NativeMethods
{
    /// <summary>Declares a user32 import, named without its .dll extension, that is only reachable on Windows.</summary>
    /// <param name="type">The beep type.</param>
    /// <returns>The Win32 result.</returns>
    [LibraryImport("user32")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int MessageBeep(uint type);
}
