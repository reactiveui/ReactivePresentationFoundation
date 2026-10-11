// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Specifies whether a single or multiple dates can be selected in a <c>System.Windows.Controls.Calendar</c>.</summary>
public enum CalendarSelectionMode
{
    /// <summary>A single date can be selected. Use the <c>System.Windows.Controls.Calendar.SelectedDate</c> property to retrieve the selected date.</summary>
    SingleDate = 0,

    /// <summary>A single range of dates can be selected. Use the <c>System.Windows.Controls.Calendar.SelectedDates</c> property to retrieve the selected dates.</summary>
    SingleRange = 1,

    /// <summary>Multiple non-contiguous ranges of dates can be selected. Use the <c>System.Windows.Controls.Calendar.SelectedDates</c> property to retrieve the
    /// selected dates.</summary>
    MultipleRange = 2,

    /// <summary>No selections are allowed.</summary>
    None = 3,
}
