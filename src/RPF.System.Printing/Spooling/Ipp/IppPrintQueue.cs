// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Printing.Spooling.Schema;
using System.Xml;

namespace System.Printing.Spooling.Ipp;

/// <summary>A printer of a CUPS server as a print queue.</summary>
internal sealed class IppPrintQueue : IPrintSpoolerQueue
{
    /// <summary>The name of the attribute that identifies a job.</summary>
    private const string JobId = "job-id";

    /// <summary>How long the attributes of the printer and of a job are remembered, so that reading many values costs one request.</summary>
    private static readonly TimeSpan Freshness = TimeSpan.FromSeconds(1);

    /// <summary>The first bytes of the document formats the print system names for CUPS, with their media types.</summary>
    private static readonly (byte[] Start, string Format)[] Formats =
    [
        ([(byte)'%', (byte)'P', (byte)'D', (byte)'F'], "application/pdf"),
        ([(byte)'%', (byte)'!'], "application/postscript"),
        ([(byte)'P', (byte)'K'], "application/vnd.ms-xpsdocument"),
    ];

    /// <summary>The spooler the queue belongs to.</summary>
    private readonly IppPrintSpooler _spooler;

    /// <summary>The name of the printer.</summary>
    private readonly string _name;

    /// <summary>Stores the attributes of the printer as last read.</summary>
    private IppGroup? _printer;

    /// <summary>Stores when the attributes of the printer were read.</summary>
    private DateTimeOffset _printerRead;

    /// <summary>Stores the attributes of the job last read, with its identifier and the time of the read.</summary>
    private (int Identifier, IppGroup Job, DateTimeOffset Read)? _job;

    /// <summary>Initializes a new instance of the <see cref="IppPrintQueue"/> class.</summary>
    /// <param name="spooler">The spooler the queue belongs to.</param>
    /// <param name="name">The name of the printer.</param>
    internal IppPrintQueue(IppPrintSpooler spooler, string name)
    {
        _spooler = spooler;
        _name = name;
    }

    /// <summary>Gets a value indicating whether the queue takes XPS documents without conversion; a CUPS printer does not.</summary>
    public bool IsXpsDevice => false;

    /// <inheritdoc/>
    public PrintPageDocumentFormat PageDocumentFormat => PrintPageDocumentFormat.Pdf;

    /// <inheritdoc/>
    public void Refresh()
    {
        _printer = null;
        _job = null;
    }

    /// <inheritdoc/>
    public object? GetValue(string name)
    {
        if (string.Equals(name, PrintQueueValueNames.UserPrintTicket, StringComparison.Ordinal) && _spooler.GetUserTicket(_name) is { } userTicket)
        {
            return userTicket;
        }

        var printer = ReadPrinter();
        var isTicket = string.Equals(name, PrintQueueValueNames.DefaultPrintTicket, StringComparison.Ordinal) || string.Equals(name, PrintQueueValueNames.UserPrintTicket, StringComparison.Ordinal);
        return isTicket ? ReadDefaultTicket(printer) : IppPrinterValues.Read(printer, name, _spooler.LocalServerName);
    }

    /// <summary>Changes a setting of the printer; the server refuses a caller that is no administrator. The print ticket of the user is kept for this process only.</summary>
    /// <param name="name">The name of the setting.</param>
    /// <param name="value">The new value.</param>
    /// <exception cref="Win32Exception">CUPS does not have the setting, or the server refuses.</exception>
    public void SetValue(string name, object? value)
    {
        if (string.Equals(name, PrintQueueValueNames.UserPrintTicket, StringComparison.Ordinal))
        {
            _spooler.SetUserTicket(_name, value as PrintTicket);
            return;
        }

        var (request, _) = _spooler.Client.Create(IppOperation.CupsAddModifyPrinter, _name);
        if (!IppPrinterValues.AddSetting(request.AddGroup(IppTag.PrinterGroup), name, value))
        {
            throw new Win32Exception(PrintSpoolerError.NotSupported);
        }

        _ = _spooler.Client.Send(IppClient.AdminPath, request);
        _printer = null;
    }

