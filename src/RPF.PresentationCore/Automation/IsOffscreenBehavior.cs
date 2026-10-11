// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Specifies how the <c>AutomationPeer.IsOffscreen</c> property is determined.</summary>
public enum IsOffscreenBehavior
{
    /// <summary><c>AutomationPeer.IsOffscreen</c> is calculated based on the <c>UIElement.IsVisible</c> property.</summary>
    Default = 0,

    /// <summary><c>AutomationPeer.IsOffscreen</c> is <see langword="false" />.</summary>
    Onscreen = 1,

    /// <summary><c>AutomationPeer.IsOffscreen</c> is <see langword="true" />.</summary>
    Offscreen = 2,

    /// <summary><c>AutomationPeer.IsOffscreen</c> is calculated based on clip regions.</summary>
    FromClip = 3,
}
