// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Interop;

/// <summary>
/// Converts print settings without a printer driver, over the public part of the DEVMODE. The settings a conversion does not state
/// come from the defaults of the printer when the print system knows them, else they stay unset.
/// </summary>
/// <param name="deviceName">The name of the printer the settings are for.</param>
/// <param name="defaults">Where the defaults of the printer come from; null when there are none.</param>
internal sealed class ManagedPrintTicketProvider(string deviceName, IPrintTicketDefaults? defaults) : IPrintTicketProvider
{
    /// <inheritdoc/>
    public PrintTicket ConvertDevModeToPrintTicket(byte[] devMode, PrintTicketScope scope)
    {
        var ticket = DevModeTicketConverter.ToPrintTicket(new(devMode), scope);
        if (defaults?.GetDefaults(deviceName, BaseDevModeType.UserDefault) is not { } baseline)
        {
            return ticket;
        }

        // The defaults pass through a DEVMODE, which keeps only the settings of the scope.
        var baseData = DevMode.Create(deviceName);
        DevModeTicketConverter.Apply(baseline, baseData, PrintTicketScope.JobScope);
        FillMissing(ticket, DevModeTicketConverter.ToPrintTicket(baseData, scope));
        return ticket;
    }

    /// <inheritdoc/>
    public byte[] ConvertPrintTicketToDevMode(PrintTicket printTicket, BaseDevModeType baseType, PrintTicketScope scope)
    {
        var devMode = DevMode.Create(deviceName);
        if (defaults?.GetDefaults(deviceName, baseType) is { } baseline)
        {
            DevModeTicketConverter.Apply(baseline, devMode, scope);
        }

        DevModeTicketConverter.Apply(printTicket, devMode, scope);
        return devMode.Data;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
    }

    /// <summary>Copies the job settings of a print ticket into another where the other has none.</summary>
    /// <param name="ticket">The print ticket that receives the settings.</param>
    /// <param name="source">The print ticket the settings come from.</param>
    private static void FillMissing(PrintTicket ticket, PrintTicket source)
    {
        ticket.Collation ??= source.Collation;
        ticket.CopyCount ??= source.CopyCount;
        ticket.DeviceFontSubstitution ??= source.DeviceFontSubstitution;
        ticket.Duplexing ??= source.Duplexing;
        ticket.InputBin ??= source.InputBin;
        ticket.OutputColor ??= source.OutputColor;
        ticket.OutputQuality ??= source.OutputQuality;
        ticket.PageBorderless ??= source.PageBorderless;
        FillMissingPage(ticket, source);
    }

    /// <summary>Copies the page settings of a print ticket into another where the other has none.</summary>
    /// <param name="ticket">The print ticket that receives the settings.</param>
    /// <param name="source">The print ticket the settings come from.</param>
    private static void FillMissingPage(PrintTicket ticket, PrintTicket source)
    {
        ticket.PageMediaSize ??= source.PageMediaSize;
        ticket.PageMediaType ??= source.PageMediaType;
        ticket.PageOrder ??= source.PageOrder;
        ticket.PageOrientation ??= source.PageOrientation;
        ticket.PageResolution ??= source.PageResolution;
        ticket.PageScalingFactor ??= source.PageScalingFactor;
        FillMissingSheet(ticket, source);
    }

    /// <summary>Copies the sheet settings of a print ticket into another where the other has none.</summary>
    /// <param name="ticket">The print ticket that receives the settings.</param>
    /// <param name="source">The print ticket the settings come from.</param>
    private static void FillMissingSheet(PrintTicket ticket, PrintTicket source)
    {
        ticket.PagesPerSheet ??= source.PagesPerSheet;
        ticket.PagesPerSheetDirection ??= source.PagesPerSheetDirection;
        ticket.PhotoPrintingIntent ??= source.PhotoPrintingIntent;
        ticket.Stapling ??= source.Stapling;
        ticket.TrueTypeFontMode ??= source.TrueTypeFontMode;
    }
}
