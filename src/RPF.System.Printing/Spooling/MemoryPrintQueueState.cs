// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Printing.Spooling.Schema;
using System.Xml;

namespace System.Printing.Spooling;

/// <summary>A print queue of a <see cref="MemoryPrintSpooler"/>: its settings and its status.</summary>
internal sealed class MemoryPrintQueueState
{
    /// <summary>The settings a caller cannot change.</summary>
    private static readonly string[] ReadOnlyNames =
    [
        PrintQueueValueNames.Description,
        PrintQueueValueNames.NumberOfJobs,
        PrintQueueValueNames.QueueStatus,
        PrintQueueValueNames.HostingPrintServer,
        PrintQueueValueNames.AveragePagesPerMinute,
    ];

    /// <summary>The spooler the queue belongs to.</summary>
    private readonly MemoryPrintSpooler _spooler;

    /// <summary>The settings of the queue, by name.</summary>
    private readonly Dictionary<string, object?> _values = CreateValues();

    /// <summary>The print jobs of the queue.</summary>
    private readonly MemoryPrintJobList _jobs;

    /// <summary>Stores the status of the queue.</summary>
    private PrintQueueStatus _status;

    /// <summary>Initializes a new instance of the <see cref="MemoryPrintQueueState"/> class.</summary>
    /// <param name="spooler">The spooler the queue belongs to.</param>
    /// <param name="name">The name of the queue.</param>
    /// <param name="values">The settings the queue starts with.</param>
    /// <exception cref="Win32Exception">A setting is unknown or cannot be given to a new queue.</exception>
    internal MemoryPrintQueueState(MemoryPrintSpooler spooler, string name, IReadOnlyDictionary<string, object?> values)
    {
        _spooler = spooler;
        _jobs = new(spooler);
        Name = name;
        foreach (var (key, value) in values)
        {
            Store(key, value);
        }
    }

    /// <summary>Gets or sets the name of the queue. Only the spooler changes it.</summary>
    internal string Name { get; set; }

    /// <summary>Gets or sets a value indicating whether the queue was removed from the spooler.</summary>
    internal bool IsDeleted { get; set; }

    /// <summary>Gets the print jobs of the queue.</summary>
    internal MemoryPrintJobList Jobs => _jobs;

    /// <summary>Reads a setting.</summary>
    /// <param name="name">The name of the setting.</param>
    /// <returns>The value; a print ticket is a copy.</returns>
    /// <exception cref="Win32Exception">The queue was removed, or it has no such setting.</exception>
    internal object? GetValue(string name) => _spooler.Locked((State: this, Name: name), static state => state.State.Read(state.Name));

    /// <summary>Changes a setting.</summary>
    /// <param name="name">The name of the setting.</param>
    /// <param name="value">The new value.</param>
    /// <exception cref="Win32Exception">The queue was removed, or the setting cannot be changed.</exception>
    internal void SetValue(string name, object? value)
    {
        if (string.Equals(name, PrintQueueValueNames.Name, StringComparison.Ordinal))
        {
            VerifyExists();
            _spooler.RenameQueue(this, value as string);
            return;
        }

        _ = _spooler.Locked(
            (State: this, Name: name, Value: value),
            static state =>
            {
                state.State.VerifyExists();
                state.State.Store(state.Name, state.Value);
                return true;
            });
    }

    /// <summary>Pauses, resumes or purges the queue.</summary>
    /// <param name="command">What to do.</param>
    /// <exception cref="Win32Exception">The queue was removed.</exception>
    internal void Control(PrintQueueCommand command) =>
        _ = _spooler.Locked(
            (State: this, Command: command),
            static state =>
            {
                state.State.VerifyExists();
                if (state.Command == PrintQueueCommand.Purge)
                {
                    state.State._jobs.Purge();
                    return true;
                }

                state.State._status = state.Command == PrintQueueCommand.Pause
                    ? state.State._status | PrintQueueStatus.Paused
                    : state.State._status & ~PrintQueueStatus.Paused;
                return true;
            });

    /// <summary>Starts a print job with the priority the queue gives new jobs.</summary>
    /// <param name="name">The name of the job.</param>
    /// <param name="ticket">The print ticket of the job.</param>
    /// <returns>The writer of the job.</returns>
    /// <exception cref="Win32Exception">The queue was removed.</exception>
    internal MemoryPrintJobWriter StartJob(string name, PrintTicket? ticket)
    {
        var priority = _spooler.Locked(
            this,
            static state =>
            {
                state.VerifyExists();
                return state._values[PrintQueueValueNames.DefaultPriority] is int value and > 0 ? (PrintJobPriority)value : PrintJobPriority.Default;
            });
        return _jobs.Start(name, ticket, priority);
    }

    /// <summary>Describes what the printer of the queue can do.</summary>
    /// <param name="printTicket">The markup of the print ticket the capabilities are reported for; may be null.</param>
    /// <returns>The markup of the print capabilities.</returns>
    /// <exception cref="Win32Exception">The queue was removed, or the print ticket is not well formed.</exception>
    internal MemoryStream GetPrintCapabilities(Stream? printTicket)
    {
        VerifyExists();
        try
        {
            return PrintCapabilitiesMarkup.Write(_spooler.Device, printTicket);
        }
        catch (XmlException)
        {
            throw new Win32Exception(PrintSpoolerError.InvalidParameter);
        }
    }

