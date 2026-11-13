// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintSystemAttributeValue.cpp.
using System.Runtime.Serialization;

namespace System.Printing.IndexedProperties;

#nullable disable annotations

/// <summary>Represents a named attribute of a print system object.</summary>
public abstract class PrintProperty : IDeserializationCallback, IDisposable
{
    /// <summary>Stores the name of the attribute; null once the property is disposed.</summary>
    private string _name;

    /// <summary>Initializes a new instance of the <see cref="PrintProperty"/> class.</summary>
    /// <param name="attributeName">The name of the attribute.</param>
    protected PrintProperty(string attributeName)
    {
        ArgumentNullException.ThrowIfNull(attributeName);
        _name = attributeName;
    }

    /// <summary>Gets the name of the attribute. The name is null once the property is disposed.</summary>
    public virtual string Name => _name;

    /// <summary>Gets or sets the value of the attribute.</summary>
    public abstract object Value { get; set; }

    /// <summary>Gets a value indicating whether the print system has supplied the value of the attribute.</summary>
    protected internal bool IsInitialized { get; protected set; }

    /// <summary>Gets or sets a value indicating whether the property is disposed.</summary>
    protected bool IsDisposed { get; set; }

    /// <summary>Releases the name and the value of the property.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Resets the state flags after the property is deserialized.</summary>
    /// <param name="sender">The object that started the callback; not used.</param>
    public virtual void OnDeserialization(object sender)
    {
        _ = sender;
        IsInitialized = false;
        IsDisposed = false;
    }

    /// <summary>Releases the property through <see cref="InternalDispose"/>.</summary>
    /// <param name="argument0">True when called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool argument0) => InternalDispose(argument0);

    /// <summary>Releases the name of the property and marks it disposed.</summary>
    /// <param name="disposing">True when called from <see cref="Dispose()"/>.</param>
    protected virtual void InternalDispose(bool disposing)
    {
        if (IsDisposed)
        {
            return;
        }

        _name = null;
        IsDisposed = true;
    }
}
