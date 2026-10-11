// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks seat-scoped startup key ownership without native GTK state.</summary>
public sealed class GtkStartupSeatKeysTests
{
    /// <summary>The Return key bit.</summary>
    private const int Return = 1;

    /// <summary>The keypad Enter key bit.</summary>
    private const int KeypadEnter = 2;

    /// <summary>The first native seat identity.</summary>
    private const int FirstSeat = 1;

    /// <summary>The second native seat identity.</summary>
    private const int SecondSeat = 2;

    /// <summary>An untracked native seat identity.</summary>
    private const int UnknownSeat = 3;

    /// <summary>The first seat's keyboard identity.</summary>
    private const int FirstKeyboard = 11;

    /// <summary>The second seat's keyboard identity.</summary>
    private const int SecondKeyboard = 12;

    /// <summary>An unknown keyboard identity.</summary>
    private const int UnknownKeyboard = 13;

    /// <summary>The number of retained objects per tuple.</summary>
    private const int ReferencesPerKeyboard = 2;

    /// <summary>The number of retained objects for two tuples.</summary>
    private const int ReferencesForTwoKeyboards = 4;

    /// <summary>Releasing one seat's key leaves the same key held on another seat.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SameKeyOnDifferentSeatsIsIndependent()
    {
        var retained = new List<nint>();
        var released = new List<nint>();
        var keys = new GtkStartupSeatKeys(retained.Add, released.Add);
        nint first = FirstSeat;
        nint second = SecondSeat;
        keys.Press(first, FirstKeyboard, Return);
        keys.Press(second, SecondKeyboard, Return);

        await Assert.That(keys.Release(first, FirstKeyboard, Return)).IsTrue();
        await Assert.That(keys.IsHeld(first, FirstKeyboard, Return)).IsFalse();
        await Assert.That(keys.IsHeld(second, SecondKeyboard, Return)).IsTrue();
        await Assert.That(keys.Any).IsTrue();
        await Assert.That(retained.Count).IsEqualTo(ReferencesForTwoKeyboards);
        await Assert.That(released.Count).IsEqualTo(ReferencesPerKeyboard);
        await Assert.That(released.Contains(first)).IsTrue();
        await Assert.That(released.Contains(FirstKeyboard)).IsTrue();

        await Assert.That(keys.Release(second, SecondKeyboard, Return)).IsTrue();
        await Assert.That(keys.Any).IsFalse();
        await Assert.That(released.Count).IsEqualTo(ReferencesForTwoKeyboards);
        await Assert.That(released.Contains(second)).IsTrue();
        await Assert.That(released.Contains(SecondKeyboard)).IsTrue();
    }

    /// <summary>Return and keypad Enter are retired independently on one seat.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DistinctKeysOnSameSeatAreIndependent()
    {
        var retained = new List<nint>();
        var released = new List<nint>();
        var keys = new GtkStartupSeatKeys(retained.Add, released.Add);
        nint seat = FirstSeat;
        keys.Press(seat, FirstKeyboard, Return);
        keys.Press(seat, FirstKeyboard, KeypadEnter);

        await Assert.That(keys.Release(seat, FirstKeyboard, Return)).IsTrue();
        await Assert.That(keys.IsHeld(seat, FirstKeyboard, Return)).IsFalse();
        await Assert.That(keys.IsHeld(seat, FirstKeyboard, KeypadEnter)).IsTrue();
        await Assert.That(keys.Any).IsTrue();
        await Assert.That(retained.Count).IsEqualTo(ReferencesPerKeyboard);
        await Assert.That(released.Count).IsEqualTo(0);

        await Assert.That(keys.Release(seat, FirstKeyboard, KeypadEnter)).IsTrue();
        await Assert.That(keys.Any).IsFalse();
        await Assert.That(released.Count).IsEqualTo(ReferencesPerKeyboard);
        await Assert.That(released.Contains(seat)).IsTrue();
        await Assert.That(released.Contains(FirstKeyboard)).IsTrue();
    }

    /// <summary>A seat leave retires only that seat and ignores unknown releases.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LeaveAndUnknownReleasePreserveOtherSeat()
    {
        var retained = new List<nint>();
        var released = new List<nint>();
        var keys = new GtkStartupSeatKeys(retained.Add, released.Add);
        nint first = FirstSeat;
        nint second = SecondSeat;
        nint unknown = UnknownSeat;
        keys.Press(first, FirstKeyboard, Return);
        keys.Press(first, FirstKeyboard, KeypadEnter);
        keys.Press(second, SecondKeyboard, Return);

        keys.Leave(first, FirstKeyboard);
        keys.Leave(first, FirstKeyboard);
        await Assert.That(keys.Release(unknown, UnknownKeyboard, Return)).IsFalse();
        await Assert.That(keys.Release(second, SecondKeyboard, KeypadEnter)).IsFalse();
        await Assert.That(keys.IsHeld(first, FirstKeyboard, Return)).IsFalse();
        await Assert.That(keys.IsHeld(first, FirstKeyboard, KeypadEnter)).IsFalse();
        await Assert.That(keys.IsHeld(second, SecondKeyboard, Return)).IsTrue();
        await Assert.That(keys.Any).IsTrue();
        await Assert.That(retained.Count).IsEqualTo(ReferencesForTwoKeyboards);
        await Assert.That(released.Count).IsEqualTo(ReferencesPerKeyboard);
        await Assert.That(released.Contains(first)).IsTrue();
        await Assert.That(released.Contains(FirstKeyboard)).IsTrue();

        keys.Clear();
        await Assert.That(keys.Any).IsFalse();
        await Assert.That(released.Count).IsEqualTo(ReferencesForTwoKeyboards);
        await Assert.That(released.Contains(second)).IsTrue();
        await Assert.That(released.Contains(SecondKeyboard)).IsTrue();
    }

    /// <summary>Duplicate presses retain once and clear releases each remaining seat once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicatePressAndClearBalanceSeatReferences()
    {
        var retained = new List<nint>();
        var released = new List<nint>();
        var keys = new GtkStartupSeatKeys(retained.Add, released.Add);
        nint first = FirstSeat;
        nint second = SecondSeat;
        keys.Press(first, FirstKeyboard, Return);
        keys.Press(first, FirstKeyboard, Return);
        keys.Press(second, SecondKeyboard, KeypadEnter);

        await Assert.That(retained.Count).IsEqualTo(ReferencesForTwoKeyboards);
        await Assert.That(keys.IsHeld(first, FirstKeyboard, Return)).IsTrue();
        keys.Clear();
        keys.Clear();
        await Assert.That(keys.Any).IsFalse();
        await Assert.That(keys.IsHeld(first, FirstKeyboard, Return)).IsFalse();
        await Assert.That(keys.IsHeld(second, SecondKeyboard, KeypadEnter)).IsFalse();
        await Assert.That(released.Count).IsEqualTo(ReferencesForTwoKeyboards);
        await Assert.That(released.Contains(first)).IsTrue();
        await Assert.That(released.Contains(second)).IsTrue();
        await Assert.That(released.Contains(FirstKeyboard)).IsTrue();
        await Assert.That(released.Contains(SecondKeyboard)).IsTrue();
        await Assert.That(keys.Release(first, FirstKeyboard, Return)).IsFalse();
        await Assert.That(released.Count).IsEqualTo(ReferencesForTwoKeyboards);
    }
}
