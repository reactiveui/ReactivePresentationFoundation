// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Platform;

/// <summary>Maps the button identities of native pointer packets to mouse buttons.</summary>
internal static class PointerButtonMapping
{
    /// <summary>The host identity of the left button.</summary>
    private const uint Left = 1;

    /// <summary>The host identity of the right button.</summary>
    private const uint Right = 2;

    /// <summary>The host identity of the middle button.</summary>
    private const uint Middle = 3;

    /// <summary>The host identity of the first extra button.</summary>
    private const uint ExtraOne = 4;

    /// <summary>The host identity of the second extra button.</summary>
    private const uint ExtraTwo = 5;

    /// <summary>Maps a host button identity to a mouse button.</summary>
    /// <param name="host">The identity a packet carries.</param>
    /// <param name="button">The mouse button, when the identity names one.</param>
    /// <returns>Whether the identity names a mouse button.</returns>
    internal static bool TryMap(uint host, out MouseButton button)
    {
        MouseButton? mapped = host switch
        {
            Left => MouseButton.Left,
            Right => MouseButton.Right,
            Middle => MouseButton.Middle,
            ExtraOne => MouseButton.XButton1,
            ExtraTwo => MouseButton.XButton2,
            _ => null,
        };
        button = mapped ?? MouseButton.Left;
        return mapped is not null;
    }
}
