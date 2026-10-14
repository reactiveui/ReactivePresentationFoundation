// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Exposes a failed legacy callback and whether its failure was handled.</summary>
public sealed class DispatcherUnhandledExceptionEventArgs : DispatcherEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DispatcherUnhandledExceptionEventArgs"/> class.</summary>
    /// <param name="dispatcher">The publishing dispatcher.</param>
    /// <param name="exception">The callback failure.</param>
    internal DispatcherUnhandledExceptionEventArgs(Dispatcher dispatcher, Exception exception)
        : base(dispatcher) => Exception = exception;

    /// <summary>Gets the callback exception.</summary>
    public Exception Exception { get; }

    /// <summary>Gets or sets whether the dispatcher should continue after this failure.</summary>
    public bool Handled { get; set; }
}
