// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Printing.Spooling.WinSpool;

/// <summary>Reads and changes the values of a print queue as the Windows spooler holds them.</summary>
internal static class WinSpoolPrinterValues
{
    /// <summary>The attribute of a shared printer.</summary>
    private const uint SharedAttribute = (uint)PrintQueueAttributes.Shared;

    /// <summary>The functions that read the values, by name.</summary>
    private static readonly Dictionary<string, Func<WinPrinterInfo, string, object?>> Readers = CreateReaders();

    /// <summary>The functions that change the values, by name.</summary>
    private static readonly Dictionary<string, Func<WinPrinterInfo, object?, WinPrinterInfo>> Writers = CreateWriters();

    /// <summary>Reads a value of a print queue.</summary>
    /// <param name="printer">The values of the printer.</param>
    /// <param name="name">The name of the value.</param>
    /// <param name="serverName">The name of the server the queue was opened on.</param>
    /// <returns>The value.</returns>
    /// <exception cref="Win32Exception">The name is no value of a print queue.</exception>
    internal static object? Read(WinPrinterInfo printer, string name, string serverName) =>
        Readers.TryGetValue(name, out var reader) ? reader(printer, serverName) : throw new Win32Exception(PrintSpoolerError.InvalidParameter);

    /// <summary>Creates the values of a printer with one value changed.</summary>
    /// <param name="printer">The values of the printer.</param>
    /// <param name="name">The name of the value.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The changed values; null when the spooler has no such setting.</returns>
    internal static WinPrinterInfo? With(WinPrinterInfo printer, string name, object? value) =>
        Writers.TryGetValue(name, out var writer) ? writer(printer, value) : null;

    /// <summary>Creates the functions that read the values.</summary>
    /// <returns>The functions, by name.</returns>
    private static Dictionary<string, Func<WinPrinterInfo, string, object?>> CreateReaders()
    {
        Dictionary<string, Func<WinPrinterInfo, string, object?>> readers = [with(StringComparer.Ordinal)];
        readers[PrintQueueValueNames.Name] = static (printer, _) => printer.PrinterName;
        readers[PrintQueueValueNames.ShareName] = static (printer, _) => (printer.Attributes & SharedAttribute) != 0 ? printer.ShareName : null;
        readers[PrintQueueValueNames.Comment] = static (printer, _) => printer.Comment;
        readers[PrintQueueValueNames.Location] = static (printer, _) => printer.Location;
        readers[PrintQueueValueNames.Description] = static (printer, _) => string.Join(',', printer.PrinterName, printer.DriverName, printer.Location);
        readers[PrintQueueValueNames.Priority] = static (printer, _) => printer.Priority;
        readers[PrintQueueValueNames.DefaultPriority] = static (printer, _) => printer.DefaultPriority;
        readers[PrintQueueValueNames.StartTimeOfDay] = static (printer, _) => printer.StartTime;
        readers[PrintQueueValueNames.UntilTimeOfDay] = static (printer, _) => printer.UntilTime;
        readers[PrintQueueValueNames.AveragePagesPerMinute] = static (printer, _) => printer.AveragePagesPerMinute;
        readers[PrintQueueValueNames.NumberOfJobs] = static (printer, _) => printer.Jobs;
        readers[PrintQueueValueNames.QueueAttributes] = static (printer, _) => (PrintQueueAttributes)printer.Attributes;
        readers[PrintQueueValueNames.QueueDriver] = static (printer, _) => printer.DriverName;
        readers[PrintQueueValueNames.QueuePort] = static (printer, _) => printer.PortName;
        readers[PrintQueueValueNames.QueuePrintProcessor] = static (printer, _) => printer.PrintProcessor;
        readers[PrintQueueValueNames.SeparatorFile] = static (printer, _) => printer.SeparatorFile;
        readers[PrintQueueValueNames.HostingPrintServer] = static (printer, serverName) => string.IsNullOrEmpty(printer.ServerName) ? serverName : printer.ServerName;
        readers[PrintQueueValueNames.QueueStatus] = static (printer, _) => (PrintQueueStatus)printer.Status;
        return readers;
    }

    /// <summary>Creates the functions that change the values.</summary>
    /// <returns>The functions, by name.</returns>
    private static Dictionary<string, Func<WinPrinterInfo, object?, WinPrinterInfo>> CreateWriters()
    {
        Dictionary<string, Func<WinPrinterInfo, object?, WinPrinterInfo>> writers = [with(StringComparer.Ordinal)];
        writers[PrintQueueValueNames.ShareName] = static (printer, value) => Share(printer, value as string);
        writers[PrintQueueValueNames.Comment] = static (printer, value) => printer with { Comment = value as string };
        writers[PrintQueueValueNames.Location] = static (printer, value) => printer with { Location = value as string };
        writers[PrintQueueValueNames.Priority] = static (printer, value) => printer with { Priority = Number(value, printer.Priority) };
        writers[PrintQueueValueNames.DefaultPriority] = static (printer, value) => printer with { DefaultPriority = Number(value, printer.DefaultPriority) };
        writers[PrintQueueValueNames.StartTimeOfDay] = static (printer, value) => printer with { StartTime = Number(value, printer.StartTime) };
        writers[PrintQueueValueNames.UntilTimeOfDay] = static (printer, value) => printer with { UntilTime = Number(value, printer.UntilTime) };
        writers[PrintQueueValueNames.QueueAttributes] = static (printer, value) =>
            printer with { Attributes = value is PrintQueueAttributes attributes ? (uint)attributes : printer.Attributes };
        writers[PrintQueueValueNames.QueueDriver] = static (printer, value) => printer with { DriverName = value as string ?? printer.DriverName };
        writers[PrintQueueValueNames.QueuePort] = static (printer, value) => printer with { PortName = value as string ?? printer.PortName };
        writers[PrintQueueValueNames.QueuePrintProcessor] = static (printer, value) => printer with { PrintProcessor = value as string ?? printer.PrintProcessor };
        writers[PrintQueueValueNames.SeparatorFile] = static (printer, value) => printer with { SeparatorFile = value as string };
        return writers;
    }

    /// <summary>Shares a printer under a name, or stops sharing it.</summary>
    /// <param name="printer">The values of the printer.</param>
    /// <param name="shareName">The name to share the printer under; null or empty to stop sharing it.</param>
    /// <returns>The changed values.</returns>
    private static WinPrinterInfo Share(WinPrinterInfo printer, string? shareName) =>
        string.IsNullOrEmpty(shareName)
            ? printer with { ShareName = null, Attributes = printer.Attributes & ~SharedAttribute }
            : printer with { ShareName = shareName, Attributes = printer.Attributes | SharedAttribute };

    /// <summary>Reads a number from a value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fallback">The number to keep when the value is none.</param>
    /// <returns>The number.</returns>
    private static int Number(object? value, int fallback) => value is int number ? number : fallback;
}
