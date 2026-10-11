// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintSystemAttributeValue.cpp.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing.IndexedProperties;

#nullable disable annotations

/// <summary>Represents a named print system attribute whose value is a byte array.</summary>
[SuppressMessage("Usage", "CA2225", Justification = "WPF declares these conversion operators without named alternates.")]
public sealed class PrintByteArrayProperty : PrintProperty
{
    /// <summary>Stores the value of the attribute.</summary>
    private byte[] _value;

    /// <summary>Initializes a new instance of the <see cref="PrintByteArrayProperty"/> class without a value.</summary>
    /// <param name="attributeName">The name of the attribute.</param>
    public PrintByteArrayProperty(string attributeName)
        : base(attributeName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintByteArrayProperty"/> class with a value.</summary>
    /// <param name="attributeName">The name of the attribute.</param>
    /// <param name="attributeValue">The value of the attribute, assigned through <see cref="Value"/>.</param>
    public PrintByteArrayProperty(string attributeName, object attributeValue)
        : base(attributeName) =>
        Value = attributeValue;

    /// <summary>Gets or sets the value of the attribute.</summary>
    /// <remarks>A value that is neither null nor a byte array is ignored.</remarks>
    public override object Value
    {
        get => _value;
        set
        {
            // Array covariance lets other element types pass a type test, so the exact type is compared.
            if (value is not null && value.GetType() != typeof(byte[]))
            {
                return;
            }

            if (ReferenceEquals(_value, value))
            {
                return;
            }

            _value = (byte[])value;

            // WPF reports a byte array to the owner only when the print system supplied it.
            OnValueStored(value, IsInternallyInitialized);
        }
    }

    /// <summary>Converts a property to its value.</summary>
    /// <param name="attribRef">The property to read.</param>
    /// <returns>The value of the property.</returns>
    public static implicit operator byte[](PrintByteArrayProperty attribRef) => (byte[])attribRef.Value;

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
