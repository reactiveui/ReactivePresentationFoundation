// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Platform;

/// <summary>Routes the presses and releases of the mouse buttons other than the primary one.</summary>
internal sealed partial class WindowInputDispatcher
{
    /// <summary>Routes the press of a button; the primary button also starts the gesture of the control it presses.</summary>
    /// <param name="position">The root-local position.</param>
    /// <param name="button">The button that was pressed.</param>
    /// <param name="nativeGestureGeneration">The native gesture identity, or zero for managed input.</param>
    internal void PointerPressed(Point position, MouseButton button, ulong nativeGestureGeneration = 0)
    {
        if (button == MouseButton.Left)
        {
            PointerPressed(position, nativeGestureGeneration);
            return;
        }

        root.VerifyAccess();
        ValidatePosition(position);
        if (FindButtonTarget(position) is not { } target)
        {
            return;
        }

        target.DispatchPointerPressed(LocalPosition(target, position), button);
    }

    /// <summary>Routes the release of a button; the primary button also ends the gesture of the control it pressed.</summary>
    /// <param name="position">The root-local position.</param>
    /// <param name="button">The button that was released.</param>
    internal void PointerReleased(Point position, MouseButton button)
    {
        if (button == MouseButton.Left)
        {
            PointerReleased(position);
            return;
        }

        root.VerifyAccess();
        ValidatePosition(position);

        // A release must always reach the mouse device, or a button would stay down when its element became disabled meanwhile.
        var target = FindButtonTarget(position) ?? root;
        target.DispatchPointerReleased(LocalPosition(target, position), button);
    }

    /// <summary>Finds the element that raises a press or release of a non-primary button: the element under the pointer, or the window while the mouse is captured.</summary>
    /// <param name="position">The root-local point.</param>
    /// <returns>The element that raises the input, which sends it to the element that holds the mouse capture.</returns>
    private UIElement? FindButtonTarget(Point position) =>
        FindWheelTarget(position) ?? (Mouse.Captured is { } captured && BelongsToRoot(captured) ? root : null);
}
