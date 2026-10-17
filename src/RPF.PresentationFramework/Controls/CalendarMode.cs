// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Specifies whether a <c>System.Windows.Controls.Calendar</c> displays a month, year, or decade.</summary>
public enum CalendarMode
{
    /// <summary>The <c>System.Windows.Controls.Calendar</c> displays a month at a time.</summary>
    Month = 0,

    /// <summary>The <c>System.Windows.Controls.Calendar</c> displays a year at a time.</summary>
    Year = 1,

    /// <summary>The <c>System.Windows.Controls.Calendar</c> displays a decade at a time.</summary>
    Decade = 2,
}
