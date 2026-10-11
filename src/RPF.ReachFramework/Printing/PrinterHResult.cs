// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintSystemExceptions/PrintSystemException.cs.
namespace System.Printing;

/// <summary>Composes and decomposes the HRESULT values carried by the print system exceptions.</summary>
internal static class PrinterHResult
{
    /// <summary>The Win32 code of the generic print system failure (ERROR_INVALID_PRINTER_NAME).</summary>
    internal const int PrintSystemGenericError = 1801;

    /// <summary>The Win32 code of a canceled print operation (ERROR_CANCELLED).</summary>
    internal const int PrintingCancelledGenericError = 1223;

    /// <summary>The Win32 facility number.</summary>
    internal const int Win32Facility = 7;

    /// <summary>The severity bit of a failure HRESULT.</summary>
    private const int SeverityBit = unchecked((int)0x8000_0000);

    /// <summary>The number of bits the facility is shifted by inside an HRESULT.</summary>
    private const int FacilityShift = 16;

    /// <summary>The mask that selects the facility after shifting.</summary>
    private const int FacilityMask = 0x1FFF;

    /// <summary>The mask that selects the code of an HRESULT.</summary>
    private const int CodeMask = 0xFFFF;

    /// <summary>Gets the HRESULT WPF reports for the generic print system failure.</summary>
    internal static int GenericError => HResultFromWin32(PrintSystemGenericError);

    /// <summary>Gets the HRESULT WPF reports for a canceled print operation.</summary>
    internal static int CancelledError => HResultFromWin32(PrintingCancelledGenericError);

    /// <summary>Maps a Win32 error code to the HRESULT WPF reports for it.</summary>
    /// <param name="win32ErrorCode">The Win32 error code, or a value that already is an HRESULT.</param>
    /// <returns>The HRESULT.</returns>
    /// <remarks>
    /// WPF keeps only the severity bit of the Win32 code, so every positive code maps to 0x80070000. The value is observable
    /// through <see cref="Exception.HResult"/> and is preserved for parity.
    /// </remarks>
    internal static int HResultFromWin32(int win32ErrorCode) =>
        win32ErrorCode <= 0 ? win32ErrorCode : (win32ErrorCode & SeverityBit) | (Win32Facility << FacilityShift) | SeverityBit;

    /// <summary>Gets the code part of an HRESULT.</summary>
    /// <param name="errorCode">The HRESULT.</param>
    /// <returns>The low sixteen bits.</returns>
    internal static int HResultCode(int errorCode) => errorCode & CodeMask;

    /// <summary>Gets the facility part of an HRESULT.</summary>
    /// <param name="errorCode">The HRESULT.</param>
    /// <returns>The facility number.</returns>
    internal static int HResultFacility(int errorCode) => (errorCode >> FacilityShift) & FacilityMask;
}
