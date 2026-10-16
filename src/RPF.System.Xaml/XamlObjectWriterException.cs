// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Serialization;

namespace System.Xaml;

/// <summary>Represents an error encountered while writing XAML objects.</summary>
#nullable disable annotations
public class XamlObjectWriterException : XamlException
{
    /// <summary>Initializes a new instance of the <see cref="XamlObjectWriterException"/> class.</summary>
    public XamlObjectWriterException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlObjectWriterException"/> class with an error message.</summary>
    /// <param name="message">The error message.</param>
    public XamlObjectWriterException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlObjectWriterException"/> class with an error message and cause.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The exception that caused the object writer error.</param>
    public XamlObjectWriterException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlObjectWriterException"/> class from serialized exception data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
    protected XamlObjectWriterException(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
    }
}
#nullable restore annotations
