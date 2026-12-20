// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Builds expected Unix paths the way the kernel reaches them.</summary>
/// <remarks>
/// A component after a parent traversal through a link lands under the canonical directory, so on macOS a
/// fixture under the temporary folder resolves below /private/var rather than its /var link.
/// </remarks>
internal static partial class PhysicalPath
{
    /// <summary>Resolves an existing Unix path with every symbolic link followed.</summary>
    /// <param name="path">The existing path.</param>
    /// <returns>The canonical path.</returns>
    internal static string Resolve(string path)
    {
        var resolved = NativeMethods.RealPath(path, 0);
        if (resolved == 0)
        {
            throw new IOException($"Could not resolve '{path}'.", new Win32Exception(Marshal.GetLastPInvokeError()));
        }

        try
        {
            return Marshal.PtrToStringUTF8(resolved) ?? throw new IOException($"Could not decode the canonical path of '{path}'.");
        }
        finally
        {
            NativeMethods.Free(resolved);
        }
    }

    /// <summary>Combines child components under the canonical form of an existing directory.</summary>
    /// <param name="directory">The existing directory.</param>
    /// <param name="components">The child components.</param>
    /// <returns>The path below the canonical directory.</returns>
    internal static string Combine(string directory, params string[] components)
    {
        var result = Resolve(directory);
        for (var index = 0; index < components.Length; index++)
        {
            result = Path.Combine(result, components[index]);
        }

        return result;
    }

    /// <summary>Unix path resolution.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Resolves a path into an allocated native buffer.</summary>
        /// <param name="path">The path to resolve.</param>
        /// <param name="buffer">Zero requests an allocated result.</param>
        /// <returns>The allocated result or zero on failure.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "realpath", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial nint RealPath(string path, nint buffer);

        /// <summary>Frees a buffer returned by path resolution.</summary>
        /// <param name="buffer">The native buffer.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "free")]
        internal static partial void Free(nint buffer);
    }
}
