// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace System.Printing.Spooling;

/// <summary>A print job of a <see cref="MemoryPrintSpooler"/>. The spooler reads and changes it under its lock; only the stream belongs to the writer of the job.</summary>
internal sealed class MemoryPrintJob : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="MemoryPrintJob"/> class.</summary>
    /// <param name="identifier">The identifier of the job in its queue.</param>
    /// <param name="name">The name of the job.</param>
    /// <param name="ticket">The print ticket of the job.</param>
    /// <param name="priority">The priority of the job.</param>
    /// <param name="submitted">The time the job was started, in coordinated universal time.</param>
    internal MemoryPrintJob(int identifier, string name, PrintTicket? ticket, PrintJobPriority priority, DateTime submitted)
    {
        Submitted = submitted;
        Identifier = identifier;
        Name = name;
        Ticket = ticket?.Clone();
        Priority = priority;
    }

    /// <summary>Gets the identifier of the job in its queue.</summary>
    internal int Identifier { get; }

    /// <summary>Gets the name of the job.</summary>
    internal string Name { get; }

    /// <summary>Gets the print ticket the job was started with.</summary>
    internal PrintTicket? Ticket { get; }

    /// <summary>Gets the priority of the job.</summary>
    internal PrintJobPriority Priority { get; }

    /// <summary>Gets the user who started the job.</summary>
    internal string Submitter { get; } = Environment.UserName;

    /// <summary>Gets the time the job was started, in coordinated universal time.</summary>
    internal DateTime Submitted { get; }

    /// <summary>Gets the stream the document of the job is written to.</summary>
    internal MemoryStream Data { get; } = new();

    /// <summary>Gets or sets the status of the job.</summary>
    internal PrintJobStatus Status { get; set; } = PrintJobStatus.Spooling;

    /// <summary>Gets or sets the number of bytes the writer handed over to the queue.</summary>
    internal int CommittedBytes { get; set; }

    /// <summary>Gets or sets the number of pages the writer reported.</summary>
    internal int Pages { get; set; }

    /// <summary>Gets or sets a value indicating whether the job left its queue.</summary>
    internal bool IsRemoved { get; set; }

    /// <inheritdoc/>
    public void Dispose() => Data.Dispose();
}
