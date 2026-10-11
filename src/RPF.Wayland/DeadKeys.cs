// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace RPF.Wayland;

/// <summary>Maps the dead keys of a keymap to their spacing accents and combines an accent with the character typed after it.</summary>
internal static class DeadKeys
{
    /// <summary>The keysym of the space key, which types the accent itself after a dead key.</summary>
    private const uint SpaceScalar = 0x20;

    /// <summary>Gets the spacing form of the accent that a dead keysym stands for.</summary>
    /// <param name="keysym">The keysym of a key press.</param>
    /// <returns>The spacing accent, or zero when the keysym is not a dead key.</returns>
    internal static char SpacingAccent(uint keysym) => (DeadKeysym)keysym switch
    {
        DeadKeysym.Grave => '`',
        DeadKeysym.Acute => '´',
        DeadKeysym.Circumflex => '^',
        DeadKeysym.Tilde => '~',
        DeadKeysym.Macron => '¯',
        DeadKeysym.Breve => '˘',
        DeadKeysym.AboveDot => '˙',
        DeadKeysym.Diaeresis => '¨',
        DeadKeysym.AboveRing => '˚',
        DeadKeysym.DoubleAcute => '˝',
        DeadKeysym.Caron => 'ˇ',
        DeadKeysym.Cedilla => '¸',
        DeadKeysym.Ogonek => '˛',
        _ => '\0',
    };

    /// <summary>Combines a spacing accent with the character typed after it.</summary>
    /// <param name="accent">The spacing accent of the dead key.</param>
    /// <param name="scalar">The character typed after the dead key.</param>
    /// <param name="composed">The single character that the two make: the accent for a space, the accented character when Unicode has one.</param>
    /// <returns>Whether the two make one character; when they do not, the accent and the character are typed one after the other.</returns>
    internal static bool TryCompose(char accent, uint scalar, out uint composed)
    {
        composed = 0;
        if (scalar == SpaceScalar)
        {
            composed = accent;
            return true;
        }

        var combining = CombiningMark(accent);
        if (combining == '\0' || !Rune.IsValid((int)scalar))
        {
            return false;
        }

        var text = (new Rune((int)scalar).ToString() + combining).Normalize(NormalizationForm.FormC);
        if (!Rune.TryGetRuneAt(text, 0, out var rune) || rune.Utf16SequenceLength != text.Length)
        {
            return false;
        }

        composed = (uint)rune.Value;
        return true;
    }

    /// <summary>Gets the combining mark that belongs to a spacing accent.</summary>
    /// <param name="accent">The spacing accent.</param>
    /// <returns>The combining mark, or zero for a character that is not a spacing accent.</returns>
    private static char CombiningMark(char accent) => accent switch
    {
        '`' => '̀',
        '´' => '́',
        '^' => '̂',
        '~' => '̃',
        '¯' => '̄',
        '˘' => '̆',
        '˙' => '̇',
        '¨' => '̈',
        '˚' => '̊',
        '˝' => '̋',
        'ˇ' => '̌',
        '¸' => '̧',
        '˛' => '̨',
        _ => '\0',
    };
}
