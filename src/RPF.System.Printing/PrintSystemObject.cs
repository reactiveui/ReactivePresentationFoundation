// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintSystemObject.cpp.
using System.Printing.IndexedProperties;

namespace System.Printing;

#nullable disable annotations

/// <summary>Defines the name, the parent and the named properties that every print system object has.</summary>
public abstract class PrintSystemObject : IDisposable
{
    /// <summary>The names of the properties every print system object has.</summary>
    private static readonly string[] BaseNames = [nameof(Name)];

    /// <summary>Stores the named properties; null when the object was created uninitialized or is disposed.</summary>
    private PrintPropertyDictionary _properties;

    /// <summary>Stores the name of the object.</summary>
    private string _name;

    /// <summary>Initializes a new instance of the <see cref="PrintSystemObject"/> class with its base properties.</summary>
    protected PrintSystemObject()
        : this(PrintSystemObjectLoadMode.LoadInitialized)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintSystemObject"/> class.</summary>
    /// <param name="mode">Whether the object gets its base properties; without them it has no property collection.</param>
    protected PrintSystemObject(PrintSystemObjectLoadMode mode)
    {
        if (mode != PrintSystemObjectLoadMode.LoadInitialized)
        {
            return;
        }

        Initialize();
    }

    /// <summary>Finalizes an instance of the <see cref="PrintSystemObject"/> class.</summary>
    ~PrintSystemObject() => Dispose(false);

    /// <summary>Gets the name of the object.</summary>
    public virtual string Name
    {
        get => _name;
        internal set => _name = value;
    }

    /// <summary>Gets the object this object belongs to; null unless a derived class has one.</summary>
    public virtual PrintSystemObject Parent => null;

    /// <summary>Gets the named properties of the object; null when the object was created uninitialized or is disposed.</summary>
    public PrintPropertyDictionary PropertiesCollection => _properties;

    /// <summary>Gets or sets a value indicating whether the object is disposed.</summary>
    protected bool IsDisposed { get; set; }

    /// <summary>Writes the changed properties of the object to the print system.</summary>
    public abstract void Commit();

    /// <summary>Releases the object.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Reads the properties of the object from the print system again.</summary>
    public abstract void Refresh();

    /// <summary>Gets the names of the properties every print system object has.</summary>
    /// <returns>The shared array of names, as in WPF; a caller must not change it.</returns>
    protected static string[] BaseAttributeNames() => BaseNames;

    /// <summary>Releases the object through <see cref="InternalDispose"/>.</summary>
    /// <param name="argument0">True when called from <see cref="Dispose()"/>; false when called by the finalizer.</param>
    protected virtual void Dispose(bool argument0) => InternalDispose(argument0);

    /// <summary>Adds the base properties to the property collection. The name property reports its value to <see cref="Name"/>.</summary>
    /// <exception cref="ArgumentException">The base properties were already added.</exception>
    protected void Initialize()
    {
        // WPF fails with a null reference when an uninitialized object has no collection; RPF creates it.
        _properties ??= [];
        _properties.Add(new PrintStringProperty(nameof(Name)) { ValueChanged = value => _name = (string)value });
    }

    /// <summary>Releases the property collection and marks the object disposed.</summary>
    /// <param name="disposing">True when called from <see cref="Dispose()"/>; false when called by the finalizer.</param>
    protected virtual void InternalDispose(bool disposing)
    {
        if (IsDisposed)
        {
            return;
        }

        if (disposing)
        {
            _properties = null;
        }

        IsDisposed = true;
    }
}
