// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintSystemAttributeValue.cpp.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing.IndexedProperties;

#nullable disable annotations

/// <summary>Represents a named print system attribute whose value is a print server.</summary>
[SuppressMessage("Usage", "CA2225", Justification = "WPF declares these conversion operators without named alternates.")]
public sealed class PrintServerProperty : PrintProperty
{
    /// <summary>Stores the value of the attribute.</summary>
    private PrintServer _value;

    /// <summary>Initializes a new instance of the <see cref="PrintServerProperty"/> class without a value.</summary>
    /// <param name="attributeName">The name of the attribute.</param>
    public PrintServerProperty(string attributeName)
        : base(attributeName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServerProperty"/> class with a value.</summary>
    /// <param name="attributeName">The name of the attribute.</param>
    /// <param name="attributeValue">The value of the attribute, assigned through <see cref="Value"/>.</param>
    public PrintServerProperty(string attributeName, object attributeValue)
        : base(attributeName) =>
        Value = attributeValue;

    /// <summary>Gets or sets the value of the attribute.</summary>
    /// <remarks>
    /// Only the print system assigns the print server, so setting the value from code fails with <see cref="InvalidOperationException"/>.
    /// As in WPF only an instance of exactly <see cref="PrintServer"/> is stored; an instance of a derived type is ignored.
    /// </remarks>
    public override object Value
    {
        get => _value;
        set
        {
            if (!IsInternallyInitialized)
            {
                throw new InvalidOperationException("The print server of a property is assigned by the print system.");
            }

            if (value?.GetType() != typeof(PrintServer))
            {
                return;
            }

            _value = (PrintServer)value;
            OnValueStored(value);
        }
    }

    /// <summary>Converts a property to its value.</summary>
    /// <param name="attribRef">The property to read.</param>
    /// <returns>The value of the property.</returns>
    public static implicit operator PrintServer(PrintServerProperty attribRef) => (PrintServer)attribRef.Value;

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
