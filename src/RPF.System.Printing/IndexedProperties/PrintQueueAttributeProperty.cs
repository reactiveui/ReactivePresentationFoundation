// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintSystemAttributeValue.cpp.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing.IndexedProperties;

#nullable disable annotations

/// <summary>Represents a named print system attribute whose value is the attributes of a print queue.</summary>
[SuppressMessage("Usage", "CA2225", Justification = "WPF declares these conversion operators without named alternates.")]
public sealed class PrintQueueAttributeProperty : PrintProperty
{
    /// <summary>Stores the value of the attribute.</summary>
    private PrintQueueAttributes _value;

    /// <summary>Initializes a new instance of the <see cref="PrintQueueAttributeProperty"/> class without a value.</summary>
    /// <param name="attributeName">The name of the attribute.</param>
    public PrintQueueAttributeProperty(string attributeName)
        : base(attributeName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueueAttributeProperty"/> class with a value.</summary>
    /// <param name="attributeName">The name of the attribute.</param>
    /// <param name="attributeValue">The value of the attribute, assigned through <see cref="Value"/>.</param>
    public PrintQueueAttributeProperty(string attributeName, object attributeValue)
        : base(attributeName) =>
        Value = attributeValue;

    /// <summary>Gets or sets the value of the attribute.</summary>
    /// <remarks>A value of another type is ignored.</remarks>
    public override object Value
    {
        get => _value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value is not PrintQueueAttributes typed)
            {
                return;
            }

            if (_value == typed)
            {
                return;
            }

            _value = typed;
            OnValueStored(value);
        }
    }

    /// <summary>Converts a property to its value.</summary>
    /// <param name="attributeRef">The property to read.</param>
    /// <returns>The value of the property.</returns>
    public static implicit operator PrintQueueAttributes(PrintQueueAttributeProperty attributeRef) => (PrintQueueAttributes)attributeRef.Value;

    /// <inheritdoc/>
    protected override void InternalDispose(bool disposing)
    {
        if (IsDisposed)
        {
            return;
        }

        if (disposing)
        {
            _value = default;
        }

        base.InternalDispose(disposing);
    }
}
