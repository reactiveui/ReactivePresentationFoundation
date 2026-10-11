// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Identifies the dispatcher publishing an owner-thread event.</summary>
public class DispatcherEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DispatcherEventArgs"/> class.</summary>
    /// <param name="dispatcher">The publishing dispatcher.</param>
    internal DispatcherEventArgs(Dispatcher dispatcher) => Dispatcher = dispatcher;

    /// <summary>Gets the dispatcher publishing the event.</summary>
    public Dispatcher Dispatcher { get; }
}
