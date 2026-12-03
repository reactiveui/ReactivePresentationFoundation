// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort CalendarDateRangeParityV1234); license: third-party/dotnet-wpf/LICENSE.TXT.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Specifies a range with a start and end date.</summary>
public sealed class CalendarDateRange : INotifyPropertyChanged
{
    /// <summary>The uncoerced end date.</summary>
    private DateTime _end;

    /// <summary>The start date.</summary>
    private DateTime _start;

    /// <summary>Initializes a new instance of the <see cref="CalendarDateRange"/> class spanning all dates.</summary>
    public CalendarDateRange()
        : this(DateTime.MinValue, DateTime.MaxValue)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CalendarDateRange"/> class for one date.</summary>
    /// <param name="day">The date.</param>
    [SuppressMessage("Usage", "SST2016", Justification = "Preserves the canonical WPF DateTime API.")]
    public CalendarDateRange(DateTime day)
        : this(day, day)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CalendarDateRange"/> class with the supplied bounds.</summary>
    /// <param name="start">The start date.</param>
    /// <param name="end">The end date.</param>
    [SuppressMessage("Usage", "SST2016", Justification = "Preserves the canonical WPF DateTime API.")]
    public CalendarDateRange(DateTime start, DateTime end)
    {
        _start = start;
        _end = end;
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler PropertyChanged
    {
        add => PropertyChangedCore += value;
        remove => PropertyChangedCore -= value;
    }

    /// <summary>Occurs before the range changes.</summary>
    internal event EventHandler<CalendarDateRangeChangingEventArgs> Changing;

    /// <summary>Stores property notification subscriptions with compiler-provided atomic updates.</summary>
    /// <remarks>The explicit public accessors match the reference assembly's absence of CompilerGeneratedAttribute.</remarks>
    [SuppressMessage("Design", "RCS1159", Justification = "Preserves delegate identity for the canonical PropertyChanged event accessors.")]
    [SuppressMessage("Design", "SST2304", Justification = "Preserves delegate identity for the canonical PropertyChanged event accessors.")]
    private event PropertyChangedEventHandler PropertyChangedCore;

    /// <summary>Gets or sets the end date, coerced to be no earlier than <see cref="Start"/>.</summary>
    [SuppressMessage("Usage", "SST2016", Justification = "Preserves the canonical WPF DateTime API.")]
    public DateTime End
    {
        get => CoerceEnd(_start, _end);
        set
        {
            var newEnd = CoerceEnd(_start, value);
            if (newEnd == End)
            {
                return;
            }

            OnChanging(new(_start, newEnd));
            _end = value;
            OnPropertyChanged(new(nameof(End)));
        }
    }

    /// <summary>Gets or sets the start date.</summary>
    [SuppressMessage("Usage", "SST2016", Justification = "Preserves the canonical WPF DateTime API.")]
    public DateTime Start
    {
        get => _start;
        set
        {
            if (_start == value)
            {
                return;
            }

            var oldEnd = End;
            var newEnd = CoerceEnd(value, _end);
            OnChanging(new(value, newEnd));
            _start = value;
            OnPropertyChanged(new(nameof(Start)));
            if (newEnd == oldEnd)
            {
                return;
            }

            OnPropertyChanged(new(nameof(End)));
        }
    }

    /// <summary>Determines whether the supplied range intersects this range inclusively.</summary>
    /// <param name="range">The range to examine.</param>
    /// <returns>Whether the ranges intersect.</returns>
    internal bool ContainsAny(CalendarDateRange range) => range.End >= Start && End >= range.Start;

    /// <summary>Constrains the visible end to the start date.</summary>
    /// <param name="start">The start date.</param>
    /// <param name="end">The stored end date.</param>
    /// <returns>The visible end.</returns>
    private static DateTime CoerceEnd(DateTime start, DateTime end) => DateTime.Compare(start, end) <= 0 ? end : start;

    /// <summary>Raises the prechange notification.</summary>
    /// <param name="eventArgs">The proposed bounds.</param>
    private void OnChanging(CalendarDateRangeChangingEventArgs eventArgs) => Changing?.Invoke(this, eventArgs);

    /// <summary>Raises a property notification.</summary>
    /// <param name="eventArgs">The changed property.</param>
    private void OnPropertyChanged(PropertyChangedEventArgs eventArgs) => PropertyChangedCore?.Invoke(this, eventArgs);
}

#nullable restore annotations
