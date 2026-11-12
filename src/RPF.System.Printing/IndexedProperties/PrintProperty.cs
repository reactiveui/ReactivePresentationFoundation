// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Serialization;

namespace System.Printing.IndexedProperties;

#nullable disable annotations

/// <summary>Represents the print property.</summary>
public abstract class PrintProperty : IDeserializationCallback, IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="PrintProperty"/> class.</summary>
    /// <param name="attributeName">The attribute name.</param>
    protected PrintProperty(string attributeName)
    {
    }

    /// <summary>Gets the name.</summary>
    public virtual string Name { get; }

    /// <summary>Gets or sets the value.</summary>
    public abstract object Value { get; set; }

    /// <summary>Gets a value indicating whether is initialized applies.</summary>
    protected internal bool IsInitialized { get; protected set; }

    /// <summary>Gets or sets a value indicating whether is disposed applies.</summary>
    protected bool IsDisposed { get; set; }

    /// <summary>Performs the dispose operation.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Responds to the deserialization notification.</summary>
    /// <param name="sender">The sender.</param>
    public virtual void OnDeserialization(object sender) => throw new NotSupportedException("PrintProperty.OnDeserialization is not implemented by RPF yet.");

    /// <summary>Performs the dispose operation.</summary>
    /// <param name="argument0">The a 0.</param>
    protected virtual void Dispose(bool argument0)
    {
    }

    /// <summary>Performs the internal dispose operation.</summary>
    /// <param name="disposing">The disposing.</param>
    protected virtual void InternalDispose(bool disposing) => throw new NotSupportedException("PrintProperty.InternalDispose is not implemented by RPF yet.");
}
