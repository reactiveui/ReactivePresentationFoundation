// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>Reports a fatal protocol error raised by the compositor or detected in its byte stream.</summary>
public sealed class WaylandProtocolException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="WaylandProtocolException"/> class.</summary>
    public WaylandProtocolException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="WaylandProtocolException"/> class.</summary>
    /// <param name="message">The error message.</param>
    public WaylandProtocolException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="WaylandProtocolException"/> class.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The underlying failure.</param>
    public WaylandProtocolException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
