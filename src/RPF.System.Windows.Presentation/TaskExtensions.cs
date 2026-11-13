// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Presentation/System/Windows/Threading/TaskExtensions.cs.
namespace System.Windows.Threading;

/// <summary>Relates tasks to the dispatcher operations that produced them.</summary>
public static class TaskExtensions
{
    /// <summary>Extends a task with dispatcher operation queries.</summary>
    /// <param name="this">The task to inspect.</param>
    extension(Task @this)
    {
        /// <summary>Determines whether the task was handed out by a dispatcher operation.</summary>
        /// <returns><see langword="true"/> when the task belongs to a dispatcher operation; otherwise, <see langword="false"/>.</returns>
        public bool IsDispatcherOperationTask()
        {
            ArgumentNullException.ThrowIfNull(@this);
            return DispatcherOperationTasks.Find(@this) is not null;
        }

        /// <summary>Waits without limit for the dispatcher operation behind the task.</summary>
        /// <returns>The status of the operation.</returns>
        public DispatcherOperationStatus DispatcherOperationWait() => DispatcherOperationWait(@this, Timeout.InfiniteTimeSpan);

        /// <summary>Waits for the dispatcher operation behind the task for at most the given time.</summary>
        /// <param name="timeout">The longest time to wait.</param>
        /// <returns>The status of the operation.</returns>
        public DispatcherOperationStatus DispatcherOperationWait(TimeSpan timeout)
        {
            ArgumentNullException.ThrowIfNull(@this);
            var operation = DispatcherOperationTasks.Find(@this) ?? throw new NotSupportedException();
            return operation.Wait(timeout);
        }
    }
}
