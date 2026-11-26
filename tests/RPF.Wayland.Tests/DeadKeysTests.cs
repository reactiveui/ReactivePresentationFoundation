// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Verifies the spacing accents of the dead keysyms and how an accent combines with the character typed after it.</summary>
public sealed class DeadKeysTests
{
    /// <summary>The keysym of the letter e, which is no dead key.</summary>
    private const uint LetterEKeysym = 0x65;

    /// <summary>The keysym of dead_acute.</summary>
    private const uint DeadAcuteKeysym = 0xFE51;

    /// <summary>The keysym of dead_diaeresis.</summary>
    private const uint DeadDiaeresisKeysym = 0xFE57;

    /// <summary>The keysym of dead_circumflex.</summary>
    private const uint DeadCircumflexKeysym = 0xFE52;

    /// <summary>The code point of the letter e.</summary>
    private const uint LetterE = 0x65;

    /// <summary>The code point of the letter c.</summary>
    private const uint LetterC = 0x63;

    /// <summary>The code point of the letter u.</summary>
    private const uint LetterU = 0x75;

    /// <summary>The code point of the letter q, which no accent combines with.</summary>
    private const uint LetterQ = 0x71;

    /// <summary>The code point of the space.</summary>
    private const uint Space = 0x20;

    /// <summary>A dead keysym maps to its spacing accent and any other keysym to zero.</summary>
    /// <param name="keysym">The keysym.</param>
    /// <param name="accent">The expected spacing accent.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(DeadAcuteKeysym, '´')]
    [Arguments(DeadDiaeresisKeysym, '¨')]
    [Arguments(DeadCircumflexKeysym, '^')]
    [Arguments(LetterEKeysym, '\0')]
    public async Task DeadKeysymsMapToSpacingAccents(uint keysym, char accent) => await Assert.That(DeadKeys.SpacingAccent(keysym)).IsEqualTo(accent);

    /// <summary>An accent and a letter that Unicode combines make one character.</summary>
    /// <param name="accent">The spacing accent.</param>
    /// <param name="scalar">The character typed after it.</param>
    /// <param name="expected">The expected composed character.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments('´', LetterE, 0xE9U)]
    [Arguments('¨', LetterU, 0xFCU)]
    [Arguments('^', LetterE, 0xEAU)]
    [Arguments('¸', LetterC, 0xE7U)]
    public async Task AccentAndLetterMakeOneCharacter(char accent, uint scalar, uint expected)
    {
        var composed = DeadKeys.TryCompose(accent, scalar, out var result);

        await Assert.That(composed).IsTrue();
        await Assert.That(result).IsEqualTo(expected);
    }

    /// <summary>A dead key followed by the space types the accent itself.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AccentAndSpaceMakeTheAccent()
    {
        var composed = DeadKeys.TryCompose('´', Space, out var result);

        await Assert.That(composed).IsTrue();
        await Assert.That(result).IsEqualTo(0xB4U);
    }

    /// <summary>An accent and a letter that Unicode does not combine make no character, so both are typed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AccentAndAnUncombinableLetterMakeNoCharacter() =>
        await Assert.That(DeadKeys.TryCompose('´', LetterQ, out _)).IsFalse();
}
