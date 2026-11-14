// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Printing.Interop;
using System.Printing.Spooling.Schema;
using System.Runtime.InteropServices;
using System.Xml;

namespace System.Printing.Spooling.WinSpool;

/// <summary>A print queue of the Windows spooler.</summary>
internal sealed class WinSpoolPrintQueue : IPrintSpoolerQueue
{
    /// <summary>The command that pauses a printer.</summary>
    private const uint PausePrinter = 1;

    /// <summary>The command that resumes a printer.</summary>
    private const uint ResumePrinter = 2;

    /// <summary>The command that removes the jobs of a printer.</summary>
    private const uint PurgePrinter = 3;

    /// <summary>The command that pauses a job.</summary>
    private const uint PauseJob = 1;

    /// <summary>The command that resumes a job.</summary>
    private const uint ResumeJob = 2;

    /// <summary>The command that restarts a job.</summary>
    private const uint RestartJob = 4;

    /// <summary>The command that removes a job.</summary>
    private const uint DeleteJob = 5;

    /// <summary>How long values read from the spooler are used before they are read again.</summary>
    private static readonly TimeSpan Freshness = TimeSpan.FromSeconds(1);

    /// <summary>Stores the spooler.</summary>
    private readonly WinSpoolPrintSpooler _spooler;

    /// <summary>Stores the name the queue was opened with, which includes the server for a queue of another machine.</summary>
    private readonly string _name;

    /// <summary>Stores the name of the server the queue was opened on.</summary>
    private readonly string _serverName;

    /// <summary>Stores the handle of the printer.</summary>
    private readonly SafeHandle _handle;

    /// <summary>Stores the values of the printer and when they were read.</summary>
    private (WinPrinterInfo Info, DateTimeOffset Read)? _printer;

    /// <summary>Stores the values of the job read last and when they were read.</summary>
    private (WinJobInfo Info, DateTimeOffset Read)? _job;

    /// <summary>Stores what the driver says the device can do.</summary>
    private PrintDeviceDescription? _device;

    /// <summary>Stores whether the driver takes XPS documents.</summary>
    private bool? _isXpsDevice;

    /// <summary>Initializes a new instance of the <see cref="WinSpoolPrintQueue"/> class.</summary>
    /// <param name="spooler">The spooler.</param>
    /// <param name="name">The name the queue was opened with.</param>
    /// <param name="serverName">The name of the server the queue was opened on.</param>
    /// <param name="handle">The handle of the printer, which the queue releases.</param>
    internal WinSpoolPrintQueue(WinSpoolPrintSpooler spooler, string name, string serverName, SafeHandle handle)
    {
        _spooler = spooler;
        _name = name;
        _serverName = serverName;
        _handle = handle;
    }

    /// <inheritdoc/>
    public bool IsXpsDevice => _isXpsDevice ??= _spooler.Api.IsXpsDriver(_handle);

    /// <inheritdoc/>
    public PrintPageDocumentFormat PageDocumentFormat => PrintPageDocumentFormat.Xps;

    /// <inheritdoc/>
    public void Refresh()
    {
        _printer = null;
        _job = null;
        _device = null;
    }

    /// <inheritdoc/>
    public object? GetValue(string name)
    {
        if (string.Equals(name, PrintQueueValueNames.UserPrintTicket, StringComparison.Ordinal) && _spooler.GetUserTicket(_name) is { } userTicket)
        {
            return userTicket;
        }

        var printer = ReadPrinter();
        var isTicket = string.Equals(name, PrintQueueValueNames.DefaultPrintTicket, StringComparison.Ordinal)
            || string.Equals(name, PrintQueueValueNames.UserPrintTicket, StringComparison.Ordinal);
        return isTicket ? ReadDefaultTicket(printer) : WinSpoolPrinterValues.Read(printer, name, _serverName);
    }

    /// <inheritdoc/>
    public void SetValue(string name, object? value)
    {
        if (string.Equals(name, PrintQueueValueNames.UserPrintTicket, StringComparison.Ordinal))
        {
            _spooler.SetUserTicket(_name, value as PrintTicket);
            return;
        }

        var printer = ReadPrinter();
        var changed = string.Equals(name, PrintQueueValueNames.DefaultPrintTicket, StringComparison.Ordinal)
            ? WithDefaultTicket(printer, value as PrintTicket)
            : WinSpoolPrinterValues.With(printer, name, value);
        _spooler.Api.SetPrinter(_handle, changed ?? throw new Win32Exception(PrintSpoolerError.NotSupported));
        Refresh();
    }

    /// <inheritdoc/>
    public void Control(PrintQueueCommand command)
    {
        var printerCommand = command switch
        {
            PrintQueueCommand.Pause => PausePrinter,
            PrintQueueCommand.Resume => ResumePrinter,
            _ => PurgePrinter,
        };
        _spooler.Api.ControlPrinter(_handle, printerCommand);
        _printer = null;
    }

    /// <inheritdoc/>
    public IPrintSpoolerJobWriter StartJob(string name, PrintTicket? ticket, bool fastCopy)
    {
        byte[] ticketMarkup = [];
        if (ticket is not null)
        {
            using var markup = ticket.GetXmlStream();
            ticketMarkup = markup.ToArray();
        }

        var document = _spooler.Api.StartXpsDocument(ReadPrinter().PrinterName, name, ticketMarkup);
        _printer = null;
        return new WinSpoolJobWriter(document);
    }

