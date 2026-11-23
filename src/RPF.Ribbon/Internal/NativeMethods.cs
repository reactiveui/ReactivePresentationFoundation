// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Controls.Ribbon;

/// <summary>Declares the operating system functions the ribbon calls.</summary>
internal static partial class NativeMethods
{
    /// <summary>Plays a system sound of Windows.</summary>
    /// <param name="type">The sound; zero for the default beep.</param>
    /// <returns>True when the sound was queued.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "MessageBeep")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool MessageBeep(uint type);

    /// <summary>Gets the time, in milliseconds, within which a second click of the mouse counts as a double click.</summary>
    /// <returns>The time.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "GetDoubleClickTime")]
    internal static partial int GetDoubleClickTime();
}
