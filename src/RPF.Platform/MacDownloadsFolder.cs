// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Platform;

/// <summary>Looks up the current user's Downloads directory using Foundation.</summary>
internal static partial class MacDownloadsFolder
{
    /// <summary>Gets the configured macOS Downloads path without creating it.</summary>
    /// <returns>The path, or null when unavailable or not running on macOS.</returns>
    internal static string? GetPath()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return null;
        }

        const nuint DownloadsDirectory = 15;
        const nuint UserDomain = 1;
        var pool = NativeMethods.AutoreleasePoolPush();
        try
        {
            var paths = NativeMethods.SearchPaths(DownloadsDirectory, UserDomain, 1);
            if (paths == 0 || NativeMethods.Count(paths, NativeMethods.Selector("count")) == 0)
            {
                return null;
            }

            var first = NativeMethods.ObjectAtIndex(paths, NativeMethods.Selector("objectAtIndex:"), 0);
            var utf8 = first == 0 ? 0 : NativeMethods.Utf8String(first, NativeMethods.Selector("UTF8String"));
            return utf8 == 0 ? null : Marshal.PtrToStringUTF8(utf8);
        }
        finally
        {
            NativeMethods.AutoreleasePoolPop(pool);
        }
    }

    /// <summary>Declares the Foundation and Objective-C calls used on macOS.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a thread-local autorelease pool.</summary>
        /// <returns>The pool token.</returns>
        [LibraryImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_autoreleasePoolPush")]
        internal static partial nint AutoreleasePoolPush();

        /// <summary>Releases the thread-local autorelease pool.</summary>
        /// <param name="pool">The pool token.</param>
        [LibraryImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_autoreleasePoolPop")]
        internal static partial void AutoreleasePoolPop(nint pool);

        /// <summary>Finds paths for a Foundation search-path directory.</summary>
        /// <param name="directory">The requested directory.</param>
        /// <param name="domain">The domain mask.</param>
        /// <param name="expandTilde">Whether to expand the home directory.</param>
        /// <returns>A borrowed autoreleased array.</returns>
        [LibraryImport("/System/Library/Frameworks/Foundation.framework/Foundation", EntryPoint = "NSSearchPathForDirectoriesInDomains")]
        internal static partial nint SearchPaths(nuint directory, nuint domain, byte expandTilde);

        /// <summary>Registers an Objective-C selector.</summary>
        /// <param name="name">The selector name.</param>
        /// <returns>The selector.</returns>
        [LibraryImport("/usr/lib/libobjc.A.dylib", EntryPoint = "sel_registerName", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint Selector(string name);

        /// <summary>Reads an array's count.</summary>
        /// <param name="receiver">The array.</param>
        /// <param name="selector">The count selector.</param>
        /// <returns>The element count.</returns>
        [LibraryImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        internal static partial nuint Count(nint receiver, nint selector);

        /// <summary>Reads an array element.</summary>
        /// <param name="receiver">The array.</param>
        /// <param name="selector">The object-at-index selector.</param>
        /// <param name="index">The element index.</param>
        /// <returns>The borrowed element.</returns>
        [LibraryImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        internal static partial nint ObjectAtIndex(nint receiver, nint selector, nuint index);

        /// <summary>Reads an NSString's borrowed UTF-8 representation.</summary>
        /// <param name="receiver">The string.</param>
        /// <param name="selector">The UTF8String selector.</param>
        /// <returns>The borrowed UTF-8 string.</returns>
        [LibraryImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        internal static partial nint Utf8String(nint receiver, nint selector);
    }
}
