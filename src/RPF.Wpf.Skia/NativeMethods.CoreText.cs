// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Wpf.Skia;

/// <summary>Declares the macOS font functions that SkiaSharp does not expose.</summary>
internal static partial class NativeMethods
{
    /// <summary>The Core Foundation framework.</summary>
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    /// <summary>The Core Text framework.</summary>
    private const string CoreText = "/System/Library/Frameworks/CoreText.framework/CoreText";

    /// <summary>Creates a file URL from a file system path.</summary>
    /// <param name="allocator">Zero for the default allocator.</param>
    /// <param name="path">The UTF-8 path.</param>
    /// <param name="length">The number of bytes.</param>
    /// <param name="isDirectory">Whether the path is a directory.</param>
    /// <returns>An owned URL, or zero.</returns>
    [LibraryImport(CoreFoundation, EntryPoint = "CFURLCreateFromFileSystemRepresentation")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint CreateUrl(nint allocator, ReadOnlySpan<byte> path, nint length, byte isDirectory);

    /// <summary>Releases a Core Foundation object.</summary>
    /// <param name="value">The owned object.</param>
    [LibraryImport(CoreFoundation, EntryPoint = "CFRelease")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void Release(nint value);

    /// <summary>Gets the scope in which a font file is registered.</summary>
    /// <param name="url">The file URL.</param>
    /// <returns>The scope, zero when the file is not registered.</returns>
    [LibraryImport(CoreText, EntryPoint = "CTFontManagerGetScopeForURL")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint GetScope(nint url);

    /// <summary>Registers the fonts of a file.</summary>
    /// <param name="url">The file URL.</param>
    /// <param name="scope">The registration scope.</param>
    /// <param name="error">Zero, because an unreadable font is skipped.</param>
    /// <returns>Nonzero when the fonts were registered.</returns>
    [LibraryImport(CoreText, EntryPoint = "CTFontManagerRegisterFontsForURL")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial byte RegisterUrl(nint url, uint scope, nint error);
}
