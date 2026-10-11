// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Optionally creates a native window before it is shown.</summary>
internal interface IHiddenNativeWindowBackend
{
    /// <summary>Creates a hidden top-level window.</summary>
    /// <param name="title">The UTF-8 title.</param>
    /// <param name="width">The client width.</param>
    /// <param name="height">The client height.</param>
    /// <returns>The window identity, or zero on failure.</returns>
    ulong CreateHidden(ReadOnlySpan<byte> title, uint width, uint height);

    /// <summary>Shows an existing prepared window.</summary>
    /// <param name="handle">The window identity.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int ShowPrepared(ulong handle);
}
