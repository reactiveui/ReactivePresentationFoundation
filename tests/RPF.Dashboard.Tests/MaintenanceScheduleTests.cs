// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Dashboard.Tests;

/// <summary>Verifies maintenance reservations remain finite, ordered and outage-aware.</summary>
public sealed class MaintenanceScheduleTests
{
    /// <summary>The number of independently reserved available dates.</summary>
    private const int InitialReservationCount = 4;

    /// <summary>Navigation skips reserved days and the entire inclusive production outage.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NextFreeDaySkipsReservationsAndOutage()
    {
        var schedule = new MaintenanceSchedule();
        var beforeOutage = schedule.BlackoutStart.AddDays(-1);
        await Assert.That(schedule.Reserve(beforeOutage)).IsTrue();
        await Assert.That(schedule.FindNextFreeDay(beforeOutage)).IsEqualTo(schedule.BlackoutEnd.AddDays(1));
        await Assert.That(schedule.FindNextFreeDay(schedule.Start.AddDays(-1))).IsEqualTo(schedule.Start);
        await Assert.That(schedule.FindNextFreeDay(schedule.End.AddDays(1))).IsNull();
        await Assert.That(schedule.Cancel(beforeOutage)).IsTrue();
        await Assert.That(schedule.FindNextFreeDay(beforeOutage)).IsEqualTo(beforeOutage);
    }

    /// <summary>Capacity reaches zero without wrapping and cancellation restores the released slot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExhaustedScheduleHasNoFreeDayUntilCancellation()
    {
        var schedule = new MaintenanceSchedule();
        const int AvailableDays = 27;
        await Assert.That(schedule.RemainingSlots).IsEqualTo(AvailableDays);
        while (schedule.FindNextFreeDay(schedule.Start) is DateOnly date)
        {
            await Assert.That(schedule.Reserve(date)).IsTrue();
        }

        await Assert.That(schedule.RemainingSlots).IsEqualTo(0);
        await Assert.That(schedule.Reservations.Count).IsEqualTo(AvailableDays);
        await Assert.That(schedule.FindNextFreeDay(schedule.Start)).IsNull();
        await Assert.That(schedule.Cancel(schedule.End)).IsTrue();
        await Assert.That(schedule.RemainingSlots).IsEqualTo(1);
        await Assert.That(schedule.FindNextFreeDay(schedule.Start)).IsEqualTo(schedule.End);
        await Assert.That(schedule.Reserve(schedule.End)).IsTrue();
        await Assert.That(schedule.FindNextFreeDay(schedule.End)).IsNull();
    }

    /// <summary>Dates outside the planning month and inclusive outage cannot be reserved.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReserveRejectsUnavailableDates()
    {
        var schedule = new MaintenanceSchedule();
        await Assert.That(schedule.Reserve(schedule.Start.AddDays(-1))).IsFalse();
        await Assert.That(schedule.Reserve(schedule.End.AddDays(1))).IsFalse();
        for (var date = schedule.BlackoutStart; date <= schedule.BlackoutEnd; date = date.AddDays(1))
        {
            await Assert.That(schedule.Reserve(date)).IsFalse();
        }

        await Assert.That(schedule.Reservations.Count).IsEqualTo(0);
    }

    /// <summary>Booking boundaries and adjacent outage days are available once, and cancellation releases a day.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReservationsAreOrderedUniqueAndCancellable()
    {
        var schedule = new MaintenanceSchedule();
        await Assert.That(schedule.Reserve(schedule.End)).IsTrue();
        await Assert.That(schedule.Reserve(schedule.Start)).IsTrue();
        await Assert.That(schedule.Reserve(schedule.BlackoutStart.AddDays(-1))).IsTrue();
        await Assert.That(schedule.Reserve(schedule.BlackoutEnd.AddDays(1))).IsTrue();
        await Assert.That(schedule.Reserve(schedule.Start)).IsFalse();
        var snapshot = schedule.Reservations;
        await Assert.That(snapshot[0]).IsEqualTo(schedule.Start);
        await Assert.That(snapshot[^1]).IsEqualTo(schedule.End);
        await Assert.That(schedule.Cancel(schedule.Start)).IsTrue();
        await Assert.That(schedule.Cancel(schedule.Start)).IsFalse();
        await Assert.That(snapshot.Count).IsEqualTo(InitialReservationCount);
        await Assert.That(schedule.Reservations.Count).IsEqualTo(InitialReservationCount - 1);
        await Assert.That(schedule.Reserve(schedule.Start)).IsTrue();
    }
}
