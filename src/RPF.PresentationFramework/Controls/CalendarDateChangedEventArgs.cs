// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d,
// CalendarDateChangedEventArgs.cs; retained source, license and hashes accompany this change.
namespace System.Windows.Controls;

/// <summary>Provides data for calendar display-date changes.</summary>
public class CalendarDateChangedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="CalendarDateChangedEventArgs"/> class.</summary>
    /// <param name="removedDate">The previously displayed date.</param>
    /// <param name="addedDate">The newly displayed date.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST2241",
        Justification = "Explicit constructor preserves canonical internal accessibility and parameter metadata.")]
    internal CalendarDateChangedEventArgs(DateTime? removedDate, DateTime? addedDate)
    {
        RemovedDate = removedDate;
        AddedDate = addedDate;
    }

    /// <summary>Gets the newly displayed date.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "RCS1170",
        Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST2332",
        Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2016",
        Justification = "DateTime? is required by the canonical WPF public contract.")]
    public DateTime? AddedDate { get; private set; }

    /// <summary>Gets the previously displayed date.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "RCS1170",
        Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST2332",
        Justification = "The canonical private auto-setter and compiler metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2016",
        Justification = "DateTime? is required by the canonical WPF public contract.")]
    public DateTime? RemovedDate { get; private set; }
}
