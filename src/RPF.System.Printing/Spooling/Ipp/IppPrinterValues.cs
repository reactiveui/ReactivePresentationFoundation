// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Printing.Spooling.Ipp;

/// <summary>Translates between the attributes of a CUPS printer and the settings of a print queue.</summary>
internal static class IppPrinterValues
{
    /// <summary>The value of the printer state "processing".</summary>
    private const int Processing = 4;

    /// <summary>The value of the printer state "stopped".</summary>
    private const int Stopped = 5;

    /// <summary>The attribute with the description of a printer.</summary>
    private const string Info = "printer-info";

    /// <summary>The attribute with the location of a printer.</summary>
    private const string PrinterLocation = "printer-location";

    /// <summary>The attribute with the make and the model of a printer.</summary>
    private const string MakeAndModel = "printer-make-and-model";

    /// <summary>The attribute with the device a printer prints to.</summary>
    private const string DeviceUri = "device-uri";

    /// <summary>The attribute that tells whether a printer is shared.</summary>
    private const string Shared = "printer-is-shared";

    /// <summary>The readers of the print queue settings, by the name of the setting.</summary>
    private static readonly Dictionary<string, Func<IppGroup, string, object?>> Readers = CreateReaders();

    /// <summary>The printer state reasons that have a print queue status, by the start of their keyword.</summary>
    private static readonly (string Reason, PrintQueueStatus Status)[] Reasons =
    [
        ("media-empty", PrintQueueStatus.PaperOut),
        ("media-needed", PrintQueueStatus.PaperOut),
        ("media-jam", PrintQueueStatus.PaperJam),
        ("toner-low", PrintQueueStatus.TonerLow),
        ("marker-supply-low", PrintQueueStatus.TonerLow),
        ("toner-empty", PrintQueueStatus.NoToner),
        ("marker-supply-empty", PrintQueueStatus.NoToner),
        ("door-open", PrintQueueStatus.DoorOpen),
        ("cover-open", PrintQueueStatus.DoorOpen),
        ("offline", PrintQueueStatus.Offline),
        ("shutdown", PrintQueueStatus.Offline),
        ("paused", PrintQueueStatus.Paused),
        ("output-area-full", PrintQueueStatus.OutputBinFull),
        ("connecting-to-device", PrintQueueStatus.Initializing),
        ("timed-out", PrintQueueStatus.NotAvailable),
        ("other", PrintQueueStatus.Error),
    ];

    /// <summary>Reads a setting of a print queue from the attributes of its printer.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <param name="name">The name of the setting, one of <see cref="PrintQueueValueNames"/>.</param>
    /// <param name="serverName">The name of the print server.</param>
    /// <returns>The value; null for a setting CUPS does not have.</returns>
    /// <exception cref="Win32Exception">The name is no print queue setting.</exception>
    internal static object? Read(IppGroup printer, string name, string serverName) =>
        Readers.TryGetValue(name, out var reader) ? reader(printer, serverName) : throw new Win32Exception(PrintSpoolerError.InvalidParameter);

    /// <summary>Adds a setting of a print queue to the attributes of a request that adds or changes a printer.</summary>
    /// <param name="printer">The printer attributes of the request.</param>
    /// <param name="name">The name of the setting.</param>
    /// <param name="value">The value.</param>
    /// <returns>True when CUPS has the setting.</returns>
    internal static bool AddSetting(IppGroup printer, string name, object? value)
    {
        if (string.Equals(name, PrintQueueValueNames.DefaultPrintTicket, StringComparison.Ordinal))
        {
            IppTicketOptions.AddDefaults(printer, value as PrintTicket);
            return true;
        }

        bool? isShared = name switch
        {
            PrintQueueValueNames.ShareName => value is not null,
            PrintQueueValueNames.QueueAttributes when value is PrintQueueAttributes attributes => (attributes & PrintQueueAttributes.Shared) != 0,
            _ => null,
        };
        if (isShared is { } shared)
        {
            _ = printer.Add(Shared, IppTag.Boolean, shared);
            return true;
        }

        (string? Attribute, IppTag Tag) text = name switch
        {
            PrintQueueValueNames.Comment => (Info, IppTag.Text),
            PrintQueueValueNames.Location => (PrinterLocation, IppTag.Text),
            PrintQueueValueNames.QueuePort => (DeviceUri, IppTag.Uri),
            _ => (null, IppTag.None),
        };
        if (text.Attribute is null)
        {
            return false;
        }

        _ = printer.Add(text.Attribute, text.Tag, value as string ?? string.Empty);
        return true;
    }

