// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/MS/Internal/Printing/Configuration/UnsafeNativeMethods.cs.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace System.Printing.Interop;

/// <summary>The functions of <c>prntvpt.dll</c> and the stream function of <c>ole32.dll</c> the print ticket provider of Windows needs.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>The library of the print ticket provider.</summary>
    private const string PrintTicketLibrary = "prntvpt.dll";

    /// <summary>The library of the streams.</summary>
    private const string StreamLibrary = "ole32.dll";

    /// <summary>Opens a print ticket provider for a printer.</summary>
    /// <param name="printerName">The name of the printer.</param>
    /// <param name="maxVersion">The highest version of the Print Schema the caller supports.</param>
    /// <param name="prefVersion">The version of the Print Schema the caller prefers.</param>
    /// <param name="provider">The handle of the provider.</param>
    /// <param name="usedVersion">The version of the Print Schema the provider uses.</param>
    /// <returns>The HRESULT of the call.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(PrintTicketLibrary, EntryPoint = "PTOpenProviderEx", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int PTOpenProviderEx(string printerName, int maxVersion, int prefVersion, out nint provider, out int usedVersion);

    /// <summary>Closes a print ticket provider.</summary>
    /// <param name="provider">The handle of the provider.</param>
    /// <returns>The HRESULT of the call.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(PrintTicketLibrary, EntryPoint = "PTCloseProvider")]
    internal static partial int PTCloseProvider(nint provider);

    /// <summary>Converts a DEVMODE to Print Schema markup.</summary>
    /// <param name="provider">The handle of the provider.</param>
    /// <param name="devModeSize">The size of the DEVMODE in bytes.</param>
    /// <param name="devMode">The DEVMODE.</param>
    /// <param name="scope">The scope of the settings the markup receives.</param>
    /// <param name="printTicket">The stream the markup is written to.</param>
    /// <returns>The HRESULT of the call.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(PrintTicketLibrary, EntryPoint = "PTConvertDevModeToPrintTicket")]
    internal static partial int PTConvertDevModeToPrintTicket(SafeHandle provider, uint devModeSize, byte* devMode, int scope, nint printTicket);

    /// <summary>Converts Print Schema markup to a DEVMODE.</summary>
    /// <param name="provider">The handle of the provider.</param>
    /// <param name="printTicket">The stream the markup is read from.</param>
    /// <param name="baseType">The defaults the DEVMODE starts from.</param>
    /// <param name="scope">The scope of the settings the DEVMODE receives.</param>
    /// <param name="devModeSize">The size of the DEVMODE in bytes.</param>
    /// <param name="devMode">The DEVMODE, which is released with <see cref="PTReleaseMemory"/>.</param>
    /// <param name="errorMessage">The message of the provider as a BSTR, or zero.</param>
    /// <returns>The HRESULT of the call.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(PrintTicketLibrary, EntryPoint = "PTConvertPrintTicketToDevMode")]
    internal static partial int PTConvertPrintTicketToDevMode(SafeHandle provider, nint printTicket, int baseType, int scope, out uint devModeSize, out nint devMode, out nint errorMessage);

    /// <summary>Releases a buffer the provider allocated.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <returns>The HRESULT of the call.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(PrintTicketLibrary, EntryPoint = "PTReleaseMemory")]
    internal static partial int PTReleaseMemory(nint buffer);

    /// <summary>Creates a stream over global memory.</summary>
    /// <param name="memory">The global memory, or zero to allocate it.</param>
    /// <param name="deleteOnRelease">Whether the memory is freed with the stream: one for yes.</param>
    /// <param name="stream">The stream.</param>
    /// <returns>The HRESULT of the call.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(StreamLibrary, EntryPoint = "CreateStreamOnHGlobal")]
    internal static partial int CreateStreamOnHGlobal(nint memory, int deleteOnRelease, out nint stream);
}
