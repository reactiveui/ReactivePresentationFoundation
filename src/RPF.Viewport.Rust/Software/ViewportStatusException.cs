// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace RPF.Viewport.Rust.Software;

/// <summary>Carries a viewport status code from deep inside an operation to the call boundary. It never leaves the renderer.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ViewportStatusException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ViewportStatusException"/> class.</summary>
    public ViewportStatusException()
        : base("The viewport operation failed.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ViewportStatusException"/> class.</summary>
    /// <param name="message">The message.</param>
    public ViewportStatusException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ViewportStatusException"/> class.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The cause.</param>
    public ViewportStatusException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ViewportStatusException"/> class.</summary>
    /// <param name="status">The status the call reports.</param>
    internal ViewportStatusException(int status)
        : base($"Viewport status {status}") => Status = status;

    /// <summary>Gets the status the call reports.</summary>
    internal int Status { get; }

    /// <summary>Throws when a condition does not hold.</summary>
    /// <param name="condition">The condition that must be true.</param>
    /// <param name="status">The status to report when it is false.</param>
    internal static void Require(bool condition, int status)
    {
        if (condition)
        {
            return;
        }

        throw new ViewportStatusException(status);
    }
}
