// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.ImagingPacked.Benchmarks;

/// <summary>Owns the benchmark thread's initialized COM apartment.</summary>
[SupportedOSPlatform("windows")]
internal static partial class NativeMethods
{
    /// <summary>Initializes the current thread as a COM multithreaded apartment.</summary>
    /// <param name="reserved">Reserved null pointer.</param>
    /// <param name="flags">Apartment flags.</param>
    /// <returns>The native HRESULT.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("ole32.dll", EntryPoint = "CoInitializeEx")]
    internal static partial int Initialize(nint reserved, uint flags);

    /// <summary>Releases the thread's COM initialization reference.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("ole32.dll", EntryPoint = "CoUninitialize")]
    internal static partial void Uninitialize();
}
