// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing.IndexedProperties;

#nullable disable annotations

/// <summary>Represents the print processor property.</summary>
[SuppressMessage("Usage", "CA2225", Justification = "WPF declares these conversion operators without named alternates.")]
public sealed class PrintProcessorProperty : PrintProperty
{
    /// <summary>Initializes a new instance of the <see cref="PrintProcessorProperty"/> class.</summary>
    /// <param name="attributeName">The attribute name.</param>
    public PrintProcessorProperty(string attributeName)
        : base(attributeName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintProcessorProperty"/> class.</summary>
    /// <param name="attributeName">The attribute name.</param>
    /// <param name="attributeValue">The attribute value.</param>
    public PrintProcessorProperty(string attributeName, object attributeValue)
        : base(attributeName)
    {
    }

    /// <summary>Gets or sets the value.</summary>
    public override object Value { get; set; }

    /// <summary>Performs the op  implicit operation.</summary>
    /// <param name="attribRef">The attrib ref.</param>
    /// <returns>The print processor.</returns>
    public static implicit operator PrintProcessor(PrintProcessorProperty attribRef) =>
        throw new NotSupportedException("PrintProcessorProperty.op_Implicit is not implemented by RPF yet.");
}
