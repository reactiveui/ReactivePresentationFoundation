// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Provides event data for dispatcher processing hooks.</summary>
#nullable disable annotations
public sealed class DispatcherHookEventArgs : EventArgs
{
    /// <summary>Stores the operation associated with the event.</summary>
    private readonly DispatcherOperation _operation;

    /// <summary>Initializes a new instance of the <see cref="DispatcherHookEventArgs"/> class.</summary>
    /// <param name="operation">The operation associated with the event.</param>
    public DispatcherHookEventArgs(DispatcherOperation operation) => _operation = operation;

    /// <summary>Gets the dispatcher associated with this event.</summary>
    public Dispatcher Dispatcher => Operation.Dispatcher;

    /// <summary>Gets the operation associated with this event.</summary>
    public DispatcherOperation Operation => _operation;
}
