// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Automation;

/// <summary>Describes how much of the automation tree below a peer may have changed.</summary>
public enum AutomationPeerInvalidation
{
    /// <summary>Only the peer's own data changed.</summary>
    Data = 0,

    /// <summary>The peer's child set, or the position of its direct children, changed.</summary>
    Children = 1,

    /// <summary>Everything below the peer may have changed, such as when an ancestor is hidden.</summary>
    Subtree = 2,
}
