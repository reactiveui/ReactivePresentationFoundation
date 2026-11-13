// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintSystemAttributeValue.cpp.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Printing.IndexedProperties;

#nullable disable annotations

/// <summary>Represents the attributes of a print system object, keyed by attribute name.</summary>
public class PrintPropertyDictionary : Hashtable, IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="PrintPropertyDictionary"/> class.</summary>
    public PrintPropertyDictionary()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintPropertyDictionary"/> class from serialized data.</summary>
    /// <param name="info">The serialized dictionary data.</param>
    /// <param name="context">The source of the serialized data.</param>
    [SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected PrintPropertyDictionary(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
    }

    /// <summary>Adds a property under its own name.</summary>
    /// <param name="attributeValue">The property to add.</param>
    public void Add(PrintProperty attributeValue)
    {
        ArgumentNullException.ThrowIfNull(attributeValue);
        Add(attributeValue.Name, attributeValue);
    }

    /// <summary>Releases the dictionary.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Gets the property stored under a name.</summary>
    /// <param name="attribName">The name of the attribute.</param>
    /// <returns>The property, or null when the dictionary holds none with this name.</returns>
    public PrintProperty GetProperty(string attribName) => (PrintProperty)this[attribName];

    /// <summary>Copies the value of a property to the property stored under the same name.</summary>
    /// <param name="attribName">The name of the attribute.</param>
    /// <param name="attribValue">The property that supplies the value. Nothing happens when its name differs from <paramref name="attribName"/>.</param>
    /// <exception cref="ArgumentException">The dictionary holds no property with this name. WPF fails with a null reference here.</exception>
    public void SetProperty(string attribName, PrintProperty attribValue)
    {
        ArgumentNullException.ThrowIfNull(attribValue);
        if (!string.Equals(attribValue.Name, attribName, StringComparison.Ordinal))
        {
            return;
        }

        var existing = GetProperty(attribName) ?? throw new ArgumentException("The dictionary holds no property with this name.", nameof(attribName));
        existing.Value = attribValue.Value;
    }

    /// <summary>Releases the dictionary. It holds nothing that needs releasing.</summary>
    /// <param name="argument0">True when called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool argument0)
    {
    }
}
