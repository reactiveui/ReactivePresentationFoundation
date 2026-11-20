// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Validation.AtSpiTreeProbe;

/// <summary>Finds a named accessible tree through a separate AT-SPI client process.</summary>
internal static partial class Program
{
    /// <summary>Bounds the time spent waiting for the GTK bridge to register.</summary>
    private const int Attempts = 40;

    /// <summary>Limits recursion through the desktop accessibility hierarchy.</summary>
    private const int MaximumDepth = 16;

    /// <summary>The retry delay in milliseconds.</summary>
    private const int RetryMilliseconds = 100;

    /// <summary>The exit code for an invalid invocation or failed initialization.</summary>
    private const int InitializationFailure = 2;

    /// <summary>The maximum number of expected names supplied by the test.</summary>
    private const int MaximumArguments = 2;

    /// <summary>The exit code when the expected tree never appears.</summary>
    private const int ExpectedTreeMissing = 3;

    /// <summary>Runs the independent client.</summary>
    /// <param name="args">The expected accessible name and an optional name that must be absent.</param>
    /// <returns>Zero if a matching tree was found.</returns>
    private static int Main(string[] args)
    {
        if (args.Length is < 1 or > MaximumArguments || NativeMethods.Initialize() != 0)
        {
            return InitializationFailure;
        }

        try
        {
            for (var attempt = 0; attempt < Attempts; attempt++)
            {
                var desktop = NativeMethods.Desktop(0);
                if (desktop != 0)
                {
                    try
                    {
                        if (Find(desktop, args[0], 0))
                        {
                            return args.Length == 1 || Find(desktop, args[1], 0) ? 0 : 1;
                        }
                    }
                    finally
                    {
                        NativeMethods.Unref(desktop);
                    }
                }

                Thread.Sleep(RetryMilliseconds);
            }

            return ExpectedTreeMissing;
        }
        finally
        {
            _ = NativeMethods.Shutdown();
        }
    }

    /// <summary>Searches accessible children for the expected tree name.</summary>
    /// <param name="node">The borrowed accessible object.</param>
    /// <param name="expected">The expected localized name.</param>
    /// <param name="depth">The current traversal depth.</param>
    /// <returns>Whether the named tree was found.</returns>
    private static unsafe bool Find(nint node, string expected, int depth)
    {
        if (depth > MaximumDepth)
        {
            return false;
        }

        var name = ReadText(node, &NativeMethods.Name);
        if (name == expected)
        {
            var role = ReadText(node, &NativeMethods.RoleName);
            if (role is "tree" or "tree table")
            {
                return true;
            }
        }

        nint error = 0;
        var count = NativeMethods.ChildCount(node, &error);
        ThrowIfError(error);
        for (var index = 0; index < count; index++)
        {
            error = 0;
            var child = NativeMethods.Child(node, index, &error);
            ThrowIfError(error);
            if (child == 0)
            {
                continue;
            }

            try
            {
                if (Find(child, expected, depth + 1))
                {
                    return true;
                }
            }
            finally
            {
                NativeMethods.Unref(child);
            }
        }

        return false;
    }

    /// <summary>Reads and releases an AT-SPI string.</summary>
    /// <param name="node">The borrowed accessible object.</param>
    /// <param name="read">The AT-SPI reader.</param>
    /// <returns>The decoded string, if available.</returns>
    private static unsafe string? ReadText(nint node, delegate*<nint, nint*, nint> read)
    {
        nint error = 0;
        var value = read(node, &error);
        try
        {
            ThrowIfError(error);
            return Marshal.PtrToStringUTF8(value);
        }
        finally
        {
            NativeMethods.Free(value);
        }
    }

    /// <summary>Rejects and releases a returned GLib error.</summary>
    /// <param name="error">The optional error.</param>
    private static void ThrowIfError(nint error)
    {
        if (error == 0)
        {
            return;
        }

        NativeMethods.FreeError(error);
        throw new InvalidOperationException("An AT-SPI query failed.");
    }

    /// <summary>Declares the AT-SPI and GLib client ABI.</summary>
    private static unsafe partial class NativeMethods
    {
        /// <summary>Starts the AT-SPI client.</summary>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_init")]
        internal static partial int Initialize();

        /// <summary>Stops the AT-SPI client.</summary>
        /// <returns>The shutdown status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_exit")]
        internal static partial int Shutdown();

        /// <summary>Gets the accessible desktop.</summary>
        /// <param name="index">The desktop index.</param>
        /// <returns>An owned accessible object.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_get_desktop")]
        internal static partial nint Desktop(int index);

        /// <summary>Gets an accessible name.</summary>
        /// <param name="node">The accessible object.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>An allocated UTF-8 string.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_name")]
        internal static partial nint Name(nint node, nint* error);

        /// <summary>Gets an accessible role name.</summary>
        /// <param name="node">The accessible object.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>An allocated UTF-8 string.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_role_name")]
        internal static partial nint RoleName(nint node, nint* error);

        /// <summary>Gets the number of accessible children.</summary>
        /// <param name="node">The accessible object.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>The child count.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_child_count")]
        internal static partial int ChildCount(nint node, nint* error);

        /// <summary>Gets one accessible child.</summary>
        /// <param name="node">The accessible object.</param>
        /// <param name="index">The child index.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>An owned child, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_child_at_index")]
        internal static partial nint Child(nint node, int index, nint* error);

        /// <summary>Releases an accessible object.</summary>
        /// <param name="value">The owned object.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_unref")]
        internal static partial void Unref(nint value);

        /// <summary>Releases a GLib allocation.</summary>
        /// <param name="value">The allocation.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_free")]
        internal static partial void Free(nint value);

        /// <summary>Releases a GLib error.</summary>
        /// <param name="error">The error.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_error_free")]
        internal static partial void FreeError(nint error);
    }
}
