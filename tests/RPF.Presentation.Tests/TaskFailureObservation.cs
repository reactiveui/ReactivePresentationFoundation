// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Inspects a fault without itself observing the task exception.</summary>
internal static class TaskFailureObservation
{
    /// <summary>Checks the runtime exception-holder state before a test consumes the exception.</summary>
    /// <param name="task">The completed faulted task.</param>
    /// <returns>Whether its exception was observed.</returns>
    internal static bool IsObserved(Task task)
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var properties = typeof(Task).GetField("m_contingentProperties", Flags)!.GetValue(task)!;
        var holder = properties.GetType().GetField("m_exceptionsHolder", Flags)!.GetValue(properties)!;
        return (bool)holder.GetType().GetField("m_isHandled", Flags)!.GetValue(holder)!;
    }
}
