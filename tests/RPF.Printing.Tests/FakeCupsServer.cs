// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing.Spooling.Ipp;

namespace RPF.Printing.Tests;

/// <summary>A CUPS server inside the test process: it answers the IPP requests of the print system from printers and jobs it keeps in memory.</summary>
internal sealed class FakeCupsServer : IIppTransport
{
    /// <summary>The name of the attribute that names a printer.</summary>
    private const string PrinterName = "printer-name";

    /// <summary>The name of the attribute with the state of a printer.</summary>
    private const string PrinterState = "printer-state";

    /// <summary>The name of the attribute with the state of a job.</summary>
    private const string JobState = "job-state";

    /// <summary>The name of the attribute with the reasons for the state of a job.</summary>
    private const string JobStateReasons = "job-state-reasons";

    /// <summary>The name of the attribute that identifies a job.</summary>
    private const string JobId = "job-id";

    /// <summary>The printer state "idle".</summary>
    private const int Idle = 3;

    /// <summary>The printer state "stopped".</summary>
    private const int Stopped = 5;

    /// <summary>The job state "pending".</summary>
    private const int Pending = 3;

    /// <summary>The job state "held".</summary>
    private const int Held = 4;

    /// <summary>The number of bytes of the unit IPP reports job sizes in.</summary>
    private const int BytesPerKilobyte = 1024;

    /// <summary>The operations only an administrator may send.</summary>
    private static readonly int[] AdminOperations =
    [
        IppOperation.CupsAddModifyPrinter,
        IppOperation.CupsDeletePrinter,
        IppOperation.CupsSetDefault,
        IppOperation.PausePrinter,
        IppOperation.ResumePrinter,
        IppOperation.PurgeJobs,
    ];

    /// <summary>The printers, by name.</summary>
    private readonly Dictionary<string, IppGroup> _printers = [with(StringComparer.Ordinal)];

    /// <summary>The jobs, in the order they were created.</summary>
    private readonly List<FakeJob> _jobs = [];

    /// <summary>The handlers of the operations, by operation code.</summary>
    private readonly Dictionary<int, Func<IppMessage, Stream?, IppMessage>> _handlers;

    /// <summary>Stores the identifier of the last job.</summary>
    private int _lastJobId;

    /// <summary>Initializes a new instance of the <see cref="FakeCupsServer"/> class.</summary>
    internal FakeCupsServer() =>
        _handlers = new()
        {
            [IppOperation.CupsGetPrinters] = (request, _) => ListPrinters(request),
            [IppOperation.CupsGetDefault] = (request, _) => DefaultPrinter is { } name ? WithPrinter(request, name) : Respond(request, IppStatus.NotFound),
            [IppOperation.GetPrinterAttributes] = (request, _) => WithPrinter(request, Target(request)),
            [IppOperation.CupsAddModifyPrinter] = (request, _) => AddOrModify(request),
            [IppOperation.CupsDeletePrinter] = (request, _) => Respond(request, _printers.Remove(Target(request)) ? IppStatus.Ok : IppStatus.NotFound),
            [IppOperation.CupsSetDefault] = (request, _) => SetDefault(request),
            [IppOperation.PausePrinter] = (request, _) => SetState(request, Stopped),
            [IppOperation.ResumePrinter] = (request, _) => SetState(request, Idle),
            [IppOperation.PurgeJobs] = (request, _) => Purge(request),
            [IppOperation.CreateJob] = (request, _) => CreateJob(request),
            [IppOperation.SendDocument] = SendDocument,
            [IppOperation.GetJobs] = (request, _) => ListJobs(request),
            [IppOperation.GetJobAttributes] = (request, _) => FindJob(request) is { } job ? WithGroup(request, job.Attributes) : Respond(request, IppStatus.NotFound),
            [IppOperation.CancelJob] = (request, _) => FindJob(request) is { } job && _jobs.Remove(job) ? Respond(request, IppStatus.Ok) : Respond(request, IppStatus.NotFound),
            [IppOperation.HoldJob] = (request, _) => SetJobState(request, Held),
            [IppOperation.ReleaseJob] = (request, _) => SetJobState(request, Pending),
            [IppOperation.RestartJob] = (request, _) => SetJobState(request, Pending),
        };

