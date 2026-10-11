// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Translates the button numbers of Cocoa mouse events into the host button identities.</summary>
internal static class MacMouseButtons
{
    /// <summary>The Cocoa button number of the middle button.</summary>
    private const long CocoaMiddle = 2;

    /// <summary>The Cocoa button number of the first extra button.</summary>
    private const long CocoaExtraOne = 3;

    /// <summary>The Cocoa button number of the second extra button.</summary>
    private const long CocoaExtraTwo = 4;

    /// <summary>The host identity of the middle button.</summary>
    private const uint HostMiddle = 3;

    /// <summary>The host identity of the first extra button.</summary>
    private const uint HostExtraOne = 4;

    /// <summary>The host identity of the second extra button.</summary>
    private const uint HostExtraTwo = 5;

    /// <summary>Maps the button number of an other-mouse event to a host button identity.</summary>
    /// <param name="buttonNumber">The button number of the event; the left and right buttons have their own event types.</param>
    /// <returns>The host identity, or zero for a button that has none.</returns>
    internal static uint FromOtherButtonNumber(long buttonNumber) => buttonNumber switch
    {
        CocoaMiddle => HostMiddle,
        CocoaExtraOne => HostExtraOne,
        CocoaExtraTwo => HostExtraTwo,
        _ => 0,
    };
}
