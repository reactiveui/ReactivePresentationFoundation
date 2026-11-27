// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Converts the modifier keys and mouse buttons of a drag on macOS to the key states of a WPF drag event.</summary>
internal static class MacDragKeyStates
{
    /// <summary>The bit of <c>NSEventModifierFlagShift</c>.</summary>
    internal const ulong ShiftFlag = 1UL << 17;

    /// <summary>The bit of <c>NSEventModifierFlagControl</c>.</summary>
    internal const ulong ControlFlag = 1UL << 18;

    /// <summary>The bit of <c>NSEventModifierFlagOption</c>.</summary>
    internal const ulong OptionFlag = 1UL << 19;

    /// <summary>The bit of the left button in <c>NSEvent.pressedMouseButtons</c>.</summary>
    internal const ulong LeftButton = 1;

    /// <summary>The bit of the right button in <c>NSEvent.pressedMouseButtons</c>.</summary>
    internal const ulong RightButton = 1UL << 1;

    /// <summary>The bit of the middle button in <c>NSEvent.pressedMouseButtons</c>.</summary>
    internal const ulong MiddleButton = 1UL << 2;

    /// <summary>Converts the keys and buttons held during a drag.</summary>
    /// <param name="modifierFlags">The modifier flags of the drag, as <c>NSEventModifierFlags</c>.</param>
    /// <param name="pressedButtons">The mouse buttons held, as the mask of <c>NSEvent.pressedMouseButtons</c>.</param>
    /// <returns>
    /// The states; Shift, Control and Option map to the shift, control and alt states. The Command key has no counterpart. When no button is reported,
    /// the left button is assumed, because a drag runs while the button that started it is held.
    /// </returns>
    internal static DragDropKeyStates From(ulong modifierFlags, ulong pressedButtons)
    {
        var states = DragDropKeyStates.None;
        states |= (pressedButtons & LeftButton) != 0 || (pressedButtons & (RightButton | MiddleButton)) == 0 ? DragDropKeyStates.LeftMouseButton : 0;
        states |= (pressedButtons & RightButton) != 0 ? DragDropKeyStates.RightMouseButton : 0;
        states |= (pressedButtons & MiddleButton) != 0 ? DragDropKeyStates.MiddleMouseButton : 0;
        states |= (modifierFlags & ShiftFlag) != 0 ? DragDropKeyStates.ShiftKey : 0;
        states |= (modifierFlags & ControlFlag) != 0 ? DragDropKeyStates.ControlKey : 0;
        states |= (modifierFlags & OptionFlag) != 0 ? DragDropKeyStates.AltKey : 0;
        return states;
    }
}
