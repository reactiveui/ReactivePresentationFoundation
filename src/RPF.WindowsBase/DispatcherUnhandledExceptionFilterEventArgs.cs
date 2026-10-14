// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Threading;

/// <summary>Controls whether a legacy callback failure enters dispatcher exception handling.</summary>
public sealed class DispatcherUnhandledExceptionFilterEventArgs : DispatcherEventArgs
{
    /// <summary>Stores the catch decision, preserving any subscriber's refusal.</summary>
    private bool _requestCatch = true;

    /// <summary>Initializes a new instance of the <see cref="DispatcherUnhandledExceptionFilterEventArgs"/> class.</summary>
    /// <param name="dispatcher">The publishing dispatcher.</param>
    /// <param name="exception">The callback failure.</param>
    internal DispatcherUnhandledExceptionFilterEventArgs(Dispatcher dispatcher, Exception exception)
        : base(dispatcher) => Exception = exception;

    /// <summary>Gets the callback exception.</summary>
    public Exception Exception { get; }

    /// <summary>Gets or sets whether to catch this failure; a prior refusal cannot be reversed.</summary>
    [SuppressMessage(
        "StyleSharp",
        "SST1420",
        Justification = "Public RequestCatch remarks require prior false to override later true; an auto-property would erase that behavior.")]
    public bool RequestCatch
    {
        get => _requestCatch;
        set => _requestCatch &= value;
    }
}
