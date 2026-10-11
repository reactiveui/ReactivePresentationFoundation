// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the calls that the hosting of ActiveX controls makes; signatures follow Microsoft Learn.</summary>
internal static partial class UnsafeNativeMethods
{
    /// <summary>Puts an embedded object into the running state.</summary>
    /// <param name="unknown">The <c>IUnknown</c> interface pointer of the object.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "OleRun")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int OleRun(nint unknown);

    /// <summary>Reads a capability of a device context, such as its pixels per logical inch.</summary>
    /// <param name="deviceContext">The device context.</param>
    /// <param name="index">The capability to read.</param>
    /// <returns>The value, or zero on failure.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "GetDeviceCaps")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetDeviceCaps(nint deviceContext, int index);
}