    /// <inheritdoc/>
    public IReadOnlyList<int> GetJobIdentifiers()
    {
        List<int> identifiers = [];
        foreach (var job in _spooler.Api.EnumJobs(_handle))
        {
            identifiers.Add(job.JobIdentifier);
        }

        return identifiers;
    }

    /// <inheritdoc/>
    public object? GetJobValue(int jobIdentifier, string name) => WinSpoolJobValues.Read(ReadJob(jobIdentifier), name);

    /// <inheritdoc/>
    public void ControlJob(int jobIdentifier, PrintJobCommand command)
    {
        var jobCommand = command switch
        {
            PrintJobCommand.Pause => PauseJob,
            PrintJobCommand.Resume => ResumeJob,
            PrintJobCommand.Restart => RestartJob,
            _ => DeleteJob,
        };
        _spooler.Api.ControlJob(_handle, jobIdentifier, jobCommand);
        _job = null;
    }

    /// <inheritdoc/>
    public MemoryStream GetPrintCapabilities(Stream? printTicket)
    {
        try
        {
            return PrintCapabilitiesMarkup.Write(ReadDevice(), printTicket);
        }
        catch (XmlException)
        {
            throw new Win32Exception(PrintSpoolerError.InvalidParameter);
        }
    }

    /// <inheritdoc/>
    public MemoryStream MergeAndValidatePrintTicket(Stream basePrintTicket, Stream? deltaPrintTicket, PrintTicketScope scope, out ConflictStatus conflictStatus)
    {
        try
        {
            return PrintTicketValidator.MergeAndValidate(ReadDevice(), basePrintTicket, deltaPrintTicket, scope, out conflictStatus);
        }
        catch (XmlException)
        {
            throw new Win32Exception(PrintSpoolerError.InvalidParameter);
        }
    }

    /// <inheritdoc/>
    public bool Delete()
    {
        _spooler.Api.DeletePrinter(_handle);
        return true;
    }

    /// <inheritdoc/>
    public void Dispose() => _handle.Dispose();

    /// <summary>Creates the values of a printer with the settings of a print ticket as its default settings.</summary>
    /// <param name="printer">The values of the printer.</param>
    /// <param name="ticket">The print ticket; null leaves the settings as they are.</param>
    /// <returns>The changed values.</returns>
    private static WinPrinterInfo WithDefaultTicket(WinPrinterInfo printer, PrintTicket? ticket)
    {
        if (ticket is null)
        {
            return printer;
        }

        var devMode = printer.DevMode is { Length: >= DevMode.PublicSize } current ? new DevMode([.. current]) : DevMode.Create(printer.PrinterName);
        DevModeTicketConverter.Apply(ticket, devMode, PrintTicketScope.JobScope);
        return printer with { DevMode = devMode.Data };
    }

    /// <summary>Reads the default settings of a printer; null when the spooler gave none that can be read.</summary>
    /// <param name="printer">The values of the printer.</param>
    /// <returns>The settings.</returns>
    private static DevMode? ReadDevMode(WinPrinterInfo printer) => printer.DevMode is { Length: >= DevMode.PublicSize } data ? new(data) : null;

    /// <summary>Reads the values of the printer, unless they were read a moment ago.</summary>
    /// <returns>The values.</returns>
    private WinPrinterInfo ReadPrinter()
    {
        var now = _spooler.Clock.GetUtcNow();
        if (_printer is { } known && now - known.Read < Freshness)
        {
            return known.Info;
        }

        var info = _spooler.Api.GetPrinter(_handle);
        _printer = (info, now);
        return info;
    }

    /// <summary>Reads the values of a job, unless they were read a moment ago.</summary>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <returns>The values.</returns>
    private WinJobInfo ReadJob(int jobIdentifier)
    {
        var now = _spooler.Clock.GetUtcNow();
        if (_job is { } known && known.Info.JobIdentifier == jobIdentifier && now - known.Read < Freshness)
        {
            return known.Info;
        }

        var info = _spooler.Api.GetJob(_handle, jobIdentifier);
        _job = (info, now);
        return info;
    }

    /// <summary>Asks the driver what the device can do, once until the queue is refreshed.</summary>
    /// <returns>The description of the device.</returns>
    private PrintDeviceDescription ReadDevice()
    {
        if (_device is not null)
        {
            return _device;
        }

        var printer = ReadPrinter();
        var capabilities = _spooler.Api.GetDeviceCapabilities(printer.PrinterName, printer.PortName, printer.DevMode);
        _device = WinSpoolDeviceReader.Read(capabilities, ReadDevMode(printer));
        return _device;
    }

    /// <summary>Reads the default print ticket: the default settings of the printer, completed with what the device can do.</summary>
    /// <param name="printer">The values of the printer.</param>
    /// <returns>The print ticket.</returns>
    private PrintTicket ReadDefaultTicket(WinPrinterInfo printer)
    {
        var settings = ReadDevMode(printer) is { } devMode ? DevModeTicketConverter.ToPrintTicket(devMode, PrintTicketScope.JobScope) : new PrintTicket();
        using var defaults = settings.GetXmlStream();
        using var complete = PrintTicketValidator.MergeAndValidate(ReadDevice(), defaults, null, PrintTicketScope.JobScope, out _);
        return new(complete);
    }
}
