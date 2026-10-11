// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Describes the coordinate space accepted by a native transient-surface host.</summary>
public enum PopupCoordinateSpace
{
    /// <summary>Popup bounds and geometry use logical desktop screen coordinates.</summary>
    Screen,

    /// <summary>Popup bounds use logical coordinates relative to the owning surface.</summary>
    OwnerClient,
}