    /// <summary>Creates the readers of the print queue settings.</summary>
    /// <returns>The readers, by the name of the setting.</returns>
    private static Dictionary<string, Func<IppGroup, string, object?>> CreateReaders()
    {
        Dictionary<string, Func<IppGroup, string, object?>> readers = [with(StringComparer.Ordinal)];
        readers[PrintQueueValueNames.Name] = static (printer, _) => printer.Find(IppPrintSpooler.PrinterName)?.Text;
        readers[PrintQueueValueNames.ShareName] = static (printer, _) => IsShared(printer) ? printer.Find(IppPrintSpooler.PrinterName)?.Text : null;
        readers[PrintQueueValueNames.Comment] = static (printer, _) => printer.Find(Info)?.Text;
        readers[PrintQueueValueNames.Location] = static (printer, _) => printer.Find(PrinterLocation)?.Text;
        readers[PrintQueueValueNames.Description] = static (printer, _) =>
            string.Join(',', printer.Find(IppPrintSpooler.PrinterName)?.Text, printer.Find(MakeAndModel)?.Text, printer.Find(PrinterLocation)?.Text);
        readers[PrintQueueValueNames.Priority] = static (_, _) => 1;
        readers[PrintQueueValueNames.DefaultPriority] = static (printer, _) => printer.Find("job-priority-default")?.Number ?? 0;
        readers[PrintQueueValueNames.StartTimeOfDay] = static (_, _) => 0;
        readers[PrintQueueValueNames.UntilTimeOfDay] = static (_, _) => 0;
        readers[PrintQueueValueNames.AveragePagesPerMinute] = static (printer, _) => printer.Find("pages-per-minute")?.Number ?? 0;
        readers[PrintQueueValueNames.NumberOfJobs] = static (printer, _) => printer.Find("queued-job-count")?.Number ?? 0;
        readers[PrintQueueValueNames.QueueAttributes] = static (printer, _) => PrintQueueAttributes.Queued | (IsShared(printer) ? PrintQueueAttributes.Shared : PrintQueueAttributes.None);
        readers[PrintQueueValueNames.QueueDriver] = static (printer, _) => printer.Find(MakeAndModel)?.Text;
        readers[PrintQueueValueNames.QueuePort] = static (printer, _) => printer.Find(DeviceUri)?.Text;
        readers[PrintQueueValueNames.QueuePrintProcessor] = static (_, _) => null;
        readers[PrintQueueValueNames.SeparatorFile] = static (_, _) => null;
        readers[PrintQueueValueNames.HostingPrintServer] = static (_, serverName) => serverName;
        readers[PrintQueueValueNames.QueueStatus] = static (printer, _) => ReadStatus(printer);
        return readers;
    }

    /// <summary>Tells whether a printer is shared.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <returns>True when the printer is shared.</returns>
    private static bool IsShared(IppGroup printer) => printer.Find(Shared)?.Flag == true;

    /// <summary>Reads the status of a print queue from the state of its printer and the reasons for it.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <returns>The status.</returns>
    private static PrintQueueStatus ReadStatus(IppGroup printer)
    {
        var state = printer.Find("printer-state")?.Number;
        var status = state switch
        {
            Processing => PrintQueueStatus.Printing,
            Stopped => PrintQueueStatus.Paused,
            _ => PrintQueueStatus.None,
        };
        foreach (var value in printer.Find("printer-state-reasons")?.Values ?? [])
        {
            status |= ReadReason(value as string);
        }

        return status;
    }

    /// <summary>Reads the status one printer state reason stands for.</summary>
    /// <param name="reason">The keyword of the reason, which may end in a severity such as -warning.</param>
    /// <returns>The status; none for a reason without one.</returns>
    private static PrintQueueStatus ReadReason(string? reason)
    {
        foreach (var (keyword, status) in Reasons)
        {
            if (reason?.StartsWith(keyword, StringComparison.Ordinal) == true)
            {
                return status;
            }
        }

        return PrintQueueStatus.None;
    }
}
