// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintSystemAttributeValue.cpp.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing.IndexedProperties;

#nullable disable annotations

/// <summary>Represents a named print system attribute whose value is the event logging types of a print server.</summary>
[SuppressMessage("Usage", "CA2225", Justification = "WPF declares these conversion operators without named alternates.")]
public sealed class PrintServerLoggingProperty : PrintProperty
{
    /// <summary>Stores the value of the attribute.</summary>
    private PrintServerEventLoggingTypes _value;

    /// <summary>Initializes a new instance of the <see cref="PrintServerLoggingProperty"/> class without a value.</summary>
    /// <param name="attributeName">The name of the attribute.</param>
    public PrintServerLoggingProperty(string attributeName)
        : base(attributeName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServerLoggingProperty"/> class with a value.</summary>
    /// <param name="attributeName">The name of the attribute.</param>
    /// <param name="attributeValue">The value of the attribute, assigned through <see cref="Value"/>.</param>
    public PrintServerLoggingProperty(string attributeName, object attributeValue)
        : base(attributeName) =>
        Value = attributeValue;

    /// <summary>Gets or sets the value of the attribute.</summary>
    /// <remarks>A null value is ignored. A value of another type fails with <see cref="InvalidCastException"/>.</remarks>
    public override object Value
    {
        get => _value;
        set
        {
            if (value is null)
            {
                return;
            }

            var stored = (PrintServerEventLoggingTypes)value;
            if (_value == stored)
            {
                return;
            }

            _value = stored;
            OnValueStored(value);
        }
    }

    /// <summary>Converts a property to its value.</summary>
    /// <param name="attribRef">The property to read.</param>
    /// <returns>The value of the property.</returns>
    public static implicit operator PrintServerEventLoggingTypes(PrintServerLoggingProperty attribRef) => (PrintServerEventLoggingTypes)attribRef.Value;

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
