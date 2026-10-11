// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks held gestures across replacement of a Wayland seat's keyboard.</summary>
public sealed class GtkStartupKeyboardReplacementTests
{
    /// <summary>The main Return key bit.</summary>
    private const int Return = 1;

    /// <summary>The keypad Enter key bit.</summary>
    private const int KeypadEnter = 2;

    /// <summary>The seat whose keyboard is replaced.</summary>
    private const int FirstSeat = 10;

    /// <summary>An independent seat.</summary>
    private const int SecondSeat = 20;

    /// <summary>The removed keyboard source.</summary>
    private const int OldKeyboard = 11;

    /// <summary>The replacement keyboard source.</summary>
    private const int NewKeyboard = 12;

    /// <summary>The independent seat's keyboard source.</summary>
    private const int OtherKeyboard = 21;

    /// <summary>A second replacement keyboard source.</summary>
    private const int LaterKeyboard = 13;

    /// <summary>The number of references for two keyboard tuples.</summary>
    private const int TwoTupleReferences = 4;

    /// <summary>The number of references for three keyboard tuples.</summary>
    private const int ThreeTupleReferences = 6;

    /// <summary>The number of references to a seat with two keyboard tuples.</summary>
    private const int TwoSeatReferences = 2;

    /// <summary>The GDK master-device type.</summary>
    private const int MasterDevice = 0;

    /// <summary>The GDK attached slave-device type.</summary>
    private const int SlaveDevice = 1;

    /// <summary>The GDK removed floating-device type.</summary>
    private const int FloatingDevice = 2;

    /// <summary>The GDK pointer input-source category.</summary>
    private const int PointerSource = 0;

    /// <summary>The GDK keyboard input-source category.</summary>
    private const int KeyboardSource = 4;

    /// <summary>An unrecognized device-type value.</summary>
    private const int UnknownDevice = 9;

    /// <summary>The native classifier accepts removed keyboards for removal and queued events, but not for focus entry.</summary>
    /// <param name="type">The GDK device type.</param>
    /// <param name="source">The GDK input-source category.</param>
    /// <param name="entering">Whether a current focus entry is being classified.</param>
    /// <param name="expected">Whether that device is a valid keyboard source.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(SlaveDevice, KeyboardSource, false, true)]
    [Arguments(FloatingDevice, KeyboardSource, false, true)]
    [Arguments(SlaveDevice, KeyboardSource, true, true)]
    [Arguments(FloatingDevice, KeyboardSource, true, false)]
    [Arguments(MasterDevice, KeyboardSource, false, false)]
    [Arguments(MasterDevice, KeyboardSource, true, false)]
    [Arguments(SlaveDevice, PointerSource, false, false)]
    [Arguments(FloatingDevice, PointerSource, false, false)]
    [Arguments(SlaveDevice, PointerSource, true, false)]
    [Arguments(UnknownDevice, KeyboardSource, false, false)]
    public async Task KeyboardClassificationDistinguishesRemovalFromFocusEntry(int type, int source, bool entering, bool expected)
    {
        await Assert.That(GtkStartupSeatKeys.IsKeyboardSource(type, source, entering)).IsEqualTo(expected);
    }

