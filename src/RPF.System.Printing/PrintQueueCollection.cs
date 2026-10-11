// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintQueue.cpp.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Printing.Spooling;

namespace System.Printing;

#nullable disable annotations

/// <summary>Holds the print queues of a print server.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class PrintQueueCollection : PrintSystemObjects, IEnumerable<PrintQueue>
{
    /// <summary>The kinds that say where a queue is listed; the other kinds are attributes a queue must have.</summary>
    private const EnumeratedPrintQueueTypes PlaceTypes = EnumeratedPrintQueueTypes.Local | EnumeratedPrintQueueTypes.Connections;

    /// <summary>The kinds listed when the caller names none.</summary>
    private static readonly EnumeratedPrintQueueTypes[] LocalOnly = [EnumeratedPrintQueueTypes.Local];

    /// <summary>Ties the collection to the thread that created it.</summary>
    private readonly PrintSystemThreadAffinity _access = new();

    /// <summary>The queues, in the order they were listed or added.</summary>
    private readonly Queue<PrintQueue> _queues = new();

    /// <summary>Initializes a new instance of the <see cref="PrintQueueCollection"/> class without queues.</summary>
    public PrintQueueCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueueCollection"/> class with the local queues of a print server.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="propertyFilter">The names of the properties to read of each queue.</param>
    /// <exception cref="PrintServerException">The queues cannot be listed.</exception>
    public PrintQueueCollection(PrintServer printServer, string[] propertyFilter)
        : this(printServer, propertyFilter, LocalOnly)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueueCollection"/> class with the queues of a print server that are of the given kinds.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="propertyFilter">The names of the properties to read of each queue.</param>
    /// <param name="enumerationFlag">The kinds; a queue must be of all of them.</param>
    /// <exception cref="PrintServerException">The queues cannot be listed.</exception>
    public PrintQueueCollection(PrintServer printServer, string[] propertyFilter, EnumeratedPrintQueueTypes[] enumerationFlag)
    {
        ArgumentNullException.ThrowIfNull(printServer);
        ArgumentNullException.ThrowIfNull(propertyFilter);
        ArgumentNullException.ThrowIfNull(enumerationFlag);
        EnumeratedPrintQueueTypes types = 0;
        foreach (var flag in enumerationFlag)
        {
            types |= flag;
        }

        IReadOnlyList<string> names;
        try
        {
            names = printServer.OpenServer().GetQueueNames(types);
        }
        catch (Win32Exception failure)
        {
            throw printServer.CreateException(failure, "PrintSystemException.PrintQueues.Enumerate");
        }

        var required = (PrintQueueAttributes)(int)(types & ~PlaceTypes);
        foreach (var name in names)
        {
            AddListed(printServer, name, propertyFilter, required);
        }
    }

    /// <summary>Gets the object code can lock on to use print queue collections from several threads.</summary>
    public static object SyncRoot { get; } = new();

    /// <summary>Adds a queue to the collection.</summary>
    /// <param name="printObject">The queue.</param>
    /// <exception cref="InvalidOperationException">Another thread owns the collection.</exception>
    public void Add(PrintQueue printObject)
    {
        _access.VerifyAccess();
        _queues.Enqueue(printObject);
    }

    /// <summary>Gets an enumerator of the queues.</summary>
    /// <returns>The enumerator.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the collection.</exception>
    public virtual IEnumerator<PrintQueue> GetEnumerator()
    {
        _access.VerifyAccess();
        return _queues.GetEnumerator();
    }

    /// <summary>Gets an enumerator of the queues that is not typed.</summary>
    /// <returns>The enumerator.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the collection.</exception>
    public virtual IEnumerator GetNonGenericEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetNonGenericEnumerator();

    /// <summary>Releases the list of queues; the queues themselves stay usable.</summary>
    /// <param name="argument0">True when called from <see cref="PrintSystemObjects.Dispose()"/>.</param>
    protected override void Dispose(bool argument0)
    {
        if (argument0)
        {
            _queues.Clear();
        }

        base.Dispose(argument0);
    }

    /// <summary>Opens a listed queue and keeps it when it has the required attributes.</summary>
    /// <param name="printServer">The print server that listed the queue.</param>
    /// <param name="name">The name of the queue, or the path of a connected queue of another server.</param>
    /// <param name="propertyFilter">The names of the properties to read.</param>
    /// <param name="required">The attributes the queue must have.</param>
    private void AddListed(PrintServer printServer, string name, string[] propertyFilter, PrintQueueAttributes required)
    {
        PrintQueue queue;
        try
        {
            queue = PrintQueuePath.TrySplit(name, out var serverName, out var queueName)
                ? new(new PrintServer(printServer.Spooler, serverName), queueName, propertyFilter)
                : new(printServer, name, propertyFilter);
        }
        catch (PrintQueueException)
        {
            // The queue was removed after the server listed it.
            return;
        }

        if ((queue.QueueAttributes & required) == required)
        {
            _queues.Enqueue(queue);
            return;
        }

        queue.Dispose();
    }
}
