// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort ApplicationSessionEndingParityV1631); license: third-party/dotnet-wpf/LICENSE.TXT.
#nullable disable annotations

namespace System.Windows;

/// <summary>Provides application behavior.</summary>
public partial class Application
{
    /// <summary>Stores the application session ending subscribers.</summary>
    private SessionEndingCancelEventHandler _sessionEnding;

    /// <summary>Occurs when the application receives a session ending notification.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "Pinned WPF metadata requires the canonical SessionEndingCancelEventHandler delegate identity.")]
    [SuppressMessage("Design", "SST2304", Justification = "Pinned WPF metadata requires the canonical SessionEndingCancelEventHandler delegate identity.")]
    public event SessionEndingCancelEventHandler SessionEnding
    {
        add
        {
            VerifyAccess();
            _sessionEnding += value;
            RPF.Presentation.SessionEndSignals.Update(true);
        }

        remove
        {
            VerifyAccess();
            _sessionEnding -= value;
            RPF.Presentation.SessionEndSignals.Update(_sessionEnding is not null);
        }
    }

    /// <summary>Tells the application that the session is about to end, as the platform hosts do when the operating system reports it.</summary>
    /// <param name="reason">The reason the session ends.</param>
    /// <returns>True when no handler canceled it: the application has then been shut down. False when the end of the session was canceled.</returns>
    internal bool HandleSessionEnding(ReasonSessionEnding reason)
    {
        VerifyAccess();
        SessionEndingCancelEventArgs e = new(reason);
        OnSessionEnding(e);
        if (e.Cancel)
        {
            return false;
        }

        Shutdown();
        return true;
    }

    /// <summary>Raises the session ending event on the application owner dispatcher.</summary>
    /// <param name="e">The session ending event data.</param>
    protected virtual void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        VerifyAccess();
        var handler = _sessionEnding;
        handler?.Invoke(this, e);
    }
}
