// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing.IndexedProperties;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print system object.</summary>
public abstract class PrintSystemObject : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="PrintSystemObject"/> class.</summary>
    protected PrintSystemObject()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintSystemObject"/> class.</summary>
    /// <param name="mode">The mode.</param>
    protected PrintSystemObject(PrintSystemObjectLoadMode mode)
    {
    }

    /// <summary>Gets the name.</summary>
    public virtual string Name { get; }

    /// <summary>Gets the parent.</summary>
    public virtual PrintSystemObject Parent { get; }

    /// <summary>Gets the properties collection.</summary>
    public PrintPropertyDictionary PropertiesCollection { get; } = new();

    /// <summary>Gets or sets a value indicating whether is disposed applies.</summary>
    protected bool IsDisposed { get; set; }

    /// <summary>Performs the commit operation.</summary>
    public abstract void Commit();

    /// <summary>Performs the dispose operation.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Performs the refresh operation.</summary>
    public abstract void Refresh();

    /// <summary>Performs the base attribute names operation.</summary>
    /// <returns>The string.</returns>
    protected static string[] BaseAttributeNames() => throw new NotSupportedException("PrintSystemObject.BaseAttributeNames is not implemented by RPF yet.");

    /// <summary>Performs the dispose operation.</summary>
    /// <param name="argument0">The a 0.</param>
    protected virtual void Dispose(bool argument0)
    {
    }

    /// <summary>Performs the initialize operation.</summary>
    protected void Initialize() => throw new NotSupportedException("PrintSystemObject.Initialize is not implemented by RPF yet.");

    /// <summary>Performs the internal dispose operation.</summary>
    /// <param name="disposing">The disposing.</param>
    protected virtual void InternalDispose(bool disposing) => throw new NotSupportedException("PrintSystemObject.InternalDispose is not implemented by RPF yet.");
}
