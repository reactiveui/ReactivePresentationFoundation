// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Ole;

/// <summary>The exception for a predefined format that holds a type that may not be deserialized.</summary>
internal sealed class RestrictedTypeDeserializationException : NotSupportedException
{
    /// <summary>Initializes a new instance of the <see cref="RestrictedTypeDeserializationException"/> class.</summary>
    public RestrictedTypeDeserializationException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RestrictedTypeDeserializationException"/> class.</summary>
    /// <param name="message">The message.</param>
    public RestrictedTypeDeserializationException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RestrictedTypeDeserializationException"/> class.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public RestrictedTypeDeserializationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
