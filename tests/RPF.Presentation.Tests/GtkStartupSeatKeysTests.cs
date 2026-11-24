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

    /// <summary>The number of independently tracked seats.</summary>
    private const int TwoSeats = 2;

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
        keys.Press(first, Return);
        keys.Press(second, Return);

        await Assert.That(keys.Release(first, Return)).IsTrue();
        await Assert.That(keys.IsHeld(first, Return)).IsFalse();
        await Assert.That(keys.IsHeld(second, Return)).IsTrue();
        await Assert.That(keys.Any).IsTrue();
        await Assert.That(retained.Count).IsEqualTo(TwoSeats);
        await Assert.That(released.Count).IsEqualTo(1);
        await Assert.That(released[0]).IsEqualTo(first);

        await Assert.That(keys.Release(second, Return)).IsTrue();
        await Assert.That(keys.Any).IsFalse();
        await Assert.That(released.Count).IsEqualTo(TwoSeats);
        await Assert.That(released[1]).IsEqualTo(second);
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
        keys.Press(seat, Return);
        keys.Press(seat, KeypadEnter);

        await Assert.That(keys.Release(seat, Return)).IsTrue();
        await Assert.That(keys.IsHeld(seat, Return)).IsFalse();
        await Assert.That(keys.IsHeld(seat, KeypadEnter)).IsTrue();
        await Assert.That(keys.Any).IsTrue();
        await Assert.That(retained.Count).IsEqualTo(1);
        await Assert.That(released.Count).IsEqualTo(0);

        await Assert.That(keys.Release(seat, KeypadEnter)).IsTrue();
        await Assert.That(keys.Any).IsFalse();
        await Assert.That(released.Count).IsEqualTo(1);
        await Assert.That(released[0]).IsEqualTo(seat);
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
        keys.Press(first, Return);
        keys.Press(first, KeypadEnter);
        keys.Press(second, Return);

        keys.Leave(first);
        keys.Leave(first);
        await Assert.That(keys.Release(unknown, Return)).IsFalse();
        await Assert.That(keys.Release(second, KeypadEnter)).IsFalse();
        await Assert.That(keys.IsHeld(first, Return)).IsFalse();
        await Assert.That(keys.IsHeld(first, KeypadEnter)).IsFalse();
        await Assert.That(keys.IsHeld(second, Return)).IsTrue();
        await Assert.That(keys.Any).IsTrue();
        await Assert.That(retained.Count).IsEqualTo(TwoSeats);
        await Assert.That(released.Count).IsEqualTo(1);
        await Assert.That(released[0]).IsEqualTo(first);

        keys.Clear();
        await Assert.That(keys.Any).IsFalse();
        await Assert.That(released.Count).IsEqualTo(TwoSeats);
        await Assert.That(released[1]).IsEqualTo(second);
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
        keys.Press(first, Return);
        keys.Press(first, Return);
        keys.Press(second, KeypadEnter);

        await Assert.That(retained.Count).IsEqualTo(TwoSeats);
        await Assert.That(keys.IsHeld(first, Return)).IsTrue();
        keys.Clear();
        keys.Clear();
        await Assert.That(keys.Any).IsFalse();
        await Assert.That(keys.IsHeld(first, Return)).IsFalse();
        await Assert.That(keys.IsHeld(second, KeypadEnter)).IsFalse();
        await Assert.That(released.Count).IsEqualTo(TwoSeats);
        await Assert.That(released.Contains(first)).IsTrue();
        await Assert.That(released.Contains(second)).IsTrue();
        await Assert.That(keys.Release(first, Return)).IsFalse();
        await Assert.That(released.Count).IsEqualTo(TwoSeats);
    }
}
