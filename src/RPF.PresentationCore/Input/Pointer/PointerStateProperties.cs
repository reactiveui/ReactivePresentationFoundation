// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Publishes the read-only stylus and touch state properties of elements.</summary>
internal static class PointerStateProperties
{
    /// <summary>Identifies a stylus or touch state property.</summary>
    internal enum State
    {
        /// <summary>The IsStylusOver property.</summary>
        StylusOver,

        /// <summary>The IsStylusDirectlyOver property.</summary>
        StylusDirectlyOver,

        /// <summary>The IsStylusCaptured property.</summary>
        StylusCaptured,

        /// <summary>The IsStylusCaptureWithin property.</summary>
        StylusCaptureWithin,

        /// <summary>The AreAnyTouchesOver property.</summary>
        TouchOver,

        /// <summary>The AreAnyTouchesDirectlyOver property.</summary>
        TouchDirectlyOver,

        /// <summary>The AreAnyTouchesCaptured property.</summary>
        TouchCaptured,

        /// <summary>The AreAnyTouchesCapturedWithin property.</summary>
        TouchCapturedWithin,
    }

    /// <summary>Sets a state property of an element when the element can show it.</summary>
    /// <param name="element">The element, which may be a UIElement, a ContentElement or a UIElement3D, or null.</param>
    /// <param name="state">The property to set.</param>
    /// <param name="value">The new value.</param>
    internal static void Set(object? element, State state, bool value)
    {
        if (element is UIElement3D visual3D)
        {
            visual3D.SetDerivedReadOnlyBoolean(Key3D(state), _ => value);
        }
        else if (element is UIElement or ContentElement)
        {
            ((DependencyObject)element).SetDerivedReadOnlyBoolean(Key(state), _ => value);
        }
    }

    /// <summary>Gets the publication key of a state property of a UIElement or a ContentElement.</summary>
    /// <param name="state">The property.</param>
    /// <returns>The key.</returns>
    private static DependencyPropertyKey Key(State state) => state switch
    {
        State.StylusOver => UIElement.IsStylusOverPropertyKey,
        State.StylusDirectlyOver => UIElement.IsStylusDirectlyOverPropertyKey,
        State.StylusCaptured => UIElement.IsStylusCapturedPropertyKey,
        State.StylusCaptureWithin => UIElement.IsStylusCaptureWithinPropertyKey,
        State.TouchOver => UIElement.AreAnyTouchesOverPropertyKey,
        State.TouchDirectlyOver => UIElement.AreAnyTouchesDirectlyOverPropertyKey,
        State.TouchCaptured => UIElement.AreAnyTouchesCapturedPropertyKey,
        _ => UIElement.AreAnyTouchesCapturedWithinPropertyKey,
    };

    /// <summary>Gets the publication key of a state property of a UIElement3D.</summary>
    /// <param name="state">The property.</param>
    /// <returns>The key.</returns>
    private static DependencyPropertyKey Key3D(State state) => state switch
    {
        State.StylusOver => UIElement3D.IsStylusOverPropertyKey,
        State.StylusDirectlyOver => UIElement3D.IsStylusDirectlyOverPropertyKey,
        State.StylusCaptured => UIElement3D.IsStylusCapturedPropertyKey,
        State.StylusCaptureWithin => UIElement3D.IsStylusCaptureWithinPropertyKey,
        State.TouchOver => UIElement3D.AreAnyTouchesOverPropertyKey,
        State.TouchDirectlyOver => UIElement3D.AreAnyTouchesDirectlyOverPropertyKey,
        State.TouchCaptured => UIElement3D.AreAnyTouchesCapturedPropertyKey,
        _ => UIElement3D.AreAnyTouchesCapturedWithinPropertyKey,
    };
}
