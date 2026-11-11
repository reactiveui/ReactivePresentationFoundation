namespace OperationsDashboard.DataService;

/// <summary>Maintains a finite, offline set of daily maintenance reservations.</summary>
public sealed class MaintenanceSchedule
{
    private readonly SortedSet<DateOnly> _reservations = [];

    /// <summary>Gets the first day of the demonstration planning period.</summary>
    public DateOnly Start { get; } = new(2026, 11, 1);

    /// <summary>Gets the last day of the demonstration planning period.</summary>
    public DateOnly End { get; } = new(2026, 11, 30);

    /// <summary>Gets the first day of the protected production outage.</summary>
    public DateOnly BlackoutStart { get; } = new(2026, 11, 14);

    /// <summary>Gets the last day of the protected production outage.</summary>
    public DateOnly BlackoutEnd { get; } = new(2026, 11, 16);

    /// <summary>Gets an ordered snapshot of reserved dates.</summary>
    public IReadOnlyList<DateOnly> Reservations => [.. _reservations];

    /// <summary>Gets the number of available daily slots that are not reserved.</summary>
    public int RemainingSlots => End.DayNumber - Start.DayNumber + 1 - (BlackoutEnd.DayNumber - BlackoutStart.DayNumber + 1) - _reservations.Count;

    /// <summary>Finds the first unreserved available day on or after a candidate, without wrapping.</summary>
    /// <param name="from">The inclusive starting day; dates before the month start are clamped.</param>
    /// <returns>The next free day, or null when no later slot remains.</returns>
    public DateOnly? FindNextFreeDay(DateOnly from)
    {
        for (var date = from < Start ? Start : from; date <= End; date = date.AddDays(1))
        {
            if (IsAvailable(date) && !_reservations.Contains(date))
            {
                return date;
            }
        }

        return null;
    }

    /// <summary>Determines whether a date belongs to the planning period and avoids the outage.</summary>
    /// <param name="date">The candidate date.</param>
    /// <returns>Whether this date can be selected for maintenance.</returns>
    public bool IsAvailable(DateOnly date) => date >= Start && date <= End && (date < BlackoutStart || date > BlackoutEnd);

    /// <summary>Reserves one available date, rejecting duplicates without changing the schedule.</summary>
    /// <param name="date">The requested date.</param>
    /// <returns>Whether a reservation was added.</returns>
    public bool Reserve(DateOnly date) => IsAvailable(date) && _reservations.Add(date);

    /// <summary>Cancels an existing reservation.</summary>
    /// <param name="date">The reserved date.</param>
    /// <returns>Whether a reservation was removed.</returns>
    public bool Cancel(DateOnly date) => _reservations.Remove(date);
}
