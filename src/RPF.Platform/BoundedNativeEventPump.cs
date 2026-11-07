// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Yields to the dispatcher even when native events keep arriving.</summary>
internal static class BoundedNativeEventPump
{
    /// <summary>The innermost stop scope on the current native event thread.</summary>
    [ThreadStatic]
    private static StopScope? _currentScope;

    /// <summary>Stops native event dispatch while a dialog's scoped condition is true.</summary>
    /// <param name="shouldStop">Checks the current dialog lifecycle.</param>
    /// <returns>A scope that restores the preceding condition when disposed.</returns>
    /// <remarks>Scopes are synchronous, thread-affine and disposed in nesting order. An inner scope temporarily replaces its parent.</remarks>
    internal static IDisposable EnterStopScope(Func<bool> shouldStop)
    {
        ArgumentNullException.ThrowIfNull(shouldStop);
        var scope = new StopScope(shouldStop, _currentScope);
        _currentScope = scope;
        return scope;
    }

    /// <summary>Processes at most the specified number of available events.</summary>
    /// <param name="processOne">Processes one event and returns false when the queue is empty.</param>
    /// <param name="limit">The maximum number of events in this pass.</param>
    internal static void Drain(Func<bool> processOne, int limit)
    {
        for (var count = 0; count < limit; count++)
        {
            if (ShouldStop() || !processOne())
            {
                break;
            }
        }
    }

    /// <summary>Checks the active dialog before removing another native event.</summary>
    /// <returns>Whether the current dialog has stopped.</returns>
    private static bool ShouldStop() => _currentScope?.Condition() == true;

    /// <summary>Restores the enclosing native event guard after nested work.</summary>
    /// <param name="condition">The stop condition for this scope.</param>
    /// <param name="previous">The enclosing scope.</param>
    private sealed class StopScope(Func<bool> condition, StopScope? previous) : IDisposable
    {
        /// <summary>Gets this scope's lifecycle condition.</summary>
        internal Func<bool> Condition { get; } = condition;

        /// <summary>Gets the enclosing scope.</summary>
        internal StopScope? Previous { get; } = previous;

        /// <inheritdoc />
        public void Dispose() => _currentScope = Previous;
    }
}
