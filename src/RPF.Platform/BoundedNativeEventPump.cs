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

    /// <summary>The number of native event callbacks currently executing on this thread.</summary>
    [ThreadStatic]
    private static int _dispatchDepth;

    /// <summary>Stops native event dispatch while a dialog's scoped condition is true.</summary>
    /// <param name="shouldStop">Checks the current dialog lifecycle.</param>
    /// <param name="frameDepth">Optionally reads the owner dispatcher frame depth.</param>
    /// <returns>A scope that restores the preceding condition when disposed.</returns>
    /// <remarks>Scopes are synchronous, thread-affine and disposed in nesting order. An inner scope temporarily replaces its parent.</remarks>
    internal static IDisposable EnterStopScope(Func<bool> shouldStop, Func<int>? frameDepth = null)
    {
        ArgumentNullException.ThrowIfNull(shouldStop);
        var scope = new StopScope(shouldStop, _currentScope, _dispatchDepth, frameDepth);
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
            if (ShouldStop() || !ProcessOne(processOne))
            {
                break;
            }
        }
    }

    /// <summary>Checks the active dialog before removing another native event.</summary>
    /// <returns>Whether the current dialog has stopped.</returns>
    private static bool ShouldStop() => _currentScope is { } scope && scope.Depth == _dispatchDepth && scope.IsCurrentFrame() && scope.Condition();

    /// <summary>Runs one event while allowing it to enter an independent nested event loop.</summary>
    /// <param name="processOne">The native event operation.</param>
    /// <returns>Whether an event was processed.</returns>
    private static bool ProcessOne(Func<bool> processOne)
    {
        _dispatchDepth++;
        try
        {
            return processOne();
        }
        finally
        {
            _dispatchDepth--;
        }
    }

    /// <summary>Restores the enclosing native event guard after nested work.</summary>
    /// <param name="condition">The stop condition for this scope.</param>
    /// <param name="previous">The enclosing scope.</param>
    /// <param name="depth">The event callback depth at which the scope was entered.</param>
    /// <param name="frameDepth">The optional owner dispatcher frame depth reader.</param>
    private sealed class StopScope(Func<bool> condition, StopScope? previous, int depth, Func<int>? frameDepth) : IDisposable
    {
        /// <summary>The dispatcher frame depth captured when this scope was entered.</summary>
        private readonly int _frameDepth = frameDepth?.Invoke() ?? 0;

        /// <summary>Gets this scope's lifecycle condition.</summary>
        internal Func<bool> Condition { get; } = condition;

        /// <summary>Gets the enclosing scope.</summary>
        internal StopScope? Previous { get; } = previous;

        /// <summary>Gets the event callback depth that owns this scope.</summary>
        internal int Depth { get; } = depth;

        /// <inheritdoc />
        public void Dispose() => _currentScope = Previous;

        /// <summary>Checks that execution has returned to the frame that owns this scope.</summary>
        /// <returns>Whether this is the captured frame depth.</returns>
        internal bool IsCurrentFrame() => frameDepth is null || frameDepth() == _frameDepth;
    }
}
