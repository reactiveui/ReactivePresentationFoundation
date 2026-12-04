// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Printing.Interop;

/// <summary>The print ticket provider functions of the operating system, which convert between Print Schema markup and DEVMODE structures.</summary>
internal interface IPrintTicketNative
{
    /// <summary>Opens a provider bound to a printer.</summary>
    /// <param name="deviceName">The name of the printer.</param>
    /// <param name="maxVersion">The highest version of the Print Schema the caller supports.</param>
    /// <param name="preferredVersion">The version of the Print Schema the caller prefers.</param>
    /// <param name="provider">The handle of the provider when the call succeeds.</param>
    /// <param name="usedVersion">The version of the Print Schema the provider uses.</param>
    /// <returns>The HRESULT of the call.</returns>
    int OpenProvider(string deviceName, int maxVersion, int preferredVersion, out nint provider, out int usedVersion);

    /// <summary>Closes a provider.</summary>
    /// <param name="provider">The handle of the provider.</param>
    void CloseProvider(nint provider);

    /// <summary>Converts a DEVMODE to Print Schema markup.</summary>
    /// <param name="provider">The handle of the provider.</param>
    /// <param name="devMode">The bytes of the DEVMODE, including the private data of the driver.</param>
    /// <param name="scope">The scope of the settings the markup receives.</param>
    /// <param name="printTicketXml">The UTF-8 markup of the print ticket when the call succeeds.</param>
    /// <returns>The HRESULT of the call.</returns>
    int ConvertDevModeToPrintTicket(SafeHandle provider, byte[] devMode, PrintTicketScope scope, out byte[] printTicketXml);

    /// <summary>Converts Print Schema markup to a DEVMODE.</summary>
    /// <param name="provider">The handle of the provider.</param>
    /// <param name="printTicketXml">The UTF-8 markup of the print ticket.</param>
    /// <param name="baseType">The defaults the DEVMODE starts from.</param>
    /// <param name="scope">The scope of the settings the DEVMODE receives.</param>
    /// <param name="devMode">The bytes of the DEVMODE, including the private data of the driver, when the call succeeds.</param>
    /// <param name="errorMessage">The text the provider reports for a markup it rejects; null when it reports none.</param>
    /// <returns>The HRESULT of the call.</returns>
    int ConvertPrintTicketToDevMode(SafeHandle provider, byte[] printTicketXml, BaseDevModeType baseType, PrintTicketScope scope, out byte[] devMode, out string? errorMessage);
}
