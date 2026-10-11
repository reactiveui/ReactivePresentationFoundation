// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility;

namespace RPF.Linux.AtSpi;

/// <summary>Settings for the AT-SPI bridge.</summary>
public sealed class AtSpiBridgeOptions : AccessibilityOptions
{
    /// <summary>Gets or sets the address of the accessibility bus; null asks the session bus for it.</summary>
    /// <remarks>Tests and sandboxes use this to reach a private bus. Desktop sessions leave it null.</remarks>
    public string? BusAddress { get; set; }
}