    /// <summary>Gets or sets a value indicating whether the caller is an administrator; the server refuses administrative operations otherwise.</summary>
    internal bool IsAdministrator { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the server can be reached.</summary>
    internal bool IsReachable { get; set; } = true;

    /// <summary>Gets or sets the name of the default printer; null for none.</summary>
    internal string? DefaultPrinter { get; set; }

    /// <summary>Gets the requests the server received: the path and the operation code of each.</summary>
    internal List<(string Path, int Operation)> Requests { get; } = [];

    /// <summary>Gets the jobs of the server, in the order they were created.</summary>
    internal IReadOnlyList<FakeJob> Jobs => _jobs;

    /// <inheritdoc/>
    public IppMessage Send(string path, IppMessage request, Stream? document)
    {
        if (!IsReachable)
        {
            throw new System.ComponentModel.Win32Exception(System.Printing.Spooling.PrintSpoolerError.ServerUnavailable);
        }

        Requests.Add((path, request.Code));
        if (!IsAdministrator && Array.IndexOf(AdminOperations, request.Code) >= 0)
        {
            return Respond(request, IppStatus.Forbidden);
        }

        return _handlers.TryGetValue(request.Code, out var handler) ? handler(request, document) : Respond(request, IppStatus.OperationNotSupported);
    }

    /// <summary>Adds a printer.</summary>
    /// <param name="name">The name of the printer.</param>
    /// <returns>The attributes of the printer, to add more to.</returns>
    internal IppGroup AddPrinter(string name)
    {
        var printer = new IppGroup(IppTag.PrinterGroup).Add(PrinterName, IppTag.Name, name).Add(PrinterState, IppTag.Enum, Idle);
        _printers[name] = printer;
        return printer;
    }

    /// <summary>Creates a response without groups beyond the operation attributes.</summary>
    /// <param name="request">The request.</param>
    /// <param name="status">The status code.</param>
    /// <returns>The response.</returns>
    private static IppMessage Respond(IppMessage request, int status)
    {
        var response = new IppMessage(status, request.RequestId);
        _ = response.AddGroup(IppTag.OperationGroup).Add("attributes-charset", IppTag.Charset, "utf-8").Add("attributes-natural-language", IppTag.Language, "en");
        return response;
    }

    /// <summary>Creates a successful response that carries one group.</summary>
    /// <param name="request">The request.</param>
    /// <param name="group">The group.</param>
    /// <returns>The response.</returns>
    private static IppMessage WithGroup(IppMessage request, IppGroup group)
    {
        var response = Respond(request, IppStatus.Ok);
        response.Groups.Add(group);
        return response;
    }

    /// <summary>Reads the name of the printer a request is for from its printer URI.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The name; empty for a request without a printer URI.</returns>
    private static string Target(IppMessage request)
    {
        var uri = request.Find(IppTag.OperationGroup)?.Find("printer-uri")?.Text ?? string.Empty;
        return Uri.UnescapeDataString(uri[(uri.LastIndexOf('/') + 1)..]);
    }

    /// <summary>Replaces an attribute of a group.</summary>
    /// <param name="group">The group.</param>
    /// <param name="attribute">The new attribute.</param>
    private static void Replace(IppGroup group, IppAttribute attribute)
    {
        _ = group.Attributes.RemoveAll(existing => existing.Name == attribute.Name);
        group.Attributes.Add(attribute);
    }

    /// <summary>Answers with the attributes of a printer.</summary>
    /// <param name="request">The request.</param>
    /// <param name="name">The name of the printer.</param>
    /// <returns>The response.</returns>
    private IppMessage WithPrinter(IppMessage request, string name)
    {
        if (!_printers.TryGetValue(name, out var printer))
        {
            return Respond(request, IppStatus.NotFound);
        }

        Replace(printer, new("queued-job-count", IppTag.Integer, CountJobs(name)));
        return WithGroup(request, printer);
    }

    /// <summary>Answers with the names of all printers.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The response.</returns>
    private IppMessage ListPrinters(IppMessage request)
    {
        var response = Respond(request, IppStatus.Ok);
        foreach (var name in _printers.Keys)
        {
            _ = response.AddGroup(IppTag.PrinterGroup).Add(PrinterName, IppTag.Name, name);
        }

        return response;
    }

    /// <summary>Adds a printer or changes the attributes of one.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The response.</returns>
    private IppMessage AddOrModify(IppMessage request)
    {
        var name = Target(request);
        var printer = _printers.TryGetValue(name, out var existing) ? existing : AddPrinter(name);
        foreach (var attribute in request.Find(IppTag.PrinterGroup)?.Attributes ?? [])
        {
            Replace(printer, attribute);
        }

        return Respond(request, IppStatus.Ok);
    }

    /// <summary>Makes a printer the default.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The response.</returns>
    private IppMessage SetDefault(IppMessage request)
    {
        var name = Target(request);
        if (!_printers.ContainsKey(name))
        {
            return Respond(request, IppStatus.NotFound);
        }

        DefaultPrinter = name;
        return Respond(request, IppStatus.Ok);
    }

    /// <summary>Stops or starts a printer.</summary>
    /// <param name="request">The request.</param>
    /// <param name="state">The new printer state.</param>
    /// <returns>The response.</returns>
    private IppMessage SetState(IppMessage request, int state)
    {
        if (!_printers.TryGetValue(Target(request), out var printer))
        {
            return Respond(request, IppStatus.NotFound);
        }

        Replace(printer, new(PrinterState, IppTag.Enum, state));
        return Respond(request, IppStatus.Ok);
    }

    /// <summary>Removes all jobs of a printer.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The response.</returns>
    private IppMessage Purge(IppMessage request)
    {
        var name = Target(request);
        _ = _jobs.RemoveAll(job => job.Printer == name);
        return Respond(request, IppStatus.Ok);
    }

    /// <summary>Creates a job that waits for its document.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The response, with the identifier of the job.</returns>
    private IppMessage CreateJob(IppMessage request)
    {
        var name = Target(request);
        if (!_printers.ContainsKey(name))
        {
            return Respond(request, IppStatus.NotFound);
        }

        _lastJobId++;
        var operation = request.Find(IppTag.OperationGroup)!;
        var attributes = new IppGroup(IppTag.JobGroup)
            .Add(JobId, IppTag.Integer, _lastJobId)
            .Add("job-name", IppTag.Name, operation.Find("job-name")?.Text ?? string.Empty)
            .Add("job-originating-user-name", IppTag.Name, operation.Find("requesting-user-name")?.Text ?? string.Empty)
            .Add(JobState, IppTag.Enum, Held)
            .Add(JobStateReasons, IppTag.Keyword, "job-incoming")
            .Add("number-of-intervening-jobs", IppTag.Integer, CountJobs(name));
        attributes.Attributes.AddRange(request.Find(IppTag.JobGroup)?.Attributes ?? []);
        _jobs.Add(new(name, _lastJobId, attributes));
        return WithGroup(request, new IppGroup(IppTag.JobGroup).Add(JobId, IppTag.Integer, _lastJobId));
    }

    /// <summary>Takes the document of a job, which makes the job ready to print.</summary>
    /// <param name="request">The request.</param>
    /// <param name="document">The document data.</param>
    /// <returns>The response.</returns>
    private IppMessage SendDocument(IppMessage request, Stream? document)
    {
        if (FindJob(request) is not { } job)
        {
            return Respond(request, IppStatus.NotFound);
        }

        using var copy = new MemoryStream();
        document?.CopyTo(copy);
        job.Receive(copy.ToArray(), request.Find(IppTag.OperationGroup)?.Find("document-format")?.Text);
        Replace(job.Attributes, new(JobState, IppTag.Enum, Pending));
        Replace(job.Attributes, new(JobStateReasons, IppTag.Keyword, "none"));
        Replace(job.Attributes, new("job-k-octets", IppTag.Integer, (int)((copy.Length + BytesPerKilobyte - 1) / BytesPerKilobyte)));
        return Respond(request, IppStatus.Ok);
    }

    /// <summary>Answers with the identifiers of the jobs of a printer.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The response.</returns>
    private IppMessage ListJobs(IppMessage request)
    {
        var name = Target(request);
        var response = Respond(request, IppStatus.Ok);
        foreach (var job in _jobs)
        {
            if (job.Printer == name)
            {
                _ = response.AddGroup(IppTag.JobGroup).Add(JobId, IppTag.Integer, job.Identifier);
            }
        }

        return response;
    }

    /// <summary>Counts the jobs of a printer.</summary>
    /// <param name="printer">The name of the printer.</param>
    /// <returns>The number of jobs.</returns>
    private int CountJobs(string printer)
    {
        var count = 0;
        foreach (var job in _jobs)
        {
            count += job.Printer == printer ? 1 : 0;
        }

        return count;
    }

    /// <summary>Finds the job a request names.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The job; null when the server has none with the identifier.</returns>
    private FakeJob? FindJob(IppMessage request)
    {
        var identifier = request.Find(IppTag.OperationGroup)?.Find(JobId)?.Number;
        return _jobs.Find(job => job.Identifier == identifier);
    }

    /// <summary>Changes the state of a job.</summary>
    /// <param name="request">The request.</param>
    /// <param name="state">The new job state.</param>
    /// <returns>The response.</returns>
    private IppMessage SetJobState(IppMessage request, int state)
    {
        if (FindJob(request) is not { } job)
        {
            return Respond(request, IppStatus.NotFound);
        }

        Replace(job.Attributes, new(JobState, IppTag.Enum, state));
        return Respond(request, IppStatus.Ok);
    }

    /// <summary>A job of the fake server.</summary>
    /// <param name="printer">The name of the printer the job is for.</param>
    /// <param name="identifier">The identifier of the job.</param>
    /// <param name="attributes">The attributes of the job.</param>
    internal sealed class FakeJob(string printer, int identifier, IppGroup attributes)
    {
        /// <summary>Gets the name of the printer the job is for.</summary>
        internal string Printer { get; } = printer;

        /// <summary>Gets the identifier of the job.</summary>
        internal int Identifier { get; } = identifier;

        /// <summary>Gets the attributes of the job.</summary>
        internal IppGroup Attributes { get; } = attributes;

        /// <summary>Gets the document of the job; null until it was sent.</summary>
        internal byte[]? Document { get; private set; }

        /// <summary>Gets the format the sender named for the document.</summary>
        internal string? Format { get; private set; }

        /// <summary>Stores the document of the job.</summary>
        /// <param name="document">The document.</param>
        /// <param name="format">The format the sender named.</param>
        internal void Receive(byte[] document, string? format)
        {
            Document = document;
            Format = format;
        }
    }
}
