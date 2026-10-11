// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Linux;

/// <summary>Receives the keys that the IBus input method held and did not use.</summary>
internal interface IIBusKeyTarget
{
    /// <summary>Gives a key to the window of a surface.</summary>
    /// <param name="surface">The surface that had keyboard focus when the key happened.</param>
    /// <param name="key">The key.</param>
    void Deliver(uint surface, in WaylandKeyEvent key);
}
