// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Servo.Native;

/// <summary>Reports a stable native adapter status with its ABI error text.</summary>
public sealed class AdapterFailureException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="AdapterFailureException"/> class.</summary>
    public AdapterFailureException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AdapterFailureException"/> class.</summary>
    /// <param name="message">The error text.</param>
    public AdapterFailureException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AdapterFailureException"/> class.</summary>
    /// <param name="message">The error text.</param>
    /// <param name="innerException">The underlying exception.</param>
    public AdapterFailureException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AdapterFailureException"/> class.</summary>
    /// <param name="statusCode">The native adapter status.</param>
    /// <param name="message">The error text.</param>
    public AdapterFailureException(int statusCode, string message)
        : base(message)
    {
        StatusCode = statusCode;
    }

    /// <summary>Gets the native adapter status.</summary>
    public int StatusCode { get; }
}
