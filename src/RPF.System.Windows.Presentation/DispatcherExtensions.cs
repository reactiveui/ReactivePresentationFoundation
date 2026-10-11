// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Presentation/System/Windows/Threading/DispatcherExtensions.cs.
using System.ComponentModel;

namespace System.Windows.Threading;

/// <summary>Provides the Action-based dispatcher calls that predate the instance overloads of the same shape.</summary>
public static class DispatcherExtensions
{
    /// <summary>Extends a dispatcher with the Action-based calls.</summary>
    /// <param name="dispatcher">The dispatcher that runs the action.</param>
    extension(Dispatcher dispatcher)
    {
        /// <summary>Queues an action on the dispatcher at normal priority.</summary>
        /// <param name="action">The action to run.</param>
        /// <returns>The queued operation.</returns>
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public DispatcherOperation BeginInvoke(Action action)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            return dispatcher.BeginInvoke(action, DispatcherPriority.Normal);
        }

        /// <summary>Queues an action on the dispatcher at the given priority.</summary>
        /// <param name="action">The action to run.</param>
        /// <param name="priority">The priority of the action.</param>
        /// <returns>The queued operation.</returns>
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public DispatcherOperation BeginInvoke(Action action, DispatcherPriority priority)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            return dispatcher.BeginInvoke((Delegate)action, priority);
        }

        /// <summary>Runs an action on the dispatcher and waits for it.</summary>
        /// <param name="action">The action to run.</param>
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public void Invoke(Action action)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            _ = dispatcher.Invoke((Delegate)action);
        }

        /// <summary>Runs an action on the dispatcher at the given priority and waits for it.</summary>
        /// <param name="action">The action to run.</param>
        /// <param name="priority">The priority of the action.</param>
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public void Invoke(Action action, DispatcherPriority priority)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            _ = dispatcher.Invoke((Delegate)action, priority);
        }

        /// <summary>Runs an action on the dispatcher and waits for it for at most the given time.</summary>
        /// <param name="action">The action to run.</param>
        /// <param name="timeout">The longest time to wait for the action to start.</param>
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public void Invoke(Action action, TimeSpan timeout)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            _ = dispatcher.Invoke((Delegate)action, timeout);
        }

        /// <summary>Runs an action on the dispatcher at the given priority and waits for it for at most the given time.</summary>
        /// <param name="action">The action to run.</param>
        /// <param name="timeout">The longest time to wait for the action to start.</param>
        /// <param name="priority">The priority of the action.</param>
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public void Invoke(Action action, TimeSpan timeout, DispatcherPriority priority)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            _ = dispatcher.Invoke((Delegate)action, timeout, priority);
        }
    }
}