    /// <inheritdoc/>
    public void Control(PrintQueueCommand command)
    {
        var operation = command switch
        {
            PrintQueueCommand.Pause => IppOperation.PausePrinter,
            PrintQueueCommand.Resume => IppOperation.ResumePrinter,
            _ => IppOperation.PurgeJobs,
        };
        _ = _spooler.Client.Send(IppClient.AdminPath, _spooler.Client.Create(operation, _name).Request);
        _printer = null;
    }

    /// <inheritdoc/>
    public IPrintSpoolerJobWriter StartJob(string name, PrintTicket? ticket, bool fastCopy)
    {
        var (request, operation) = _spooler.Client.Create(IppOperation.CreateJob, _name);
        _ = operation.Add("job-name", IppTag.Name, name);
        IppTicketOptions.Add(request.AddGroup(IppTag.JobGroup), ticket);
        var response = _spooler.Client.Send(IppClient.PrinterPath(_name), request);
        var identifier = response.Find(IppTag.JobGroup)?.Find(JobId)?.Number ?? throw new Win32Exception(PrintSpoolerError.InvalidParameter);
        _printer = null;
        return new IppJobWriter(this, identifier);
    }

    /// <inheritdoc/>
    public IReadOnlyList<int> GetJobIdentifiers()
    {
        var (request, operation) = _spooler.Client.Create(IppOperation.GetJobs, _name);
        _ = operation.Add("which-jobs", IppTag.Keyword, "not-completed").Add("requested-attributes", IppTag.Keyword, JobId);
        List<int> identifiers = [];
        foreach (var group in _spooler.Client.Send(IppClient.PrinterPath(_name), request).Groups)
        {
            if (group.Tag == IppTag.JobGroup && group.Find(JobId)?.Number is { } identifier)
            {
                identifiers.Add(identifier);
            }
        }

        return identifiers;
    }

    /// <inheritdoc/>
    public object? GetJobValue(int jobIdentifier, string name) => IppJobValues.Read(ReadJob(jobIdentifier), name, _spooler.Clock.GetUtcNow());

    /// <inheritdoc/>
    public void ControlJob(int jobIdentifier, PrintJobCommand command)
    {
        var operation = command switch
        {
            PrintJobCommand.Pause => IppOperation.HoldJob,
            PrintJobCommand.Resume => IppOperation.ReleaseJob,
            PrintJobCommand.Restart => IppOperation.RestartJob,
            _ => IppOperation.CancelJob,
        };
        _ = SendJobRequest(operation, jobIdentifier, null);
        _job = null;
    }

    /// <inheritdoc/>
    public MemoryStream GetPrintCapabilities(Stream? printTicket)
    {
        try
        {
            return PrintCapabilitiesMarkup.Write(IppDeviceReader.Read(ReadPrinter()), printTicket);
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
            return PrintTicketValidator.MergeAndValidate(IppDeviceReader.Read(ReadPrinter()), basePrintTicket, deltaPrintTicket, scope, out conflictStatus);
        }
        catch (XmlException)
        {
            throw new Win32Exception(PrintSpoolerError.InvalidParameter);
        }
    }

    /// <inheritdoc/>
    public bool Delete()
    {
        _ = _spooler.Client.Send(IppClient.AdminPath, _spooler.Client.Create(IppOperation.CupsDeletePrinter, _name).Request);
        _printer = null;
        return true;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The queue holds no connection between requests.
    }

    /// <summary>Reads the attributes of the printer, unless they were read a moment ago.</summary>
    /// <returns>The attributes.</returns>
    /// <exception cref="Win32Exception">The server has no such printer, or it cannot be reached.</exception>
    internal IppGroup ReadPrinter()
    {
        var now = _spooler.Clock.GetUtcNow();
        if (_printer is not null && now - _printerRead < Freshness)
        {
            return _printer;
        }

        var response = _spooler.Client.Send(IppClient.PrinterPath(_name), _spooler.Client.Create(IppOperation.GetPrinterAttributes, _name).Request);
        _printer = response.Find(IppTag.PrinterGroup) ?? throw new Win32Exception(PrintSpoolerError.InvalidPrinterName);
        _printerRead = now;
        return _printer;
    }

