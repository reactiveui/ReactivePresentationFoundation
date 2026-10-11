// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Delivers correlated committed text without fabricating composition.</content>
public sealed partial class ServoBrowserSession
{
    /// <summary>Forwards a keyboard event with character insertion deferred to committed text.</summary>
    /// <param name="down">Whether the key is pressed.</param>
    /// <param name="key">The layout-resolved DOM key when available.</param>
    /// <param name="code">The physical DOM key code.</param>
    /// <param name="modifiers">The held modifier mask.</param>
    /// <param name="location">The DOM key location from zero through three.</param>
    /// <param name="repeat">Whether the press repeats.</param>
    /// <param name="stroke">The nonzero identifier shared with its text commit.</param>
    public void KeyboardForText(bool down, string key, string code, ServoKeyModifiers modifiers, int location, bool repeat, ulong stroke)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(code);
        ArgumentOutOfRangeException.ThrowIfZero(stroke);
        if ((modifiers & ~SupportedKeyModifiers) != ServoKeyModifiers.None)
        {
            throw new ArgumentOutOfRangeException(nameof(modifiers));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(location);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(location, MaximumKeyLocation);
        VerifyAvailable();
        var keyBytes = EncodeInputText(key, nameof(key));
        var codeBytes = EncodeInputText(code, nameof(code));
        KeyboardInputMetadata metadata = new(down ? 1U : 0U, (uint)modifiers, (uint)location, repeat ? 1U : 0U, 0);
        SendExternalKeyboard(_handle, metadata, keyBytes, codeBytes, stroke);
    }

    /// <summary>Commits standalone ordinary text independently of keyboard events.</summary>
    /// <param name="text">Strict UTF-8 text of at most 65536 bytes.</param>
    public void CommitText(string text) => CommitText(text, 0);

    /// <summary>Commits ordinary text, honoring cancellation of its correlated keyboard event.</summary>
    /// <param name="text">Strict UTF-8 text of at most 65536 bytes.</param>
    /// <param name="stroke">The keyboard correlation identifier, or zero for standalone text.</param>
    public void CommitText(string text, ulong stroke)
    {
        ArgumentNullException.ThrowIfNull(text);
        VerifyAvailable();
        SendCommittedText(_handle, stroke, EncodeInputText(text, nameof(text)));
    }

    /// <summary>Clears any outstanding keyboard to text correlation on the owner thread.</summary>
    public void ClearTextInput()
    {
        VerifyAvailable();
        ThrowIfFailed(NativeMethods.ClearText(_handle));
    }

    /// <summary>Pins both keyboard buffers during external text delivery.</summary>
    /// <param name="handle">The native handle.</param>
    /// <param name="metadata">The keyboard metadata.</param>
    /// <param name="key">The key bytes.</param>
    /// <param name="code">The code bytes.</param>
    /// <param name="stroke">The correlation identifier.</param>
    private static unsafe void SendExternalKeyboard(ulong handle, KeyboardInputMetadata metadata, byte[] key, byte[] code, ulong stroke)
    {
        fixed (byte* keyPointer = key)
        {
            fixed (byte* codePointer = code)
            {
                NativeKeyboardInput packet = new(metadata, keyPointer, (nuint)key.Length, codePointer, (nuint)code.Length);
                ThrowIfFailed(NativeMethods.ExternalKeyboard(handle, &packet, stroke));
            }
        }
    }

    /// <summary>Pins committed text during native delivery.</summary>
    /// <param name="handle">The native handle.</param>
    /// <param name="stroke">The correlation identifier.</param>
    /// <param name="text">The committed bytes.</param>
    private static unsafe void SendCommittedText(ulong handle, ulong stroke, byte[] text)
    {
        fixed (byte* pointer = text)
        {
            ThrowIfFailed(NativeMethods.CommitText(handle, stroke, pointer, (nuint)text.Length));
        }
    }
}
