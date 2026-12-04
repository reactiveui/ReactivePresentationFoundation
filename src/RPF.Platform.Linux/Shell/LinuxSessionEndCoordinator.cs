// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Platform.Linux;

/// <summary>
/// Decides when the session ending event is raised for the messages of the login manager and the session manager. The session manager asks
/// the application whether the session may end and can be answered; the login manager only announces a shutdown, which cannot be canceled.
/// Both can report the same end of the session, and the application is told once.
/// </summary>
internal sealed class LinuxSessionEndCoordinator
{
    /// <summary>Serializes the messages of the two buses; the application answers while the lock is held.</summary>
    private readonly Lock _gate = new();

    /// <summary>Raises the session ending event with a reason and returns false when a handler canceled the end of the session.</summary>
    private readonly Func<ReasonSessionEnding, bool> _ask;

    /// <summary>Whether the login manager announced a shutdown that was not canceled.</summary>
    private bool _shutdownAnnounced;

    /// <summary>Whether the event was raised for the session end that is under way.</summary>
    private bool _raised;

    /// <summary>The answer the application gave when the event was raised.</summary>
    private bool _answer = true;

    /// <summary>Initializes a new instance of the <see cref="LinuxSessionEndCoordinator"/> class.</summary>
    /// <param name="ask">Raises the session ending event with a reason and returns false when a handler canceled the end of the session.</param>
    internal LinuxSessionEndCoordinator(Func<ReasonSessionEnding, bool> ask) => _ask = ask;

    /// <summary>Handles <c>QueryEndSession</c> of the session manager.</summary>
    /// <returns>False when a handler canceled the end of the session, so that the session manager is told that the application is not ready.</returns>
    internal bool QueryEndSession()
    {
        lock (_gate)
        {
            if (_raised)
            {
                return _answer;
            }

            _answer = _ask(_shutdownAnnounced ? ReasonSessionEnding.Shutdown : ReasonSessionEnding.Logoff);

            // A canceled query is over; the session manager asks again if the user tries again.
            _raised = _answer;
            return _answer;
        }
    }

    /// <summary>Handles <c>PrepareForShutdown</c> of the login manager.</summary>
    /// <param name="starting">True when the computer is about to shut down or restart, false when that was canceled.</param>
    /// <returns>True when the application may let the shutdown go on: it has no handler that canceled, or the cancellation cannot stop the login manager anyway.</returns>
    internal bool PrepareForShutdown(bool starting)
    {
        lock (_gate)
        {
            if (!starting)
            {
                Reset();
                return true;
            }

            _shutdownAnnounced = true;
            if (_raised)
            {
                return _answer;
            }

            // The login manager does not wait for an answer: the handlers run while the delay inhibitor holds the shutdown back.
            _answer = _ask(ReasonSessionEnding.Shutdown);
            _raised = true;
            return _answer;
        }
    }

    /// <summary>Handles <c>CancelEndSession</c> of the session manager: whatever was announced is over.</summary>
    internal void CancelEndSession()
    {
        lock (_gate)
        {
            Reset();
        }
    }

    /// <summary>Forgets the session end that was under way.</summary>
    private void Reset()
    {
        _shutdownAnnounced = false;
        _raised = false;
        _answer = true;
    }
}
