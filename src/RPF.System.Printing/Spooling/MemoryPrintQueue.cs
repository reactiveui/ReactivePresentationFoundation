// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;

namespace System.Printing.Spooling;

/// <summary>An open handle to a print queue of a <see cref="MemoryPrintSpooler"/>.</summary>
internal sealed class MemoryPrintQueue : IPrintSpoolerQueue
{
    /// <summary>The access bit that allows changing the queue.</summary>
    private const int AdministerBit = 4;

    /// <summary>The queue the handle refers to.</summary>
    private readonly MemoryPrintQueueState _state;

    /// <summary>The access the handle was opened with.</summary>
    private readonly PrintSystemDesiredAccess _access;

    /// <summary>Initializes a new instance of the <see cref="MemoryPrintQueue"/> class.</summary>
    /// <param name="state">The queue the handle refers to.</param>
    /// <param name="access">The access the caller asked for.</param>
    internal MemoryPrintQueue(MemoryPrintQueueState state, PrintSystemDesiredAccess access)
    {
        _state = state;
        _access = access;
    }

    /// <inheritdoc/>
    public bool IsXpsDevice => true;

    /// <inheritdoc/>
    public PrintPageDocumentFormat PageDocumentFormat => PrintPageDocumentFormat.None;

    /// <summary>Does nothing: the handle remembers nothing.</summary>
    public void Refresh()
    {
        // Every read asks the spooler.
    }

    /// <inheritdoc/>
    public object? GetValue(string name) => _state.GetValue(name);

    /// <inheritdoc/>
    public void SetValue(string name, object? value)
    {
        VerifyAdminister();
        _state.SetValue(name, value);
    }

    /// <inheritdoc/>
    public void Control(PrintQueueCommand command)
    {
        VerifyAdminister();
        _state.Control(command);
    }

    /// <inheritdoc/>
    public IPrintSpoolerJobWriter StartJob(string name, PrintTicket? ticket, bool fastCopy) => _state.StartJob(name, ticket);

    /// <inheritdoc/>
    public IReadOnlyList<int> GetJobIdentifiers() => _state.Jobs.GetIdentifiers();

    /// <inheritdoc/>
    public object? GetJobValue(int jobIdentifier, string name) => _state.Jobs.GetValue(jobIdentifier, name);

    /// <inheritdoc/>
    public void ControlJob(int jobIdentifier, PrintJobCommand command) => _state.Jobs.Control(jobIdentifier, command);

    /// <inheritdoc/>
    public MemoryStream GetPrintCapabilities(Stream? printTicket) => _state.GetPrintCapabilities(printTicket);

    /// <inheritdoc/>
    public MemoryStream MergeAndValidatePrintTicket(Stream basePrintTicket, Stream? deltaPrintTicket, PrintTicketScope scope, out ConflictStatus conflictStatus) =>
        _state.MergeAndValidatePrintTicket(basePrintTicket, deltaPrintTicket, scope, out conflictStatus);

    /// <inheritdoc/>
    public bool Delete()
    {
        VerifyAdminister();
        return _state.Delete();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The handle holds nothing to release.
    }

    /// <summary>Fails when the handle was not opened to administer the queue.</summary>
    /// <exception cref="Win32Exception">The handle may only use the queue.</exception>
    private void VerifyAdminister()
    {
        if (((int)_access & AdministerBit) != 0)
        {
            return;
        }

        throw new Win32Exception(PrintSpoolerError.AccessDenied);
    }
}