    /// <summary>A replacement source is fresh while queued presses from the old source remain guarded.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementDoesNotInheritOldKeyboardGesture()
    {
        var retained = new List<nint>();
        var released = new List<nint>();
        var keys = new GtkStartupSeatKeys(retained.Add, released.Add);
        keys.Press(FirstSeat, OldKeyboard, Return);
        keys.Press(SecondSeat, OtherKeyboard, Return);

        // A queued repeat from the old source is still held after a new source appears.
        await Assert.That(keys.IsHeld(FirstSeat, OldKeyboard, Return)).IsTrue();
        await Assert.That(keys.IsHeld(FirstSeat, NewKeyboard, Return)).IsFalse();
        keys.Press(FirstSeat, OldKeyboard, Return);
        await Assert.That(retained.Count).IsEqualTo(TwoTupleReferences);

        // If a new gesture is consumed during startup, its release cannot retire the old one.
        keys.Press(FirstSeat, NewKeyboard, Return);
        await Assert.That(keys.Release(FirstSeat, NewKeyboard, Return)).IsTrue();
        await Assert.That(keys.IsHeld(FirstSeat, OldKeyboard, Return)).IsTrue();
        await Assert.That(keys.IsHeld(SecondSeat, OtherKeyboard, Return)).IsTrue();
        await Assert.That(keys.IsHeld(FirstSeat, NewKeyboard, Return)).IsFalse();

        keys.Leave(FirstSeat, OldKeyboard);
        await Assert.That(keys.IsHeld(SecondSeat, OtherKeyboard, Return)).IsTrue();
        await Assert.That(keys.Any).IsTrue();
        keys.Clear();
        await Assert.That(keys.Any).IsFalse();
        await Assert.That(retained.Count).IsEqualTo(ThreeTupleReferences);
        await Assert.That(released.Count).IsEqualTo(ThreeTupleReferences);
        await Assert.That(CountIdentity(released, FirstSeat)).IsEqualTo(TwoSeatReferences);
        await Assert.That(CountIdentity(released, OldKeyboard)).IsEqualTo(1);
        await Assert.That(CountIdentity(released, NewKeyboard)).IsEqualTo(1);
        await Assert.That(CountIdentity(released, SecondSeat)).IsEqualTo(1);
        await Assert.That(CountIdentity(released, OtherKeyboard)).IsEqualTo(1);
    }

    /// <summary>Old-source release and leave cannot retire a later source's held keys.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OldSourceRetirementPreservesReplacementAndOtherSeat()
    {
        var retained = new List<nint>();
        var released = new List<nint>();
        var keys = new GtkStartupSeatKeys(retained.Add, released.Add);
        keys.Press(FirstSeat, OldKeyboard, Return);
        keys.Press(FirstSeat, NewKeyboard, Return);
        keys.Press(FirstSeat, NewKeyboard, KeypadEnter);
        keys.Press(SecondSeat, OtherKeyboard, Return);

        await Assert.That(keys.Release(FirstSeat, OldKeyboard, Return)).IsTrue();
        keys.Leave(FirstSeat, OldKeyboard);
        await Assert.That(keys.Release(FirstSeat, OldKeyboard, Return)).IsFalse();
        await Assert.That(keys.IsHeld(FirstSeat, NewKeyboard, Return)).IsTrue();
        await Assert.That(keys.IsHeld(FirstSeat, NewKeyboard, KeypadEnter)).IsTrue();
        await Assert.That(keys.IsHeld(SecondSeat, OtherKeyboard, Return)).IsTrue();
        await Assert.That(keys.Release(FirstSeat, NewKeyboard, Return)).IsTrue();
        await Assert.That(keys.IsHeld(FirstSeat, NewKeyboard, KeypadEnter)).IsTrue();
        keys.Clear();
        keys.Clear();
        await Assert.That(keys.Any).IsFalse();
        await Assert.That(retained.Count).IsEqualTo(ThreeTupleReferences);
        await Assert.That(released.Count).IsEqualTo(ThreeTupleReferences);
        foreach (var identity in retained)
        {
            await Assert.That(CountIdentity(released, identity)).IsEqualTo(CountIdentity(retained, identity));
        }
    }

