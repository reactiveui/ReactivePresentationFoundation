// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Provides input forwarding on the session owner thread.</content>
public sealed partial class ServoBrowserSession
{
    /// <summary>The maximum UTF-8 byte count of an input string.</summary>
    private const int MaximumInputBytes = 65_536;

    /// <summary>The largest native pointer button identifier.</summary>
    private const int MaximumPointerButton = 65_535;

    /// <summary>The largest DOM key location.</summary>
    private const int MaximumKeyLocation = 3;

    /// <summary>The native pointer move action.</summary>
    private const uint PointerMoveAction = 0;

    /// <summary>The native pointer press action.</summary>
    private const uint PointerPressAction = 1;

    /// <summary>The native pointer release action.</summary>
    private const uint PointerReleaseAction = 2;

    /// <summary>The native pointer leave action.</summary>
    private const uint PointerLeaveAction = 3;

    /// <summary>The supported keyboard modifier mask.</summary>
    private const ServoKeyModifiers SupportedKeyModifiers = ServoKeyModifiers.Shift | ServoKeyModifiers.Control | ServoKeyModifiers.Alt | ServoKeyModifiers.Meta;

    /// <summary>The strict input text codec.</summary>
    private static readonly UTF8Encoding InputEncoding = new(false, true);

    /// <summary>Changes browser focus on the session owner thread.</summary>
    /// <param name="focused">Whether the browser has keyboard focus.</param>
    public void SetFocused(bool focused)
    {
        VerifyAvailable();
        ThrowIfFailed(NativeMethods.SetFocus(_handle, focused ? 1U : 0U));
    }

    /// <summary>Moves the pointer within the browser viewport on the session owner thread.</summary>
    /// <param name="x">The horizontal position, finite and within the single-precision range.</param>
    /// <param name="y">The vertical position, finite and within the single-precision range.</param>
    public void PointerMove(double x, double y) => SendPointer(PointerMoveAction, x, y, 0);

    /// <summary>Presses the primary pointer button on the session owner thread.</summary>
    /// <param name="x">The horizontal viewport position.</param>
    /// <param name="y">The vertical viewport position.</param>
    public void PointerPress(double x, double y) => PointerPress(x, y, 0);

    /// <summary>Presses a pointer button on the session owner thread.</summary>
    /// <param name="x">The horizontal position, finite and within the single-precision range.</param>
    /// <param name="y">The vertical position, finite and within the single-precision range.</param>
    /// <param name="button">The DOM button identifier: 0 primary, 1 auxiliary, 2 secondary, 3 back, 4 forward, or 5 through 65535 for other buttons.</param>
    public void PointerPress(double x, double y, int button) => SendPointer(PointerPressAction, x, y, button);

    /// <summary>Releases the primary pointer button on the session owner thread.</summary>
    /// <param name="x">The horizontal viewport position.</param>
    /// <param name="y">The vertical viewport position.</param>
    public void PointerRelease(double x, double y) => PointerRelease(x, y, 0);

    /// <summary>Releases a pointer button on the session owner thread.</summary>
    /// <param name="x">The horizontal position, finite and within the single-precision range.</param>
    /// <param name="y">The vertical position, finite and within the single-precision range.</param>
    /// <param name="button">The DOM button identifier, between 0 and 65535.</param>
    public void PointerRelease(double x, double y, int button) => SendPointer(PointerReleaseAction, x, y, button);

    /// <summary>Reports that the pointer left the browser viewport on the session owner thread.</summary>
    public void PointerLeave() => SendPointer(PointerLeaveAction, 0, 0, 0);

    /// <summary>Forwards wheel movement on the session owner thread.</summary>
    /// <param name="x">The horizontal position, finite and within the single-precision range.</param>
    /// <param name="y">The vertical position, finite and within the single-precision range.</param>
    /// <param name="deltaX">The finite horizontal movement in the specified unit.</param>
    /// <param name="deltaY">The finite vertical movement in the specified unit.</param>
    /// <param name="mode">The movement unit.</param>
    public void Wheel(double x, double y, double deltaX, double deltaY, ServoWheelDeltaMode mode)
    {
        ValidateInputCoordinate(x, nameof(x));
        ValidateInputCoordinate(y, nameof(y));
        ValidateFiniteInput(deltaX, nameof(deltaX));
        ValidateFiniteInput(deltaY, nameof(deltaY));
        if (mode is not (ServoWheelDeltaMode.Pixel or ServoWheelDeltaMode.Line or ServoWheelDeltaMode.Page))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        VerifyAvailable();
        ThrowIfFailed(NativeMethods.Wheel(_handle, x, y, deltaX, deltaY, (uint)mode));
    }

