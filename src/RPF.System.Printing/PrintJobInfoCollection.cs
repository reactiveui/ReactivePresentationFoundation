// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print job info collection.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class PrintJobInfoCollection : PrintSystemObjects, IEnumerable<PrintSystemJobInfo>
{
    /// <summary>Initializes a new instance of the <see cref="PrintJobInfoCollection"/> class.</summary>
    /// <param name="printQueue">The print queue.</param>
    /// <param name="propertyFilter">The property filter.</param>
    public PrintJobInfoCollection(PrintQueue printQueue, string[] propertyFilter)
    {
    }

    /// <summary>Performs the add operation.</summary>
    /// <param name="printObject">The print object.</param>
    public void Add(PrintSystemJobInfo printObject) => throw new NotSupportedException("PrintJobInfoCollection.Add is not implemented by RPF yet.");

    /// <summary>Gets the enumerator.</summary>
    /// <returns>The i enumerator.</returns>
    public virtual IEnumerator<PrintSystemJobInfo> GetEnumerator() => throw new NotSupportedException("PrintJobInfoCollection.GetEnumerator is not implemented by RPF yet.");

    /// <summary>Gets the non generic enumerator.</summary>
    /// <returns>The i enumerator.</returns>
    public virtual IEnumerator GetNonGenericEnumerator() => throw new NotSupportedException("PrintJobInfoCollection.GetNonGenericEnumerator is not implemented by RPF yet.");

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
