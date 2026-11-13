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

    /// <summary>Finalizes an instance of the <see cref="PrintProperty"/> class.</summary>
    ~PrintProperty() => Dispose(false);

    /// <summary>Gets the name of the attribute. The name is null once the property is disposed.</summary>
    public virtual string Name => _name;

    /// <summary>Gets or sets the value of the attribute.</summary>
    public abstract object Value { get; set; }

    /// <summary>Gets or sets a value indicating whether the value was changed since the print system supplied it.</summary>
    internal bool IsDirty { get; set; }

    /// <summary>Gets or sets a value indicating whether the next value comes from the print system and not from the caller.</summary>
    internal bool IsInternallyInitialized { get; set; }

    /// <summary>Gets a value indicating whether the property reports its value to the object that owns it.</summary>
    internal bool IsLinked => ValueChanged is not null;

    /// <summary>Gets or sets the callback of the owning object, which receives every new value.</summary>
    internal Action<object> ValueChanged { get; set; }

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
        IsDirty = false;
        IsInitialized = false;
        IsInternallyInitialized = false;
        IsDisposed = false;
        ValueChanged = null;
    }

    /// <summary>Stores a value the print system supplies, without marking the property as changed by the caller.</summary>
    /// <param name="value">The value the print system reports.</param>
    internal void Load(object value)
    {
        IsInternallyInitialized = true;
        Value = value;

        // An unchanged value leaves the setter early; the property still counts as supplied.
        MarkSupplied();
    }

    /// <summary>Marks the property as supplied by the print system and unchanged by the caller, whatever its value is.</summary>
    internal void MarkSupplied()
    {
        IsInternallyInitialized = false;
        IsInitialized = true;
        IsDirty = false;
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

    /// <summary>Reports a stored value to the owning object and updates the state flags.</summary>
    /// <param name="value">The value that was stored.</param>
    /// <param name="notify">False to leave the owning object uninformed.</param>
    private protected void OnValueStored(object value, bool notify = true)
    {
        if (notify)
        {
            ValueChanged?.Invoke(value);
        }

        if (IsInternallyInitialized)
        {
            IsInternallyInitialized = false;
            IsInitialized = true;
            IsDirty = false;
            return;
        }

        IsDirty = true;
    }
}
