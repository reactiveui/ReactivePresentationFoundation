// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Stores the dates selected by a calendar.</summary>
[SuppressMessage("Usage", "SST2016", Justification = "DateTime is required by the canonical WPF calendar contract.")]
[SuppressMessage("Usage", "SST2017", Justification = "Calendar arithmetic returns DateTime values required by the canonical selection collection.")]
public sealed class SelectedDatesCollection : ObservableCollection<DateTime>
{
    /// <summary>Provides the owner operation or state.</summary>
    private readonly Calendar _owner;

    /// <summary>Provides the batch operation or state.</summary>
    private bool _batch;

    /// <summary>Initializes a new instance of the <see cref="SelectedDatesCollection"/> class.</summary>
    /// <param name="owner">The owner value.</param>
    public SelectedDatesCollection(Calendar owner) => _owner = owner ?? throw new ArgumentNullException(nameof(owner));

    /// <summary>Adds an inclusive range, skipping unavailable dates.</summary>
    /// <param name="start">The start value.</param>
    /// <param name="end">The end value.</param>
    public void AddRange(DateTime start, DateTime end)
    {
        if (_owner.SelectionMode is CalendarSelectionMode.None or CalendarSelectionMode.SingleDate)
        {
            throw new InvalidOperationException("Range selection requires a range selection mode.");
        }

        var before = Snapshot();
        _batch = true;
        try
        {
            if (_owner.SelectionMode == CalendarSelectionMode.SingleRange)
            {
                Clear();
            }

            var step = start.Date <= end.Date ? 1 : -1;
            for (var day = start.Date; true; day = day.AddDays(step))
            {
                if (!_owner.BlackoutDates.Contains(day))
                {
                    Add(day);
                }
                else if (_owner.SelectionMode == CalendarSelectionMode.SingleRange)
                {
                    break;
                }

                if (day == end.Date)
                {
                    break;
                }
            }
        }
        finally
        {
            _batch = false;
            _owner.SelectionChanged(Difference(before, this), Difference(this, before));
        }
    }

    /// <summary>Provides the Replace operation or state.</summary>
    /// <param name="value">The proposed value.</param>
    internal void Replace(DateTime? value)
    {
        var old = Snapshot();
        _batch = true;
        try
        {
            Clear();
            if (value.HasValue)
            {
                Add(value.Value);
            }
        }
        finally
        {
            _batch = false;
        }

        _owner.SelectionChanged(Difference(old, this), Difference(this, old));
    }

    /// <inheritdoc/>
    protected override void InsertItem(int index, DateTime item)
    {
        item = item.Date;
        Validate(item);
        if (Contains(item))
        {
            return;
        }

        if (_owner.SelectionMode == CalendarSelectionMode.SingleDate && Count != 0)
        {
            throw new InvalidOperationException("Only one date can be selected.");
        }

        base.InsertItem(index, item);
        if (_batch)
        {
            return;
        }

        _owner.SelectionChanged([], [item]);
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, DateTime item)
    {
        item = item.Date;
        Validate(item);
        var old = this[index];
        if (old == item || Contains(item))
        {
            return;
        }

        base.SetItem(index, item);
        if (_batch)
        {
            return;
        }

        _owner.SelectionChanged([old], [item]);
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        var old = this[index];
        base.RemoveItem(index);
        if (_batch)
        {
            return;
        }

        _owner.SelectionChanged([old], []);
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        var old = Snapshot();
        base.ClearItems();
        if (_batch)
        {
            return;
        }

        _owner.SelectionChanged(old, []);
    }

    /// <summary>Finds dates absent from the other selection.</summary>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    /// <returns>The resulting value.</returns>
    private static DateTime[] Difference(ICollection<DateTime> first, ICollection<DateTime> second)
    {
        var dates = new List<DateTime>();
        foreach (var date in first)
        {
            if (!second.Contains(date))
            {
                dates.Add(date);
            }
        }

        return dates.ToArray();
    }

    /// <summary>Provides the Validate operation or state.</summary>
    /// <param name="item">The item value.</param>
    private void Validate(DateTime item)
    {
        if (_owner.SelectionMode == CalendarSelectionMode.None)
        {
            throw new InvalidOperationException("Selection is disabled.");
        }

        if (!_owner.BlackoutDates.Contains(item))
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(item), "The date is unavailable.");
    }

    /// <summary>Copies the current selection.</summary>
    /// <returns>The resulting value.</returns>
    private DateTime[] Snapshot()
    {
        var dates = new DateTime[Count];
        CopyTo(dates, 0);
        return dates;
    }
}
