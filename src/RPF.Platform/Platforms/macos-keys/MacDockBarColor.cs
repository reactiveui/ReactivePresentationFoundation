// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>The colour of the progress bar drawn on the dock tile, named after the Windows taskbar colours it stands for.</summary>
internal enum MacDockBarColor
{
    /// <summary>The system accent colour, which stands for the green bar of a normal progress on Windows.</summary>
    Normal,

    /// <summary>The system yellow, for a progress that is paused.</summary>
    Paused,

    /// <summary>The system red, for a progress that failed.</summary>
    Error,
}
