// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that arc sweep directions accept only the two defined values.</summary>
public sealed class ArcSweepDirectionTests
{
    /// <summary>An enum value outside the defined sweep directions.</summary>
    private const SweepDirection InvalidSweepDirection = (SweepDirection)37;

    /// <summary>Invalid values passed through the CLR setter are rejected without changing state or notifying.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidSetterValueIsRejectedWithoutChange()
    {
        ArcSegment arc = new() { SweepDirection = SweepDirection.Clockwise };
        int changes = 0;
        arc.Changed += (_, _) => changes++;

        await Assert.That(() => arc.SweepDirection = InvalidSweepDirection).Throws<ArgumentException>();
        await Assert.That(arc.SweepDirection).IsEqualTo(SweepDirection.Clockwise);
        await Assert.That((SweepDirection)arc.ReadLocalValue(ArcSegment.SweepDirectionProperty)).IsEqualTo(SweepDirection.Clockwise);
        await Assert.That(changes).IsEqualTo(0);
    }

    /// <summary>Invalid values passed through SetValue are rejected without changing state or notifying.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidSetValueIsRejectedWithoutChange()
    {
        ArcSegment arc = new() { SweepDirection = SweepDirection.Clockwise };
        int changes = 0;
        arc.Changed += (_, _) => changes++;

        await Assert.That(() => arc.SetValue(ArcSegment.SweepDirectionProperty, InvalidSweepDirection)).Throws<ArgumentException>();
        await Assert.That(arc.SweepDirection).IsEqualTo(SweepDirection.Clockwise);
        await Assert.That((SweepDirection)arc.ReadLocalValue(ArcSegment.SweepDirectionProperty)).IsEqualTo(SweepDirection.Clockwise);
        await Assert.That(changes).IsEqualTo(0);
    }

    /// <summary>The constructor rejects an invalid sweep direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidConstructorValueIsRejected()
    {
        await Assert.That(static () => new ArcSegment(default, default, 0, false, InvalidSweepDirection, true)).Throws<ArgumentException>();
    }

    /// <summary>Both defined sweep directions are accepted through the constructor and setter.</summary>
    /// <param name="sweepDirection">The defined direction to supply.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SweepDirection.Counterclockwise)]
    [Arguments(SweepDirection.Clockwise)]
    public async Task DefinedValuesAreAccepted(SweepDirection sweepDirection)
    {
        ArcSegment constructed = new(default, default, 0, false, sweepDirection, true);
        ArcSegment assigned = new() { SweepDirection = sweepDirection };

        await Assert.That(constructed.SweepDirection).IsEqualTo(sweepDirection);
        await Assert.That((SweepDirection)constructed.ReadLocalValue(ArcSegment.SweepDirectionProperty)).IsEqualTo(sweepDirection);
        await Assert.That(assigned.SweepDirection).IsEqualTo(sweepDirection);
        await Assert.That((SweepDirection)assigned.ReadLocalValue(ArcSegment.SweepDirectionProperty)).IsEqualTo(sweepDirection);
    }
}
