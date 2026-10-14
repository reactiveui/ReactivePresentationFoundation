// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Forwards modifier snapshots captured with pointer and wheel packets.</content>
public sealed partial class ServoBrowserSession
{
    /// <summary>Forwards PointerMove with its captured modifiers.</summary>
    /// <param name="x">The pointer x value.</param>
    /// <param name="y">The pointer y value.</param>
    /// <param name="modifiers">The captured DOM modifier flags.</param>
    public void PointerMove(double x, double y, ServoKeyModifiers modifiers) => SendPointer(PointerMoveAction, x, y, 0, modifiers);

    /// <summary>Forwards PointerPress with its captured modifiers.</summary>
    /// <param name="x">The pointer x value.</param>
    /// <param name="y">The pointer y value.</param>
    /// <param name="button">The pointer button value.</param>
    /// <param name="modifiers">The captured DOM modifier flags.</param>
    public void PointerPress(double x, double y, int button, ServoKeyModifiers modifiers) => SendPointer(PointerPressAction, x, y, button, modifiers);

    /// <summary>Forwards PointerRelease with its captured modifiers.</summary>
    /// <param name="x">The pointer x value.</param>
    /// <param name="y">The pointer y value.</param>
    /// <param name="button">The pointer button value.</param>
    /// <param name="modifiers">The captured DOM modifier flags.</param>
    public void PointerRelease(double x, double y, int button, ServoKeyModifiers modifiers) => SendPointer(PointerReleaseAction, x, y, button, modifiers);

    /// <summary>Forwards PointerLeave with its captured modifiers.</summary>
    /// <param name="modifiers">The captured DOM modifier flags.</param>
    public void PointerLeave(ServoKeyModifiers modifiers) => SendPointer(PointerLeaveAction, 0, 0, 0, modifiers);

    /// <summary>Forwards PointerCancel with its captured modifiers.</summary>
    /// <param name="modifiers">The captured DOM modifier flags.</param>
    public void PointerCancel(ServoKeyModifiers modifiers) => SendPointer(PointerCancelAction, 0, 0, 0, modifiers);

    /// <summary>Forwards wheel motion with its captured modifiers.</summary>
    /// <param name="x">The horizontal viewport position.</param>
    /// <param name="y">The vertical viewport position.</param>
    /// <param name="deltaX">The horizontal motion.</param>
    /// <param name="deltaY">The vertical motion.</param>
    /// <param name="mode">The motion unit.</param>
    /// <param name="modifiers">The captured DOM modifier flags.</param>
    public void Wheel(double x, double y, double deltaX, double deltaY, ServoWheelDeltaMode mode, ServoKeyModifiers modifiers)
    {
        ValidateInputCoordinate(x, nameof(x));
        ValidateInputCoordinate(y, nameof(y));
        ValidateFiniteInput(deltaX, nameof(deltaX));
        ValidateFiniteInput(deltaY, nameof(deltaY));
        ValidatePointerModifiers(modifiers);
        if (mode is not (ServoWheelDeltaMode.Pixel or ServoWheelDeltaMode.Line or ServoWheelDeltaMode.Page))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        VerifyAvailable();
        ThrowIfFailed(NativeMethods.WheelWithModifiers(_handle, x, y, deltaX, deltaY, (uint)mode, (uint)modifiers));
    }

    /// <summary>Rejects modifier bits outside the supported DOM flags.</summary>
    /// <param name="modifiers">The captured flags.</param>
    private static void ValidatePointerModifiers(ServoKeyModifiers modifiers)
    {
        if ((modifiers & ~SupportedKeyModifiers) == ServoKeyModifiers.None)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(modifiers));
    }
}