    /// <summary>A known seat's unattributable press can be guarded without retiring any source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AmbiguousSourcePreservesTrackedGestures()
    {
        var retained = new List<nint>();
        var released = new List<nint>();
        var keys = new GtkStartupSeatKeys(retained.Add, released.Add);
        keys.Press(FirstSeat, OldKeyboard, Return);
        keys.Press(SecondSeat, OtherKeyboard, KeypadEnter);

        await Assert.That(keys.IsHeld(FirstSeat, Return)).IsTrue();
        await Assert.That(keys.IsHeld(FirstSeat, KeypadEnter)).IsFalse();
        await Assert.That(keys.IsHeld(SecondSeat, Return)).IsFalse();
        await Assert.That(keys.IsHeld(SecondSeat, KeypadEnter)).IsTrue();
        await Assert.That(keys.IsHeld(FirstSeat, OldKeyboard, Return)).IsTrue();
        await Assert.That(keys.IsHeld(FirstSeat, NewKeyboard, Return)).IsFalse();
        await Assert.That(keys.IsHeld(SecondSeat, OtherKeyboard, KeypadEnter)).IsTrue();
        await Assert.That(retained.Count).IsEqualTo(TwoTupleReferences);
        await Assert.That(released.Count).IsEqualTo(0);
        keys.Clear();
        await Assert.That(released.Count).IsEqualTo(TwoTupleReferences);
    }

    /// <summary>A removal blocks that seat until a different keyboard genuinely enters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovalRequiresReentryWithoutChangingOtherSeat()
    {
        var retained = new List<nint>();
        var released = new List<nint>();
        var keys = new GtkStartupSeatKeys(retained.Add, released.Add);
        keys.Press(FirstSeat, OldKeyboard, Return);
        keys.Press(SecondSeat, OtherKeyboard, Return);

        keys.DeviceRemoved(FirstSeat, OldKeyboard);
        await Assert.That(keys.IsAwaitingEntry(FirstSeat)).IsTrue();
        await Assert.That(keys.IsAwaitingEntry(SecondSeat)).IsFalse();
        await Assert.That(keys.IsRemoved(FirstSeat, OldKeyboard)).IsTrue();
        await Assert.That(keys.IsRemoved(SecondSeat, OtherKeyboard)).IsFalse();
        await Assert.That(keys.IsHeld(FirstSeat, OldKeyboard, Return)).IsTrue();
        await Assert.That(keys.IsHeld(SecondSeat, OtherKeyboard, Return)).IsTrue();

        // Missing identity and the removed source cannot acknowledge a replacement.
        keys.Enter(FirstSeat, 0);
        keys.Enter(FirstSeat, OldKeyboard);
        await Assert.That(keys.IsAwaitingEntry(FirstSeat)).IsTrue();
        keys.Enter(FirstSeat, NewKeyboard);
        await Assert.That(keys.IsAwaitingEntry(FirstSeat)).IsFalse();
        await Assert.That(keys.IsRemoved(FirstSeat, OldKeyboard)).IsTrue();
        await Assert.That(keys.IsRemoved(FirstSeat, NewKeyboard)).IsFalse();
        await Assert.That(keys.IsHeld(FirstSeat, NewKeyboard, Return)).IsFalse();
        await Assert.That(keys.IsHeld(FirstSeat, OldKeyboard, Return)).IsFalse();
        await Assert.That(keys.IsHeld(SecondSeat, OtherKeyboard, Return)).IsTrue();
        keys.Clear();
        await Assert.That(keys.Any).IsFalse();
        foreach (var identity in retained)
        {
            await Assert.That(CountIdentity(released, identity)).IsEqualTo(CountIdentity(retained, identity));
        }
    }

    /// <summary>Removal may precede the delivery of an already queued old-source key.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovalBeforeQueuedPressStillRequiresReentry()
    {
        var retained = new List<nint>();
        var released = new List<nint>();
        var keys = new GtkStartupSeatKeys(retained.Add, released.Add);
        keys.DeviceRemoved(FirstSeat, OldKeyboard);

        await Assert.That(keys.Any).IsTrue();
        await Assert.That(keys.IsAwaitingEntry(FirstSeat)).IsTrue();
        await Assert.That(keys.IsRemoved(FirstSeat, OldKeyboard)).IsTrue();
        keys.Press(FirstSeat, OldKeyboard, Return);
        await Assert.That(keys.IsHeld(FirstSeat, OldKeyboard, Return)).IsTrue();
        keys.Enter(FirstSeat, NewKeyboard);
        await Assert.That(keys.IsAwaitingEntry(FirstSeat)).IsFalse();
        await Assert.That(keys.IsHeld(FirstSeat, NewKeyboard, Return)).IsFalse();
        await Assert.That(keys.IsHeld(FirstSeat, OldKeyboard, Return)).IsFalse();
        await Assert.That(keys.IsRemoved(FirstSeat, OldKeyboard)).IsTrue();
        keys.Clear();
        await Assert.That(keys.Any).IsFalse();
        foreach (var identity in retained)
        {
            await Assert.That(CountIdentity(released, identity)).IsEqualTo(CountIdentity(retained, identity));
        }
    }

