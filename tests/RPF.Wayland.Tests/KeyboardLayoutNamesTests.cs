// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Interop;

namespace RPF.Wayland.Tests;

/// <summary>Checks that the keyboard reads the names of the layouts of the keymap the compositor sent and follows the layout in use.</summary>
public sealed class KeyboardLayoutNamesTests
{
    /// <summary>The number of layouts of the keymap.</summary>
    private const int LayoutCount = 2;

    /// <summary>The evdev code of the key of the keymap.</summary>
    private const uint KeyCode = 30;

    /// <summary>The Unicode scalar of the letter the first layout types.</summary>
    private const uint FirstLetter = 'a';

    /// <summary>The Unicode scalar of the letter the second layout types.</summary>
    private const uint SecondLetter = 'b';

    /// <summary>The first layout of the keymap.</summary>
    private const string FirstLayout = "English (US)";

    /// <summary>The second layout of the keymap.</summary>
    private const string SecondLayout = "German";

    /// <summary>A keymap with one key and two layouts, and the NUL that ends the keymap a compositor sends.</summary>
    private static readonly byte[] Keymap =
    [
        .. """
        xkb_keymap {
          xkb_keycodes "k" { minimum = 8; maximum = 255; <AC01> = 38; };
          xkb_types "t" { type "ONE_LEVEL" { modifiers = none; map[none] = Level1; }; };
          xkb_compat "c" { };
          xkb_symbols "s" { name[Group1] = "English (US)"; name[Group2] = "German"; key <AC01> { type = "ONE_LEVEL", symbols[Group1] = [ a ], symbols[Group2] = [ b ] }; };
        };
        """u8,
        0,
    ];

    /// <summary>The keymap gives the names of its layouts in order, and nothing is listed before a keymap is loaded.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeymapGivesTheLayoutNames()
    {
        RequireLinux();
        using var keyboard = new XkbKeyboard();
        var before = keyboard.Layouts.Count;
        var loaded = Load(keyboard);

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(loaded).IsTrue();
        await Assert.That(keyboard.Layouts.Count).IsEqualTo(LayoutCount);
        await Assert.That(keyboard.Layouts[0]).IsEqualTo(FirstLayout);
        await Assert.That(keyboard.Layouts[1]).IsEqualTo(SecondLayout);
        await Assert.That(keyboard.Group).IsEqualTo(0);
    }

    /// <summary>A new group moves the layout in use, is reported once, and changes what the key types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GroupFollowsTheCompositorAndIsReportedOnce()
    {
        RequireLinux();
        using var keyboard = new XkbKeyboard();
        _ = Load(keyboard);
        var changes = 0;
        keyboard.LayoutChanged += (_, _) => changes++;
        var first = keyboard.Utf32(KeyCode);

        keyboard.UpdateMask(0, 0, 0, 1);
        keyboard.UpdateMask(0, 0, 0, 1);
        var second = keyboard.Utf32(KeyCode);

        await Assert.That(keyboard.Group).IsEqualTo(1);
        await Assert.That(changes).IsEqualTo(1);
        await Assert.That(first).IsEqualTo(FirstLetter);
        await Assert.That(second).IsEqualTo(SecondLetter);
    }

    /// <summary>Loading a keymap reports a change, so the input language manager learns the layouts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadingAKeymapIsReported()
    {
        RequireLinux();
        using var keyboard = new XkbKeyboard();
        var changes = 0;
        keyboard.LayoutChanged += (_, _) => changes++;

        _ = Load(keyboard);

        await Assert.That(changes).IsEqualTo(1);
    }

    /// <summary>Requires the Linux memory-file and xkb interfaces used by these tests.</summary>
    private static void RequireLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("The Wayland keyboard test requires Linux.");
        }
    }

    /// <summary>Loads the keymap through a memory file, as the compositor sends it through a descriptor.</summary>
    /// <param name="keyboard">The keyboard.</param>
    /// <returns>Whether the keymap compiled.</returns>
    private static unsafe bool Load(XkbKeyboard keyboard)
    {
        var name = "keymap"u8;
        int descriptor;
        fixed (byte* text = name)
        {
            descriptor = LibC.CreateMemoryFile(text, 0);
        }

        if (descriptor < 0)
        {
            return false;
        }

        try
        {
            fixed (byte* bytes = Keymap)
            {
                _ = LibC.Write(descriptor, bytes, (nuint)Keymap.Length);
            }

            return keyboard.TryLoad(descriptor, Keymap.Length);
        }
        finally
        {
            _ = LibC.Close(descriptor);
        }
    }
}
