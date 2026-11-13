// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling;

/// <summary>The Win32 error codes a spooler reports, on every platform, so that the print system exceptions carry the codes WPF reports.</summary>
internal static class PrintSpoolerError
{
    /// <summary>The caller may not do this with the access it asked for.</summary>
    internal const int AccessDenied = 5;

    /// <summary>The spooler cannot do this.</summary>
    internal const int NotSupported = 50;

    /// <summary>The print job was canceled while it was written.</summary>
    internal const int PrintCancelled = 63;

    /// <summary>A value is not usable.</summary>
    internal const int InvalidParameter = 87;

    /// <summary>No default print queue is set.</summary>
    internal const int FileNotFound = 2;

    /// <summary>The print server cannot be reached.</summary>
    internal const int ServerUnavailable = 1722;

    /// <summary>The port is unknown.</summary>
    internal const int UnknownPort = 1796;

    /// <summary>The printer driver is unknown.</summary>
    internal const int UnknownPrinterDriver = 1797;

    /// <summary>No print queue has this name.</summary>
    internal const int InvalidPrinterName = 1801;

    /// <summary>The print queue was removed while it was open.</summary>
    internal const int PrinterDeleted = 1905;

    /// <summary>A print queue with this name exists.</summary>
    internal const int PrinterAlreadyExists = 1802;
}
