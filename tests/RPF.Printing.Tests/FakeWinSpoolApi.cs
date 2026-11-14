// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Printing.Spooling;
using System.Printing.Spooling.WinSpool;
using System.Runtime.InteropServices;

namespace RPF.Printing.Tests;

/// <summary>A Windows spooler that lives in memory, so the print system can be run against it on any platform.</summary>
internal sealed class FakeWinSpoolApi : IWinSpoolApi
{
    /// <summary>The flag that lists the printers installed on this machine.</summary>
    private const uint EnumLocal = 2;

    /// <summary>The flag that lists the connections of the user.</summary>
    private const uint EnumConnections = 4;

    /// <summary>The status of a job that is being spooled.</summary>
    private const uint Spooling = 8;

    /// <summary>The identifier the next job gets.</summary>
    private int _nextJob = 1;

    /// <summary>Gets the printers, by the name they are opened with.</summary>
    internal Dictionary<string, FakePrinter> Printers { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Gets the named settings of the server.</summary>
    internal Dictionary<string, object> ServerData { get; } = [with(StringComparer.Ordinal)];

    /// <summary>Gets the documents that were sent.</summary>
    internal List<FakeDocument> Documents { get; } = [];

    /// <summary>Gets the calls that changed the spooler, as short texts.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets or sets the name of the default printer.</summary>
    internal string? DefaultPrinter { get; set; }

    /// <summary>Gets or sets a value indicating whether the user may change the spooler.</summary>
    internal bool IsAdministrator { get; set; } = true;

    /// <summary>Gets the number of handles that are open.</summary>
    internal int OpenHandles { get; private set; }

    /// <inheritdoc/>
    public string? GetDefaultPrinter() => DefaultPrinter;

    /// <inheritdoc/>
    public void SetDefaultPrinter(string name) => DefaultPrinter = Printers.ContainsKey(name) ? name : throw new Win32Exception(PrintSpoolerError.InvalidPrinterName);

    /// <inheritdoc/>
    public void AddPrinterConnection(string path) => Calls.Add($"connect {path}");

    /// <inheritdoc/>
    public void DeletePrinterConnection(string path) => Calls.Add($"disconnect {path}");

    /// <inheritdoc/>
    public SafeHandle OpenPrinter(string? name, uint desiredAccess)
    {
        var isServer = name is null || (name.StartsWith(PrintQueuePath.Prefix, StringComparison.Ordinal) && name.IndexOf('\\', PrintQueuePath.Prefix.Length) < 0);
        if (!isServer && !Printers.ContainsKey(name!))
        {
            throw new Win32Exception(PrintSpoolerError.InvalidPrinterName);
        }

        OpenHandles++;
        return new FakeHandle(this, isServer ? null : name);
    }

    /// <inheritdoc/>
    public IReadOnlyList<WinPrinterInfo> EnumPrinters(uint flags, string? server)
    {
        List<WinPrinterInfo> printers = [];
        foreach (var printer in Printers.Values)
        {
            var listed = server is null
                ? (printer.IsConnection ? flags & EnumConnections : flags & EnumLocal) != 0
                : string.Equals(printer.Info.ServerName, server, StringComparison.OrdinalIgnoreCase);
            if (listed)
            {
                printers.Add(printer.Info);
            }
        }

        return printers;
    }

    /// <inheritdoc/>
    public WinPrinterInfo GetPrinter(SafeHandle handle) => Find(handle).Info with { Jobs = Find(handle).Jobs.Count };

    /// <inheritdoc/>
    public void SetPrinter(SafeHandle handle, WinPrinterInfo info)
    {
        RequireAdministrator();
        Find(handle).Info = info;
    }

    /// <inheritdoc/>
    public void ControlPrinter(SafeHandle handle, uint command)
    {
        RequireAdministrator();
        Calls.Add($"printer {command}");
    }

    /// <inheritdoc/>
    public void DeletePrinter(SafeHandle handle)
    {
        RequireAdministrator();
        _ = Printers.Remove(((FakeHandle)handle).Name!);
    }

    /// <inheritdoc/>
    public void AddPrinter(string? server, WinPrinterInfo info)
    {
        RequireAdministrator();
        if (Printers.TryAdd(info.PrinterName, new(info)))
        {
            return;
        }

        throw new Win32Exception(PrintSpoolerError.PrinterAlreadyExists);
    }

    /// <inheritdoc/>
    public IReadOnlyList<WinJobInfo> EnumJobs(SafeHandle handle) => [.. Find(handle).Jobs];

    /// <inheritdoc/>
    public WinJobInfo GetJob(SafeHandle handle, int jobIdentifier) =>
        Find(handle).Jobs.Find(job => job.JobIdentifier == jobIdentifier) ?? throw new Win32Exception(PrintSpoolerError.InvalidParameter);

    /// <inheritdoc/>
    public void ControlJob(SafeHandle handle, int jobIdentifier, uint command)
    {
        _ = GetJob(handle, jobIdentifier);
        Calls.Add($"job {jobIdentifier} {command}");
    }

    /// <inheritdoc/>
    public object? GetPrinterData(SafeHandle handle, string name) => ServerData.GetValueOrDefault(name);

    /// <inheritdoc/>
    public void SetPrinterData(SafeHandle handle, string name, object value)
    {
        RequireAdministrator();
        ServerData[name] = value;
    }

    /// <inheritdoc/>
    public bool IsXpsDriver(SafeHandle handle) => Find(handle).IsXpsDriver;

    /// <inheritdoc/>
    public WinDeviceCapabilities GetDeviceCapabilities(string printerName, string? portName, byte[]? devMode) => Printers[printerName].Capabilities;

    /// <inheritdoc/>
    public IWinSpoolDocument StartXpsDocument(string printerName, string jobName, ReadOnlySpan<byte> printTicket)
    {
        var printer = Printers[printerName];
        var identifier = _nextJob;
        _nextJob++;
        var job = new WinJobInfo(identifier, jobName, Environment.UserName, Spooling, 1, printer.Jobs.Count + 1, 0, 0, 0, 0, 0, DateTime.UnixEpoch, 0);
        printer.Jobs.Add(job);
        var document = new FakeDocument(printer, job, printTicket.ToArray());
        Documents.Add(document);
        return document;
    }

    /// <summary>Finds the printer of a handle.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The printer.</returns>
    private FakePrinter Find(SafeHandle handle) =>
        ((FakeHandle)handle).Name is { } name && Printers.TryGetValue(name, out var printer) ? printer : throw new Win32Exception(PrintSpoolerError.InvalidPrinterName);

    /// <summary>Refuses a change the user may not make.</summary>
    private void RequireAdministrator()
    {
        if (IsAdministrator)
        {
            return;
        }

        throw new Win32Exception(PrintSpoolerError.AccessDenied);
    }

    /// <summary>A printer of the fake spooler.</summary>
    /// <param name="info">The values of the printer.</param>
    internal sealed class FakePrinter(WinPrinterInfo info)
    {
        /// <summary>Gets or sets the values of the printer.</summary>
        internal WinPrinterInfo Info { get; set; } = info;

        /// <summary>Gets the jobs of the printer.</summary>
        internal List<WinJobInfo> Jobs { get; } = [];

        /// <summary>Gets or sets a value indicating whether the printer is a connection to a printer of another machine.</summary>
        internal bool IsConnection { get; set; }

        /// <summary>Gets or sets a value indicating whether the driver takes XPS documents.</summary>
        internal bool IsXpsDriver { get; set; }

        /// <summary>Gets or sets what the driver says the device can do.</summary>
        internal WinDeviceCapabilities Capabilities { get; set; } = new([], [], false, false, false, false, 1, default);
    }

    /// <summary>A document sent to the fake spooler.</summary>
    /// <param name="printer">The printer.</param>
    /// <param name="job">The job of the document.</param>
    /// <param name="ticket">The print ticket of the job.</param>
    internal sealed class FakeDocument(FakePrinter printer, WinJobInfo job, byte[] ticket) : IWinSpoolDocument
    {
        /// <summary>Stores the bytes written.</summary>
        private readonly MemoryStream _data = new();

        /// <inheritdoc/>
        public int JobIdentifier => job.JobIdentifier;

        /// <summary>Gets the print ticket of the job.</summary>
        internal byte[] Ticket { get; } = ticket;

        /// <summary>Gets a value indicating whether the document was completed.</summary>
        internal bool IsEnded { get; private set; }

        /// <summary>Gets a value indicating whether the document was given up.</summary>
        internal bool IsAborted { get; private set; }

        /// <summary>Gets a value indicating whether the document was disposed.</summary>
        internal bool IsDisposed { get; private set; }

        /// <inheritdoc/>
        public void Write(ReadOnlySpan<byte> data) => _data.Write(data);

        /// <inheritdoc/>
        public void End()
        {
            IsEnded = true;
            var index = printer.Jobs.FindIndex(listed => listed.JobIdentifier == job.JobIdentifier);
            if (index < 0)
            {
                return;
            }

            printer.Jobs[index] = printer.Jobs[index] with { Status = 0, Size = (int)_data.Length };
        }

        /// <inheritdoc/>
        public void Abort()
        {
            IsAborted = true;
            _ = printer.Jobs.RemoveAll(listed => listed.JobIdentifier == job.JobIdentifier);
        }

        /// <inheritdoc/>
        public void Dispose() => IsDisposed = true;

        /// <summary>Copies the bytes written.</summary>
        /// <returns>The bytes.</returns>
        internal byte[] GetData() => _data.ToArray();
    }

    /// <summary>A handle of the fake spooler.</summary>
    private sealed class FakeHandle : SafeHandle
    {
        /// <summary>Stores the spooler that counts its open handles.</summary>
        private readonly FakeWinSpoolApi _api;

        /// <summary>Initializes a new instance of the <see cref="FakeHandle"/> class.</summary>
        /// <param name="api">The spooler.</param>
        /// <param name="name">The name of the printer; null for a server.</param>
        internal FakeHandle(FakeWinSpoolApi api, string? name)
            : base(0, true)
        {
            _api = api;
            Name = name;
            SetHandle(1);
        }

        /// <inheritdoc/>
        public override bool IsInvalid => handle == 0;

        /// <summary>Gets the name of the printer; null for a server.</summary>
        internal string? Name { get; }

        /// <inheritdoc/>
        protected override bool ReleaseHandle()
        {
            _api.OpenHandles--;
            return true;
        }
    }
}
