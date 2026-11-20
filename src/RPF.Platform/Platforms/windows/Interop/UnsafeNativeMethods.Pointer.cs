// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the pointer input calls of the window backend; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Gets the kind of a pointer.</summary>
    /// <param name="pointerId">The identifier of the pointer.</param>
    /// <param name="pointerType">Receives the kind: PT_TOUCH, PT_PEN, PT_MOUSE or PT_TOUCHPAD.</param>
    /// <returns>Non-zero when the call succeeded.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetPointerType")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetPointerType(uint pointerId, uint* pointerType);

    /// <summary>Gets the state of a pen pointer.</summary>
    /// <param name="pointerId">The identifier of the pointer.</param>
    /// <param name="penInfo">Receives the state.</param>
    /// <returns>Non-zero when the call succeeded.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetPointerPenInfo")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetPointerPenInfo(uint pointerId, NativePointerPenInfo* penInfo);

    /// <summary>Gets the state of a touch pointer.</summary>
    /// <param name="pointerId">The identifier of the pointer.</param>
    /// <param name="touchInfo">Receives the state.</param>
    /// <returns>Non-zero when the call succeeded.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetPointerTouchInfo")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetPointerTouchInfo(uint pointerId, NativePointerTouchInfo* touchInfo);
}
