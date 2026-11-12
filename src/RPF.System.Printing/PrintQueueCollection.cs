// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print queue collection.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class PrintQueueCollection : PrintSystemObjects, IEnumerable<PrintQueue>
{
    /// <summary>Initializes a new instance of the <see cref="PrintQueueCollection"/> class.</summary>
    public PrintQueueCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueueCollection"/> class.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="propertyFilter">The property filter.</param>
    public PrintQueueCollection(PrintServer printServer, string[] propertyFilter)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueueCollection"/> class.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="propertyFilter">The property filter.</param>
    /// <param name="enumerationFlag">The enumeration flag.</param>
    public PrintQueueCollection(PrintServer printServer, string[] propertyFilter, EnumeratedPrintQueueTypes[] enumerationFlag)
    {
    }

    /// <summary>Gets the sync root.</summary>
    public static object SyncRoot { get; }

    /// <summary>Performs the add operation.</summary>
    /// <param name="printObject">The print object.</param>
    public void Add(PrintQueue printObject) => throw new NotSupportedException("PrintQueueCollection.Add is not implemented by RPF yet.");

    /// <summary>Gets the enumerator.</summary>
    /// <returns>The i enumerator.</returns>
    public virtual IEnumerator<PrintQueue> GetEnumerator() => throw new NotSupportedException("PrintQueueCollection.GetEnumerator is not implemented by RPF yet.");

    /// <summary>Gets the non generic enumerator.</summary>
    /// <returns>The i enumerator.</returns>
    public virtual IEnumerator GetNonGenericEnumerator() => throw new NotSupportedException("PrintQueueCollection.GetNonGenericEnumerator is not implemented by RPF yet.");

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