    /// <summary>Sends the document of a job, which lets CUPS print the job.</summary>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <param name="document">The document, positioned at its start.</param>
    internal void SendDocument(int jobIdentifier, Stream document)
    {
        var (request, operation) = CreateJobRequest(IppOperation.SendDocument, jobIdentifier);
        _ = operation.Add("document-format", IppTag.MimeType, DetectFormat(document)).Add("last-document", IppTag.Boolean, true);
        _ = _spooler.Client.Send(IppClient.PrinterPath(_name), request, document);
        _job = null;
    }

    /// <summary>Cancels a job whose document was never sent; a job that is already gone is left alone.</summary>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    internal void CancelIncomingJob(int jobIdentifier)
    {
        try
        {
            ControlJob(jobIdentifier, PrintJobCommand.Cancel);
        }
        catch (Win32Exception)
        {
            // The job was canceled or purged by someone else.
        }
    }

    /// <summary>Names the format of a document by its first bytes and leaves the document at its start.</summary>
    /// <param name="document">The document, positioned at its start.</param>
    /// <returns>The media type; the generic type lets CUPS find out itself.</returns>
    private static string DetectFormat(Stream document)
    {
        Span<byte> start = stackalloc byte[sizeof(int)];
        var read = document.ReadAtLeast(start, start.Length, false);
        document.Position = 0;
        foreach (var (signature, format) in Formats)
        {
            if (start[..read].StartsWith(signature))
            {
                return format;
            }
        }

        return "application/octet-stream";
    }

    /// <summary>Builds the print ticket with the defaults of the printer: every feature the printer reports gets its default.</summary>
    /// <param name="printer">The attributes of the printer.</param>
    /// <returns>The print ticket.</returns>
    private static PrintTicket ReadDefaultTicket(IppGroup printer)
    {
        using var defaults = IppTicketOptions.FromDefaults(printer).GetXmlStream();
        using var complete = PrintTicketValidator.MergeAndValidate(IppDeviceReader.Read(printer), defaults, null, PrintTicketScope.JobScope, out _);
        return new(complete);
    }

    /// <summary>Creates a request for a job of the printer.</summary>
    /// <param name="operation">The operation.</param>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <returns>The request and its operation attributes.</returns>
    private (IppMessage Request, IppGroup Operation) CreateJobRequest(int operation, int jobIdentifier)
    {
        var created = _spooler.Client.Create(operation, _name);
        _ = created.Operation.Add(JobId, IppTag.Integer, jobIdentifier);
        return created;
    }

    /// <summary>Sends a request for a job of the printer.</summary>
    /// <param name="operation">The operation.</param>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <param name="document">The document data; null for none.</param>
    /// <returns>The response.</returns>
    /// <exception cref="Win32Exception">The printer has no such job; the code is an invalid parameter, as the Windows spooler reports it.</exception>
    private IppMessage SendJobRequest(int operation, int jobIdentifier, Stream? document)
    {
        try
        {
            return _spooler.Client.Send(IppClient.PrinterPath(_name), CreateJobRequest(operation, jobIdentifier).Request, document);
        }
        catch (Win32Exception failure) when (failure.NativeErrorCode == PrintSpoolerError.InvalidPrinterName)
        {
            throw new Win32Exception(PrintSpoolerError.InvalidParameter);
        }
    }

    /// <summary>Reads the attributes of a job, unless they were read a moment ago.</summary>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <returns>The attributes.</returns>
    /// <exception cref="Win32Exception">The printer has no such job.</exception>
    private IppGroup ReadJob(int jobIdentifier)
    {
        var now = _spooler.Clock.GetUtcNow();
        if (_job is { } known && known.Identifier == jobIdentifier && now - known.Read < Freshness)
        {
            return known.Job;
        }

        var job = SendJobRequest(IppOperation.GetJobAttributes, jobIdentifier, null).Find(IppTag.JobGroup) ?? throw new Win32Exception(PrintSpoolerError.InvalidParameter);
        _job = (jobIdentifier, job, now);
        return job;
    }
}
