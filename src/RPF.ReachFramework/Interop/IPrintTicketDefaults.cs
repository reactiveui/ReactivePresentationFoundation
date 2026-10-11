// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Interop;

/// <summary>Tells the settings a printer starts a job with, for platforms whose printers have no driver that converts print settings.</summary>
internal interface IPrintTicketDefaults
{
    /// <summary>Gets the default settings of a printer.</summary>
    /// <param name="deviceName">The name of the printer.</param>
    /// <param name="baseType">Whether the defaults are those of the user or those of the printer.</param>
    /// <returns>The print ticket with the defaults; null when the print system has no printer of this name.</returns>
    PrintTicket? GetDefaults(string deviceName, BaseDevModeType baseType);

    /// <summary>Determines whether the print system has a printer of a name.</summary>
    /// <param name="deviceName">The name of the printer.</param>
    /// <returns>True when the printer is known; false when the print system has none of this name.</returns>
    bool IsKnown(string deviceName);
}