    /// <summary>Merges a print ticket with changes and fits the result to the printer of the queue.</summary>
    /// <param name="basePrintTicket">The markup of the print ticket to start from.</param>
    /// <param name="deltaPrintTicket">The markup of the print ticket whose settings win; may be null.</param>
    /// <param name="scope">The level the result is for.</param>
    /// <param name="conflictStatus">Whether a setting the printer cannot do was replaced.</param>
    /// <returns>The markup of the resulting print ticket.</returns>
    /// <exception cref="Win32Exception">The queue was removed, or a print ticket is not well formed.</exception>
    internal MemoryStream MergeAndValidatePrintTicket(Stream basePrintTicket, Stream? deltaPrintTicket, PrintTicketScope scope, out ConflictStatus conflictStatus)
    {
        VerifyExists();
        try
        {
            return PrintTicketValidator.MergeAndValidate(_spooler.Device, basePrintTicket, deltaPrintTicket, scope, out conflictStatus);
        }
        catch (XmlException)
        {
            throw new Win32Exception(PrintSpoolerError.InvalidParameter);
        }
    }

    /// <summary>Removes the queue from its spooler.</summary>
    /// <returns>True when the queue was removed.</returns>
    internal bool Delete() => _spooler.RemoveQueue(this);

    /// <summary>Creates the settings a print queue starts with.</summary>
    /// <returns>The settings, by name.</returns>
    private static Dictionary<string, object?> CreateValues()
    {
        Dictionary<string, object?> values = [with(StringComparer.Ordinal)];
        values[PrintQueueValueNames.ShareName] = null;
        values[PrintQueueValueNames.Comment] = null;
        values[PrintQueueValueNames.Location] = null;
        values[PrintQueueValueNames.Priority] = 1;
        values[PrintQueueValueNames.DefaultPriority] = 0;
        values[PrintQueueValueNames.StartTimeOfDay] = 0;
        values[PrintQueueValueNames.UntilTimeOfDay] = 0;
        values[PrintQueueValueNames.AveragePagesPerMinute] = 0;
        values[PrintQueueValueNames.QueueAttributes] = PrintQueueAttributes.None;
        values[PrintQueueValueNames.QueueDriver] = null;
        values[PrintQueueValueNames.QueuePort] = null;
        values[PrintQueueValueNames.QueuePrintProcessor] = null;
        values[PrintQueueValueNames.SeparatorFile] = null;
        values[PrintQueueValueNames.DefaultPrintTicket] = null;
        values[PrintQueueValueNames.UserPrintTicket] = null;
        return values;
    }

    /// <summary>Tells whether a setting is a print ticket.</summary>
    /// <param name="name">The name of the setting.</param>
    /// <returns>True for the queue defaults and the user defaults.</returns>
    private static bool IsTicket(string name) =>
        string.Equals(name, PrintQueueValueNames.DefaultPrintTicket, StringComparison.Ordinal) || string.Equals(name, PrintQueueValueNames.UserPrintTicket, StringComparison.Ordinal);

    /// <summary>Reads a setting. The caller holds the lock of the spooler.</summary>
    /// <param name="name">The name of the setting.</param>
    /// <returns>The value.</returns>
    private object? Read(string name)
    {
        VerifyExists();
        if (_values.TryGetValue(name, out var value))
        {
            return IsTicket(name) ? ReadTicket(name) : value;
        }

        if (string.Equals(name, PrintQueueValueNames.Name, StringComparison.Ordinal))
        {
            return Name;
        }

        if (string.Equals(name, PrintQueueValueNames.HostingPrintServer, StringComparison.Ordinal))
        {
            return _spooler.LocalServerName;
        }

        if (string.Equals(name, PrintQueueValueNames.QueueStatus, StringComparison.Ordinal))
        {
            return _status;
        }

        if (string.Equals(name, PrintQueueValueNames.NumberOfJobs, StringComparison.Ordinal))
        {
            return _jobs.Count;
        }

        return string.Equals(name, PrintQueueValueNames.Description, StringComparison.Ordinal)
            ? string.Join(',', Name, _values[PrintQueueValueNames.QueueDriver], _values[PrintQueueValueNames.Location])
            : throw new Win32Exception(PrintSpoolerError.InvalidParameter);
    }

    /// <summary>Reads a print ticket: the user defaults fall back to the queue defaults, and those to the defaults of the printer.</summary>
    /// <param name="name">The name of the ticket setting.</param>
    /// <returns>A copy of the ticket.</returns>
    private PrintTicket ReadTicket(string name)
    {
        var ticket = (PrintTicket?)_values[name] ?? (PrintTicket?)_values[PrintQueueValueNames.DefaultPrintTicket];
        if (ticket is not null)
        {
            return ticket.Clone();
        }

        // A queue nobody configured prints with the defaults of its printer.
        using var empty = new PrintTicket().GetXmlStream();
        using var defaults = PrintTicketValidator.MergeAndValidate(_spooler.Device, empty, null, PrintTicketScope.JobScope, out _);
        return new(defaults);
    }

    /// <summary>Stores a setting. The caller holds the lock of the spooler, or the queue is not yet visible.</summary>
    /// <param name="name">The name of the setting.</param>
    /// <param name="value">The new value.</param>
    private void Store(string name, object? value)
    {
        if (!_values.ContainsKey(name) || Array.IndexOf(ReadOnlyNames, name) >= 0)
        {
            throw new Win32Exception(PrintSpoolerError.InvalidParameter);
        }

        _values[name] = value is PrintTicket ticket ? ticket.Clone() : value;
    }

    /// <summary>Fails when the queue was removed from the spooler.</summary>
    /// <exception cref="Win32Exception">The queue was removed.</exception>
    private void VerifyExists()
    {
        if (!IsDeleted)
        {
            return;
        }

        throw new Win32Exception(PrintSpoolerError.PrinterDeleted);
    }
}
