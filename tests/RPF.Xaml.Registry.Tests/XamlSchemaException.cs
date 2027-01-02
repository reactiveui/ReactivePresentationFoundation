// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Supplies the schema exception required by the linked reflector.</summary>
internal sealed class XamlSchemaException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="XamlSchemaException"/> class.</summary>
    public XamlSchemaException() { }

    /// <summary>Initializes a new instance of the <see cref="XamlSchemaException"/> class.</summary>
    /// <param name="message">The diagnostic message.</param>
    public XamlSchemaException(string message)
        : base(message) { }

    /// <summary>Initializes a new instance of the <see cref="XamlSchemaException"/> class.</summary>
    /// <param name="message">The diagnostic message.</param>
    /// <param name="innerException">The underlying exception.</param>
    public XamlSchemaException(string message, Exception innerException)
        : base(message, innerException) { }
}
