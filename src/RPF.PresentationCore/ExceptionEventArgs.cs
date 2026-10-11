// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes a media playback failure.</summary>
public sealed class ExceptionEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ExceptionEventArgs"/> class.</summary>
    /// <param name="exception">The exception value.</param>
    internal ExceptionEventArgs(Exception exception) => ErrorException = exception;

    /// <summary>Gets the failure exception.</summary>
    public Exception ErrorException { get; }
}
