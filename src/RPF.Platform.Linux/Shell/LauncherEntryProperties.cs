// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.Linux;

/// <summary>The properties of the <c>com.canonical.Unity.LauncherEntry</c> interface that the taskbar item of an application sets.</summary>
/// <param name="ProgressVisible">Whether the launcher shows a progress bar.</param>
/// <param name="Progress">The completed fraction, from 0 to 1.</param>
/// <param name="Urgent">Whether the launcher asks for attention.</param>
/// <param name="Quicklist">The object path of the <c>com.canonical.dbusmenu</c> menu that the launcher shows, or null for none.</param>
internal readonly record struct LauncherEntryProperties(bool ProgressVisible, double Progress, bool Urgent, string? Quicklist)
{
    /// <summary>Maps the progress of a taskbar item to launcher properties.</summary>
    /// <param name="state">The progress state.</param>
    /// <param name="value">The progress value.</param>
    /// <param name="quicklist">The object path of the menu, or null.</param>
    /// <returns>
    /// None hides the bar. Normal and Paused show the value. Error shows the value and asks for attention. Indeterminate shows the bar with no value,
    /// because the launcher has no indeterminate state.
    /// </returns>
    internal static LauncherEntryProperties From(TaskbarItemProgressState state, double value, string? quicklist) => state switch
    {
        TaskbarItemProgressState.Normal or TaskbarItemProgressState.Paused => new(true, value, false, quicklist),
        TaskbarItemProgressState.Error => new(true, value, true, quicklist),
        TaskbarItemProgressState.Indeterminate => new(true, 0, false, quicklist),
        _ => new(false, 0, false, quicklist),
    };
}
