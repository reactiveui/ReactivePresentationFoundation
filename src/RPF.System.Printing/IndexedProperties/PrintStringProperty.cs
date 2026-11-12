// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing.IndexedProperties;

#nullable disable annotations

/// <summary>Represents the print string property.</summary>
[SuppressMessage("Usage", "CA2225", Justification = "WPF declares these conversion operators without named alternates.")]
public sealed class PrintStringProperty : PrintProperty
{
    /// <summary>Initializes a new instance of the <see cref="PrintStringProperty"/> class.</summary>
    /// <param name="attributeName">The attribute name.</param>
    public PrintStringProperty(string attributeName)
        : base(attributeName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintStringProperty"/> class.</summary>
    /// <param name="attributeName">The attribute name.</param>
    /// <param name="attributeValue">The attribute value.</param>
    public PrintStringProperty(string attributeName, object attributeValue)
        : base(attributeName)
    {
    }

    /// <summary>Gets or sets the value.</summary>
    public override object Value { get; set; }

    /// <summary>Performs the op  implicit operation.</summary>
    /// <param name="attributeRef">The attribute ref.</param>
    /// <returns>The string.</returns>
    public static implicit operator string(PrintStringProperty attributeRef) => throw new NotSupportedException("PrintStringProperty.op_Implicit is not implemented by RPF yet.");
}
