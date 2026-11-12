// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Printing.IndexedProperties;

#nullable disable annotations

/// <summary>Represents the print property dictionary.</summary>
public class PrintPropertyDictionary : Hashtable, IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="PrintPropertyDictionary"/> class.</summary>
    public PrintPropertyDictionary()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintPropertyDictionary"/> class.</summary>
    /// <param name="info">The info.</param>
    /// <param name="context">The context.</param>
    [SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected PrintPropertyDictionary(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
    }

    /// <summary>Performs the add operation.</summary>
    /// <param name="attributeValue">The attribute value.</param>
    public void Add(PrintProperty attributeValue) => throw new NotSupportedException("PrintPropertyDictionary.Add is not implemented by RPF yet.");

    /// <summary>Performs the dispose operation.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Gets the property.</summary>
    /// <param name="attribName">The attrib name.</param>
    /// <returns>The print property.</returns>
    public PrintProperty GetProperty(string attribName) => throw new NotSupportedException("PrintPropertyDictionary.GetProperty is not implemented by RPF yet.");

    /// <summary>Sets the property.</summary>
    /// <param name="attribName">The attrib name.</param>
    /// <param name="attribValue">The attrib value.</param>
    public void SetProperty(string attribName, PrintProperty attribValue) => throw new NotSupportedException("PrintPropertyDictionary.SetProperty is not implemented by RPF yet.");

    /// <summary>Performs the dispose operation.</summary>
    /// <param name="argument0">The a 0.</param>
    protected virtual void Dispose(bool argument0)
    {
    }
}
