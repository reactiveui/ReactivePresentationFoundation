// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Controls.Ribbon;

/// <summary>Declares the operating system functions the ribbon calls.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the window that has the mouse capture of Windows.</summary>
    /// <returns>The window handle, or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "GetCapture")]
    internal static partial IntPtr GetCapture();
}
