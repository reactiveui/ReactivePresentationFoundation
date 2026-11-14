// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.WinSpool;

/// <summary>The values the Windows spooler keeps for a printer, as its PRINTER_INFO_2 structure holds them.</summary>
/// <param name="ServerName">The name of the server that hosts the printer; null for a printer of this machine.</param>
/// <param name="PrinterName">The name of the printer.</param>
/// <param name="ShareName">The name the printer is shared under; null or empty when it is not shared.</param>
/// <param name="PortName">The ports of the printer, separated by commas.</param>
/// <param name="DriverName">The name of the printer driver.</param>
/// <param name="Comment">The comment.</param>
/// <param name="Location">The location.</param>
/// <param name="DevMode">The default settings of the printer as a DEVMODE; null when the spooler gave none.</param>
/// <param name="SeparatorFile">The file printed between jobs.</param>
/// <param name="PrintProcessor">The name of the print processor.</param>
/// <param name="DataType">The default data type.</param>
/// <param name="Parameters">The default parameters of the print processor.</param>
/// <param name="Attributes">The PRINTER_ATTRIBUTE flags.</param>
/// <param name="Priority">The priority of the printer.</param>
/// <param name="DefaultPriority">The priority jobs get by default.</param>
/// <param name="StartTime">The first minute of the day the printer prints at, in minutes after midnight in universal time.</param>
/// <param name="UntilTime">The last minute of the day the printer prints at.</param>
/// <param name="Status">The PRINTER_STATUS flags.</param>
/// <param name="Jobs">The number of jobs in the queue.</param>
/// <param name="AveragePagesPerMinute">The average number of pages printed per minute.</param>
internal sealed record WinPrinterInfo(
    string? ServerName,
    string PrinterName,
    string? ShareName,
    string? PortName,
    string? DriverName,
    string? Comment,
    string? Location,
    byte[]? DevMode,
    string? SeparatorFile,
    string? PrintProcessor,
    string? DataType,
    string? Parameters,
    uint Attributes,
    int Priority,
    int DefaultPriority,
    int StartTime,
    int UntilTime,
    uint Status,
    int Jobs,
    int AveragePagesPerMinute);
