// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Native weak-reference operations for the test observer.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Registers a finalization observer without retaining the object.</summary>
        /// <param name="instance">The borrowed object.</param>
        /// <param name="notify">The rooted callback.</param>
        /// <param name="data">The callback data.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_weak_ref")]
        internal static partial void RdpWeakRef(nint instance, nint notify, nint data);

        /// <summary>Removes a registered finalization observer.</summary>
        /// <param name="instance">The borrowed object.</param>
        /// <param name="notify">The rooted callback.</param>
        /// <param name="data">The callback data.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_weak_unref")]
        internal static partial void RdpWeakUnref(nint instance, nint notify, nint data);
    }
}
