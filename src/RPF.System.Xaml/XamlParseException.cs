// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Serialization;

namespace System.Xaml;

/// <summary>Represents an error encountered while parsing XAML.</summary>
#nullable disable annotations
public class XamlParseException : XamlException
{
    /// <summary>Initializes a new instance of the <see cref="XamlParseException"/> class.</summary>
    public XamlParseException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlParseException"/> class with an error message.</summary>
    /// <param name="message">The error message.</param>
    public XamlParseException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlParseException"/> class with an error message and cause.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The exception that caused the parse error.</param>
    public XamlParseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlParseException"/> class with source coordinates.</summary>
    /// <param name="message">The parser grammar error.</param>
    /// <param name="innerException">The underlying parsing error, if any.</param>
    /// <param name="lineNumber">The source line number.</param>
    /// <param name="linePosition">The source line position.</param>
    internal XamlParseException(string message, Exception innerException, int lineNumber, int linePosition)
        : base(message, innerException, lineNumber, linePosition)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlParseException"/> class from serialized exception data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
    protected XamlParseException(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
    }
}
#nullable restore annotations
