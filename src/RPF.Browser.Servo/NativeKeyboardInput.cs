// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>The sequential keyboard packet with borrowed length-delimited UTF-8 buffers.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly unsafe struct NativeKeyboardInput : IEquatable<NativeKeyboardInput>
{
    /// <summary>Initializes a new instance of the <see cref="NativeKeyboardInput"/> struct.</summary>
    /// <param name="metadata">The keyboard event metadata.</param>
    /// <param name="key">The borrowed DOM key buffer.</param>
    /// <param name="keyLength">The key byte count.</param>
    /// <param name="code">The borrowed DOM code buffer.</param>
    /// <param name="codeLength">The code byte count.</param>
    internal NativeKeyboardInput(KeyboardInputMetadata metadata, byte* key, nuint keyLength, byte* code, nuint codeLength)
    {
        Down = metadata.Down;
        Modifiers = metadata.Modifiers;
        Location = metadata.Location;
        Repeat = metadata.Repeat;
        Composing = metadata.Composing;
        Reserved = 0;
        Key = key;
        KeyLength = keyLength;
        Code = code;
        CodeLength = codeLength;
    }

    /// <summary>Gets whether the key is pressed.</summary>
    internal uint Down { get; }

    /// <summary>Gets the modifier mask.</summary>
    internal uint Modifiers { get; }

    /// <summary>Gets the DOM key location.</summary>
    internal uint Location { get; }

    /// <summary>Gets whether the key press repeats.</summary>
    internal uint Repeat { get; }

    /// <summary>Gets whether composition is active.</summary>
    internal uint Composing { get; }

    /// <summary>Gets the reserved zero word.</summary>
    internal uint Reserved { get; }

    /// <summary>Gets the borrowed DOM key buffer.</summary>
    internal byte* Key { get; }

    /// <summary>Gets the key byte count.</summary>
    internal nuint KeyLength { get; }

    /// <summary>Gets the borrowed DOM code buffer.</summary>
    internal byte* Code { get; }

    /// <summary>Gets the code byte count.</summary>
    internal nuint CodeLength { get; }

    /// <summary>Compares the packet words and borrowed buffer addresses.</summary>
    /// <param name="left">The first packet.</param>
    /// <param name="right">The second packet.</param>
    /// <returns>Whether both packets have equal members.</returns>
    public static bool operator ==(NativeKeyboardInput left, NativeKeyboardInput right) => left.Equals(right);

    /// <summary>Compares the packet words and borrowed buffer addresses for inequality.</summary>
    /// <param name="left">The first packet.</param>
    /// <param name="right">The second packet.</param>
    /// <returns>Whether the packets have unequal members.</returns>
    public static bool operator !=(NativeKeyboardInput left, NativeKeyboardInput right) => !left.Equals(right);

    /// <summary>Compares the packet words and borrowed buffer addresses.</summary>
    /// <param name="other">The other packet.</param>
    /// <returns>Whether the packets have equal members.</returns>
    public bool Equals(NativeKeyboardInput other) =>
        Down == other.Down && Modifiers == other.Modifiers && Location == other.Location &&
        Repeat == other.Repeat && Composing == other.Composing && Reserved == other.Reserved &&
        Key == other.Key && KeyLength == other.KeyLength && Code == other.Code && CodeLength == other.CodeLength;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is NativeKeyboardInput other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(
        HashCode.Combine(Down, Modifiers, Location, Repeat, Composing, Reserved),
        (nuint)Key,
        KeyLength,
        (nuint)Code,
        CodeLength);
}
