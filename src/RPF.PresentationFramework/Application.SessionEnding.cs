// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/ApplicationSessionEndingParityV1631/Guidance.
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
        }

        remove
        {
            VerifyAccess();
            _sessionEnding -= value;
        }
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
