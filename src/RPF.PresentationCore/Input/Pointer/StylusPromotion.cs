// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Records the stylus whose input is being promoted to the mouse, so the mouse events that result report it as their stylus device.</summary>
internal static class StylusPromotion
{
    /// <summary>Stores the stylus that is being promoted on this thread.</summary>
    [ThreadStatic]
    private static StylusDevice? _current;

    /// <summary>Gets the stylus whose input is being promoted to the mouse, or null when the mouse input is real mouse input.</summary>
    internal static StylusDevice? Current => _current;

    /// <summary>Starts a promotion to the mouse on behalf of a stylus.</summary>
    /// <param name="stylus">The stylus to report on the mouse events.</param>
    /// <returns>The stylus that was being promoted before, to pass to <see cref="Exit"/>.</returns>
    internal static StylusDevice? Enter(StylusDevice stylus)
    {
        var previous = _current;
        _current = stylus;
        return previous;
    }

    /// <summary>Ends a promotion to the mouse.</summary>
    /// <param name="previous">The stylus that was being promoted before the promotion started.</param>
    internal static void Exit(StylusDevice? previous) => _current = previous;
}
