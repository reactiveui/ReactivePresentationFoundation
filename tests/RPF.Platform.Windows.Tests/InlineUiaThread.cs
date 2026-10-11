// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Tests;

/// <summary>A provider thread that runs the work on the calling thread and counts the calls, so that tests see that every provider call is marshalled.</summary>
internal sealed class InlineUiaThread : IUiaThread
{
    /// <summary>Gets the number of calls that were marshalled.</summary>
    internal int Calls { get; private set; }

    /// <inheritdoc/>
    public TResult Invoke<TState, TResult>(TState state, Func<TState, TResult> work)
    {
        Calls++;
        return work(state);
    }
}
