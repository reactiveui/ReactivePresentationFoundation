// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort CalendarDateRangeParityV1234); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Controls;

/// <summary>Describes the proposed range before a change is applied.</summary>
internal sealed class CalendarDateRangeChangingEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="CalendarDateRangeChangingEventArgs"/> class.</summary>
    /// <param name="start">The proposed start.</param>
    /// <param name="end">The proposed end.</param>
    public CalendarDateRangeChangingEventArgs(DateTime start, DateTime end)
    {
        Start = start;
        End = end;
    }

    /// <summary>Gets the proposed start.</summary>
    public DateTime Start { get; }

    /// <summary>Gets the proposed end.</summary>
    public DateTime End { get; }
}
