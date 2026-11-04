// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF;

/// <summary>Reports a missing runtime type registration in a trimmed or Native AOT application.</summary>
public sealed class RuntimeTypeRegistrationException : InvalidOperationException
{
    /// <summary>Initializes a new instance of the <see cref="RuntimeTypeRegistrationException"/> class.</summary>
    public RuntimeTypeRegistrationException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RuntimeTypeRegistrationException"/> class.</summary>
    /// <param name="message">The missing registration and its remedy.</param>
    public RuntimeTypeRegistrationException(string? message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RuntimeTypeRegistrationException"/> class.</summary>
    /// <param name="message">The missing registration and its remedy.</param>
    /// <param name="innerException">The exception that caused the registration failure.</param>
    public RuntimeTypeRegistrationException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
