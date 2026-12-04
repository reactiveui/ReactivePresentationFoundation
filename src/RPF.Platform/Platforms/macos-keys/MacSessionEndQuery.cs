// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Platform.MacOS;

/// <summary>
/// Maps the termination query of macOS (<c>applicationShouldTerminate:</c>) to the session ending event of the application. The workspace sends
/// <c>NSWorkspaceWillPowerOffNotification</c> before it asks the applications to terminate for a shutdown or restart; a query without that
/// notification is a logoff.
/// </summary>
internal sealed class MacSessionEndQuery
{
    /// <summary>The value of <c>NSTerminateCancel</c>: the application stays open.</summary>
    internal const int TerminateCancel = 0;

    /// <summary>The value of <c>NSTerminateNow</c>: the application may terminate.</summary>
    internal const int TerminateNow = 1;

    /// <summary>Stores the answer to the session ending event, which returns false when a handler canceled the end of the session.</summary>
    private readonly Func<ReasonSessionEnding, bool> _ask;

    /// <summary>Stores whether the workspace announced a power off since the last query was answered.</summary>
    private bool _powerOffAnnounced;

    /// <summary>Initializes a new instance of the <see cref="MacSessionEndQuery"/> class.</summary>
    /// <param name="ask">Raises the session ending event with a reason and returns false when a handler canceled the end of the session.</param>
    internal MacSessionEndQuery(Func<ReasonSessionEnding, bool> ask) => _ask = ask;

    /// <summary>Gets a value indicating whether the workspace announced a power off that no query has answered yet.</summary>
    internal bool PowerOffAnnounced => _powerOffAnnounced;

    /// <summary>Records that the workspace is about to power off.</summary>
    internal void NotePowerOff() => _powerOffAnnounced = true;

    /// <summary>Answers a termination query.</summary>
    /// <param name="reply">The reply for AppKit: <see cref="TerminateNow"/> when the session may end, <see cref="TerminateCancel"/> when a handler canceled it.</param>
    /// <returns>The reason that was reported to the application.</returns>
    internal ReasonSessionEnding Answer(out int reply)
    {
        var reason = _powerOffAnnounced ? ReasonSessionEnding.Shutdown : ReasonSessionEnding.Logoff;
        var allowed = _ask(reason);
        reply = allowed ? TerminateNow : TerminateCancel;

        // A canceled shutdown is over; the next query is a new request and needs a new announcement.
        _powerOffAnnounced = false;
        return reason;
    }
}
