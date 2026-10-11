// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing.Spooling;

namespace System.Printing.Interop;

#nullable disable annotations

/// <content>The complete assembly reads the defaults of a printer from the print system of the machine.</content>
public sealed partial class PrintTicketConverter
{
    /// <summary>Gets the defaults of the printers of the print system in use.</summary>
    /// <returns>The source of the defaults.</returns>
    private static partial IPrintTicketDefaults CreateDefaults() => new SpoolerPrintTicketDefaults(PrintSpooler.Current);
}
