// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintSystemJobInfo.cpp.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Printing;

#nullable disable annotations

/// <summary>Holds the print jobs of a print queue.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class PrintJobInfoCollection : PrintSystemObjects, IEnumerable<PrintSystemJobInfo>
{
    /// <summary>Ties the collection to the thread that created it.</summary>
    private readonly PrintSystemThreadAffinity _access = new();

    /// <summary>The jobs, in the order they print.</summary>
    private readonly Queue<PrintSystemJobInfo> _jobs = new();

    /// <summary>Initializes a new instance of the <see cref="PrintJobInfoCollection"/> class with the jobs of a print queue.</summary>
    /// <param name="printQueue">The print queue.</param>
    /// <param name="propertyFilter">The names of the properties to read of each job; RPF reads all properties.</param>
    /// <exception cref="PrintQueueException">The jobs cannot be listed.</exception>
    public PrintJobInfoCollection(PrintQueue printQueue, string[] propertyFilter)
    {
        ArgumentNullException.ThrowIfNull(printQueue);
        _ = propertyFilter;
        IReadOnlyList<int> identifiers;
        try
        {
            identifiers = printQueue.Queue.GetJobIdentifiers();
        }
        catch (Win32Exception failure)
        {
            throw new PrintQueueException(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), "PrintSystemException.PrintQueue.Generic", printQueue.Name, failure);
        }

        foreach (var identifier in identifiers)
        {
            AddListed(printQueue, identifier);
        }
    }

    /// <summary>Adds a job to the collection.</summary>
    /// <param name="printObject">The job.</param>
    /// <exception cref="InvalidOperationException">Another thread owns the collection.</exception>
    public void Add(PrintSystemJobInfo printObject)
    {
        _access.VerifyAccess();
        _jobs.Enqueue(printObject);
    }

    /// <summary>Gets an enumerator of the jobs.</summary>
    /// <returns>The enumerator.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the collection.</exception>
    public virtual IEnumerator<PrintSystemJobInfo> GetEnumerator()
    {
        _access.VerifyAccess();
        return _jobs.GetEnumerator();
    }

    /// <summary>Gets an enumerator of the jobs that is not typed.</summary>
    /// <returns>The enumerator.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the collection.</exception>
    public virtual IEnumerator GetNonGenericEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetNonGenericEnumerator();

    /// <summary>Releases the list of jobs; the jobs themselves stay usable.</summary>
    /// <param name="argument0">True when called from <see cref="PrintSystemObjects.Dispose()"/>.</param>
    protected override void Dispose(bool argument0)
    {
        if (argument0)
        {
            _jobs.Clear();
        }

        base.Dispose(argument0);
    }

    /// <summary>Reads a listed job and keeps it, unless it left the queue after the queue listed it.</summary>
    /// <param name="printQueue">The queue that listed the job.</param>
    /// <param name="identifier">The identifier of the job.</param>
    private void AddListed(PrintQueue printQueue, int identifier)
    {
        try
        {
            _jobs.Enqueue(new(printQueue, identifier));
        }
        catch (PrintJobException)
        {
            // The job finished or was canceled after the queue listed it.
        }
    }
}
