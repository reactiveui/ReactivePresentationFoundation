// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the keyboard layout calls the window backend makes; signatures follow Microsoft Learn.</summary>
internal static partial class UnsafeNativeMethods
{
    /// <summary>Gets the keyboard layout of a thread.</summary>
    /// <param name="thread">The thread; zero for the calling thread.</param>
    /// <returns>The handle of the layout.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetKeyboardLayout")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetKeyboardLayout(uint thread);

    /// <summary>Lists the keyboard layouts the user can switch between.</summary>
    /// <param name="count">The number of handles the buffer holds.</param>
    /// <param name="layouts">The first handle of the buffer that receives them.</param>
    /// <returns>The number of layouts.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetKeyboardLayoutList")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetKeyboardLayoutList(int count, ref nint layouts);

    /// <summary>Switches the keyboard layout of the calling thread.</summary>
    /// <param name="layout">The handle of the layout.</param>
    /// <param name="flags">The KLF_ flags.</param>
    /// <returns>The handle of the layout that was active, or zero on failure.</returns>
    [LibraryImport("user32.dll", EntryPoint = "ActivateKeyboardLayout")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint ActivateKeyboardLayout(nint layout, uint flags);
}