    /// <summary>Forwards a DOM keyboard event on the session owner thread.</summary>
    /// <param name="down">Whether the key is pressed rather than released.</param>
    /// <param name="key">The DOM key value, strict UTF-8 encodable and at most 65536 bytes; embedded NUL characters are permitted.</param>
    /// <param name="code">The DOM physical key code, strict UTF-8 encodable and at most 65536 bytes; embedded NUL characters are permitted.</param>
    /// <param name="modifiers">The pressed modifier mask.</param>
    /// <param name="location">The DOM location: 0 standard, 1 left, 2 right, or 3 numeric keypad.</param>
    /// <param name="repeat">Whether this repeats a held key.</param>
    /// <param name="composing">Whether input method composition is active.</param>
    /// <exception cref="ArgumentException">Input text exceeds the limit or cannot be encoded as strict UTF-8.</exception>
    public void Keyboard(bool down, string key, string code, ServoKeyModifiers modifiers, int location, bool repeat, bool composing)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(code);
        if ((modifiers & ~SupportedKeyModifiers) != ServoKeyModifiers.None)
        {
            throw new ArgumentOutOfRangeException(nameof(modifiers));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(location);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(location, MaximumKeyLocation);
        VerifyAvailable();
        var keyBytes = EncodeInputText(key, nameof(key));
        var codeBytes = EncodeInputText(code, nameof(code));
        KeyboardInputMetadata metadata = new(down ? 1U : 0U, (uint)modifiers, (uint)location, repeat ? 1U : 0U, composing ? 1U : 0U);
        SendKeyboard(_handle, metadata, keyBytes, codeBytes);
    }

    /// <summary>Forwards an input method composition transition on the session owner thread.</summary>
    /// <param name="state">The composition transition.</param>
    /// <param name="text">Strict UTF-8 encodable text of at most 65536 bytes, including embedded NUL characters; dismissal requires empty text.</param>
    /// <exception cref="ArgumentException">Text exceeds the limit, cannot be encoded as strict UTF-8, or accompanies dismissal.</exception>
    public void Composition(ServoCompositionState state, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (state is not (ServoCompositionState.Start or ServoCompositionState.Update or ServoCompositionState.End or ServoCompositionState.Dismiss))
        {
            throw new ArgumentOutOfRangeException(nameof(state));
        }

        if (state == ServoCompositionState.Dismiss && text.Length != 0)
        {
            throw new ArgumentException("Composition dismissal requires empty text.", nameof(text));
        }

        VerifyAvailable();
        SendComposition(_handle, state, EncodeInputText(text, nameof(text)));
    }

    /// <summary>Rejects nonfinite input values.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="name">The argument name.</param>
    private static void ValidateFiniteInput(double value, string name)
    {
        if (double.IsFinite(value))
        {
            return;
        }

        throw new ArgumentOutOfRangeException(name, "A finite input value is required.");
    }

    /// <summary>Checks coordinates before the engine converts them to single precision.</summary>
    /// <param name="value">The coordinate.</param>
    /// <param name="name">The argument name.</param>
    private static void ValidateInputCoordinate(double value, string name)
    {
        ValidateFiniteInput(value, name);
        ArgumentOutOfRangeException.ThrowIfLessThan(value, -float.MaxValue, name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, float.MaxValue, name);
    }

    /// <summary>Encodes bounded input strings without terminating at embedded NUL characters.</summary>
    /// <param name="text">The input text.</param>
    /// <param name="name">The argument name.</param>
    /// <returns>The strict UTF-8 bytes.</returns>
    private static byte[] EncodeInputText(string text, string name)
    {
        try
        {
            if (InputEncoding.GetByteCount(text) > MaximumInputBytes)
            {
                throw new ArgumentException("Input text exceeds 65536 UTF-8 bytes.", name);
            }

            return InputEncoding.GetBytes(text);
        }
        catch (EncoderFallbackException exception)
        {
            throw new ArgumentException("Input text cannot be encoded as strict UTF-8.", name, exception);
        }
    }

    /// <summary>Forwards a keyboard packet while both UTF-8 buffers remain pinned.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="metadata">The keyboard event metadata.</param>
    /// <param name="key">The DOM key bytes.</param>
    /// <param name="code">The DOM code bytes.</param>
    private static unsafe void SendKeyboard(ulong handle, KeyboardInputMetadata metadata, byte[] key, byte[] code)
    {
        fixed (byte* keyPointer = key)
        {
            fixed (byte* codePointer = code)
            {
                NativeKeyboardInput packet = new(metadata, keyPointer, (nuint)key.Length, codePointer, (nuint)code.Length);
                ThrowIfFailed(NativeMethods.Keyboard(handle, &packet));
            }
        }
    }

    /// <summary>Forwards a composition while its UTF-8 buffer remains pinned.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="state">The composition transition.</param>
    /// <param name="text">The UTF-8 bytes.</param>
    private static unsafe void SendComposition(ulong handle, ServoCompositionState state, byte[] text)
    {
        fixed (byte* pointer = text)
        {
            ThrowIfFailed(NativeMethods.Composition(handle, (uint)state, pointer, (nuint)text.Length));
        }
    }

    /// <summary>Validates and forwards a pointer action.</summary>
    /// <param name="action">The native pointer action.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="button">The DOM button identifier.</param>
    /// <param name="modifiers">The explicit snapshot, or null for legacy input.</param>
    private void SendPointer(uint action, double x, double y, int button, ServoKeyModifiers? modifiers = null)
    {
        ValidateInputCoordinate(x, nameof(x));
        ValidateInputCoordinate(y, nameof(y));
        ArgumentOutOfRangeException.ThrowIfNegative(button);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(button, MaximumPointerButton);
        if (modifiers is { } snapshot)
        {
            ValidatePointerModifiers(snapshot);
            VerifyAvailable();
            ThrowIfFailed(NativeMethods.PointerWithModifiers(_handle, action, button, x, y, (uint)snapshot));
            return;
        }

        VerifyAvailable();
        ThrowIfFailed(NativeMethods.Pointer(_handle, action, button, x, y));
    }
}
