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

    /// <summary>Converts UTF-16 text to a Windows ANSI code page, mapping characters that the code page lacks to their best-fit characters.</summary>
    /// <param name="codePage">The target code page.</param>
    /// <param name="flags">The conversion flags, zero for best-fit mapping.</param>
    /// <param name="wide">The UTF-16 text.</param>
    /// <param name="wideLength">The number of UTF-16 characters.</param>
    /// <param name="narrow">Receives the bytes, or is null to measure.</param>
    /// <param name="narrowLength">The capacity of <paramref name="narrow"/>.</param>
    /// <param name="defaultChar">The replacement for unmappable characters, or zero for the system default.</param>
    /// <param name="usedDefaultChar">Receives a non-zero value when a replacement was used.</param>
    /// <returns>The number of bytes written or needed, or zero on failure.</returns>
    [LibraryImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static unsafe partial int WideCharToMultiByte(uint codePage, uint flags, char* wide, int wideLength, byte* narrow, int narrowLength, nint defaultChar, out int usedDefaultChar);
}