    /// <summary>A delayed entry from a removed generation cannot clear a later replacement gate.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DelayedEntryFromEarlierKeyboardCannotOpenLaterGate()
    {
        var retained = new List<nint>();
        var released = new List<nint>();
        var keys = new GtkStartupSeatKeys(retained.Add, released.Add);
        keys.Press(FirstSeat, OldKeyboard, Return);
        keys.DeviceRemoved(FirstSeat, OldKeyboard);
        keys.Enter(FirstSeat, NewKeyboard);
        await Assert.That(keys.IsAwaitingEntry(FirstSeat)).IsFalse();

        keys.DeviceRemoved(FirstSeat, NewKeyboard);
        await Assert.That(keys.IsRemoved(FirstSeat, OldKeyboard)).IsTrue();
        await Assert.That(keys.IsRemoved(FirstSeat, NewKeyboard)).IsTrue();
        keys.Enter(FirstSeat, OldKeyboard);
        keys.Enter(FirstSeat, NewKeyboard);
        await Assert.That(keys.IsAwaitingEntry(FirstSeat)).IsTrue();
        await Assert.That(keys.IsHeld(FirstSeat, OldKeyboard, Return)).IsFalse();
        await Assert.That(keys.IsRemoved(FirstSeat, OldKeyboard)).IsTrue();
        keys.Enter(FirstSeat, LaterKeyboard);
        await Assert.That(keys.IsAwaitingEntry(FirstSeat)).IsFalse();
        await Assert.That(keys.IsHeld(FirstSeat, LaterKeyboard, Return)).IsFalse();
        keys.Clear();
        await Assert.That(keys.Any).IsFalse();
        foreach (var identity in retained)
        {
            await Assert.That(CountIdentity(released, identity)).IsEqualTo(CountIdentity(retained, identity));
        }
    }

    /// <summary>A failed source retain rolls back the seat reference and does not record a gesture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedSourceRetainRollsBackSeat()
    {
        var retained = new List<nint>();
        var released = new List<nint>();
        var keys = new GtkStartupSeatKeys(
            value =>
            {
                if (value == OldKeyboard)
                {
                    throw new InvalidOperationException("Source retain failed.");
                }

                retained.Add(value);
            },
            released.Add);

        await Assert.That(() => keys.Press(FirstSeat, OldKeyboard, Return)).Throws<InvalidOperationException>();
        await Assert.That(keys.Any).IsFalse();
        await Assert.That(keys.IsHeld(FirstSeat, OldKeyboard, Return)).IsFalse();
        await Assert.That(retained.Count).IsEqualTo(1);
        await Assert.That(retained[0]).IsEqualTo((nint)FirstSeat);
        await Assert.That(released.Count).IsEqualTo(1);
        await Assert.That(released[0]).IsEqualTo((nint)FirstSeat);
        keys.Clear();
        await Assert.That(released.Count).IsEqualTo(1);
    }

    /// <summary>Counts the references retained or released for one native identity.</summary>
    /// <param name="references">The observed native identities.</param>
    /// <param name="identity">The identity to count.</param>
    /// <returns>The number of matching references.</returns>
    private static int CountIdentity(List<nint> references, nint identity)
    {
        var count = 0;
        foreach (var reference in references)
        {
            if (reference == identity)
            {
                count++;
            }
        }

        return count;
    }
}
