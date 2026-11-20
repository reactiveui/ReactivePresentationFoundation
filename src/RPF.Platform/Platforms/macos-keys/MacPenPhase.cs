// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Tells what a mouse event that carries tablet data does.</summary>
internal enum MacPenPhase
{
    /// <summary>The pen moved or its pressure, tilt or buttons changed.</summary>
    Moved,

    /// <summary>The pen touched the tablet.</summary>
    Pressed,

    /// <summary>The pen left the tablet.</summary>
    Released,
}
