// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintSystemAttributeValue.cpp.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing.IndexedProperties;

#nullable disable annotations

/// <summary>Represents a named print system attribute whose value is a string.</summary>
[SuppressMessage("Usage", "CA2225", Justification = "WPF declares these conversion operators without named alternates.")]
public sealed class PrintStringProperty : PrintProperty
{
    /// <summary>Stores the value of the attribute.</summary>
    private string _value;

    /// <summary>Initializes a new instance of the <see cref="PrintStringProperty"/> class without a value.</summary>
    /// <param name="attributeName">The name of the attribute.</param>
    public PrintStringProperty(string attributeName)
        : base(attributeName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintStringProperty"/> class with a value.</summary>
    /// <param name="attributeName">The name of the attribute.</param>
    /// <param name="attributeValue">The value of the attribute, assigned through <see cref="Value"/>.</param>
    public PrintStringProperty(string attributeName, object attributeValue)
        : base(attributeName) =>
        Value = attributeValue;

    /// <summary>Gets or sets the value of the attribute.</summary>
    /// <remarks>A value that is neither null nor a string is ignored.</remarks>
    public override object Value
    {
        get => _value;
        set
        {
            if (value is not (null or string))
            {
                return;
            }

            var stored = (string)value;
            if (string.Equals(_value, stored, StringComparison.Ordinal))
            {
                return;
            }

            _value = stored;
            OnValueStored(value);
        }
    }

    /// <summary>Converts a property to its value.</summary>
    /// <param name="attributeRef">The property to read.</param>
    /// <returns>The value of the property.</returns>
    public static implicit operator string(PrintStringProperty attributeRef) => (string)attributeRef.Value;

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
