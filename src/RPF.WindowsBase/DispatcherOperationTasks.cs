// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows.Threading;

/// <summary>Associates the tasks that dispatcher operations hand out with their operations, without a cost for operations whose task is never read.</summary>
internal static class DispatcherOperationTasks
{
    /// <summary>Maps each handed-out task to its operation for as long as the task is alive.</summary>
    private static readonly ConditionalWeakTable<Task, DispatcherOperation> Operations = [];

    /// <summary>Records the operation that owns a task before the task is handed to a caller.</summary>
    /// <param name="task">The completion task of the operation.</param>
    /// <param name="operation">The operation that owns the task.</param>
    /// <returns>The same task.</returns>
    internal static Task Track(Task task, DispatcherOperation operation)
    {
        _ = Operations.TryAdd(task, operation);
        return task;
    }

    /// <summary>Finds the dispatcher operation that handed out a task.</summary>
    /// <param name="task">The task to look up.</param>
    /// <returns>The owning operation, or <see langword="null"/> when the task did not come from a dispatcher operation.</returns>
    internal static DispatcherOperation? Find(Task task) => Operations.TryGetValue(task, out var operation) ? operation : null;
}
