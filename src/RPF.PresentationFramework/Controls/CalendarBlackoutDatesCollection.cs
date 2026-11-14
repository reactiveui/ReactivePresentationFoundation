// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Stores unavailable inclusive date ranges for a calendar.</summary>
[SuppressMessage("Usage", "SST2016", Justification = "DateTime is required by the canonical WPF calendar contract.")]
[SuppressMessage("Usage", "SST2017", Justification = "Calendar arithmetic returns DateTime values required by the canonical selection collection.")]
public sealed class CalendarBlackoutDatesCollection : ObservableCollection<CalendarDateRange>
{
    /// <summary>Provides the owner operation or state.</summary>
    private readonly Calendar _owner;

    /// <summary>Initializes a new instance of the <see cref="CalendarBlackoutDatesCollection"/> class.</summary>
    /// <param name="owner">The owner value.</param>
    public CalendarBlackoutDatesCollection(Calendar owner) => _owner = owner ?? throw new ArgumentNullException(nameof(owner));

    /// <summary>Marks every date before today unavailable.</summary>
    public void AddDatesInPast()
    {
        if (DateTime.Today <= DateTime.MinValue)
        {
            return;
        }

        Add(new(DateTime.MinValue, DateTime.Today.AddDays(-1)));
    }

    /// <summary>Determines whether a day is unavailable.</summary>
    /// <param name="date">The date value.</param>
    /// <returns>The resulting value.</returns>
    public bool Contains(DateTime date)
    {
        foreach (var range in this)
        {
            if (date.Date >= range.Start.Date && date.Date <= range.End.Date)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether the exact range is present.</summary>
    /// <param name="start">The start value.</param>
    /// <param name="end">The end value.</param>
    /// <returns>The resulting value.</returns>
    public bool Contains(DateTime start, DateTime end)
    {
        foreach (var range in this)
        {
            if (range.Start.Date == start.Date && range.End.Date == end.Date)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether any unavailable day intersects the range.</summary>
    /// <param name="range">The range value.</param>
    /// <returns>The resulting value.</returns>
    public bool ContainsAny(CalendarDateRange range)
    {
        ArgumentNullException.ThrowIfNull(range);
        foreach (var item in this)
        {
            if (item.Start.Date <= range.End.Date && item.End.Date >= range.Start.Date)
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    protected override void InsertItem(int index, CalendarDateRange item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Validate(item.Start, item.End);
        base.InsertItem(index, item);
        item.Changing += OnRangeChanging;
        item.PropertyChanged += OnRangeChanged;
        _owner.RefreshPresentation();
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, CalendarDateRange item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Validate(item.Start, item.End);
        var old = this[index];
        base.SetItem(index, item);
        old.Changing -= OnRangeChanging;
        old.PropertyChanged -= OnRangeChanged;
        item.Changing += OnRangeChanging;
        item.PropertyChanged += OnRangeChanged;
        _owner.RefreshPresentation();
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        var old = this[index];
        base.RemoveItem(index);
        old.Changing -= OnRangeChanging;
        old.PropertyChanged -= OnRangeChanged;
        _owner.RefreshPresentation();
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        var old = new CalendarDateRange[Count];
        CopyTo(old, 0);
        base.ClearItems();
        foreach (var item in old)
        {
            item.Changing -= OnRangeChanging;
            item.PropertyChanged -= OnRangeChanged;
        }

        _owner.RefreshPresentation();
    }

    /// <summary>Provides the OnRangeChanging operation or state.</summary>
    /// <param name="sender">The sender value.</param>
    /// <param name="e">The e value.</param>
    private void OnRangeChanging(object? sender, CalendarDateRangeChangingEventArgs e) => Validate(e.Start, e.End);

    /// <summary>Refreshes visible blackout states after an existing range changes.</summary>
    /// <param name="sender">The changed range.</param>
    /// <param name="e">The changed property.</param>
    private void OnRangeChanged(object? sender, PropertyChangedEventArgs e) => _owner.RefreshPresentation();

    /// <summary>Provides the Validate operation or state.</summary>
    /// <param name="start">The start value.</param>
    /// <param name="end">The end value.</param>
    private void Validate(DateTime start, DateTime end)
    {
        foreach (var day in _owner.SelectedDates)
        {
            if (day.Date >= start.Date && day.Date <= end.Date)
            {
                throw new ArgumentOutOfRangeException(nameof(start), "The range includes a selected date.");
            }
        }
    }
}
