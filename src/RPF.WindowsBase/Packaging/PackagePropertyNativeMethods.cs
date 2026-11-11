// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace System.IO.Packaging;

/// <summary>Provides the Windows system code page for native-compatible OLE strings.</summary>
[SupportedOSPlatform("windows")]
internal static partial class NativeMethods
{
    /// <summary>Obtains the Windows system ANSI code page without loading rights-management services.</summary>
    /// <returns>The Windows ANSI code page identifier.</returns>
    [LibraryImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint GetACP();
}
