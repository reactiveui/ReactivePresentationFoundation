// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Linux.Tests;

/// <summary>Identifies when the managed X11 owner is closed.</summary>
internal enum X11OwnerClosePhase
{
    /// <summary>Close while the chooser is visible.</summary>
    Visible,

    /// <summary>Close during an accepted callback.</summary>
    Accepted,

    /// <summary>Close during a vetoed callback.</summary>
    Vetoed,
}
