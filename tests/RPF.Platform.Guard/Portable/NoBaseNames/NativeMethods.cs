// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Guard.Portable.NoBaseNames;

/// <summary>
/// Declares an import whose library name is a directory with no base name. Such a name names no module, so the scanner must keep
/// it unreported. The C# compiler rejects an empty DllImport name, so the empty case is checked by the library name rule itself.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>Declares an import whose library name is a directory, so its base name is empty.</summary>
    /// <returns>The import result.</returns>
    [LibraryImport("/usr/lib/")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int LoadDirectoryName();
}
