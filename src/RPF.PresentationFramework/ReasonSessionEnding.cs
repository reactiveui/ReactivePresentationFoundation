// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies the reason for which the user's session is ending. Used by the <c>System.Windows.SessionEndingCancelEventArgs.ReasonSessionEnding</c> property.</summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2313", Justification = "Canonical WPF metadata specifies Byte enum storage.")]
public enum ReasonSessionEnding : byte
{
    /// <summary>The session is ending because the user is logging off.</summary>
    Logoff = 0,

    /// <summary>The session is ending because the user is shutting down Windows.</summary>
    Shutdown = 1,
}
