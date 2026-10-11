// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input.StylusPlugIns;
using RPF.Presentation.Input;

namespace System.Windows.Input;

/// <summary>Tracks one pen or touch contact between the reports of the host.</summary>
/// <param name="stylus">The stylus device of the contact.</param>
/// <param name="touch">The touch device of the contact, or null for a pen.</param>
internal sealed class PointerContact(StylusDevice stylus, HostTouchDevice? touch)
{
    /// <summary>Stores the plug-in collection that the stylus is in.</summary>
    private StylusPlugInCollection? _plugInTarget;

    /// <summary>Gets the stylus device of the contact.</summary>
    internal StylusDevice Stylus { get; } = stylus;

    /// <summary>Gets the touch device of the contact, or null for a pen.</summary>
    internal HostTouchDevice? Touch { get; } = touch;

    /// <summary>Gets or sets whether the press of the contact was promoted to the mouse, so its release must be promoted as well.</summary>
    internal bool MouseDown { get; set; }

    /// <summary>Gets or sets the mouse button the press of the contact was promoted to.</summary>
    internal MouseButton PromotedButton { get; set; }

    /// <summary>Gets or sets whether the touch down of the contact was reported, so its touch move and touch up are reported as well.</summary>
    internal bool TouchReported { get; set; }

    /// <summary>Gets or sets the pen flags of the previous report, used to find barrel button changes.</summary>
    internal HostPenState PreviousFlags { get; set; }

    /// <summary>Gets or sets the time the contact went down.</summary>
    internal int DownTime { get; set; }

    /// <summary>Gets or sets the position the contact went down at, relative to the root element.</summary>
    internal Point DownPosition { get; set; }

    /// <summary>Gets or sets whether the contact moved far enough to be a drag.</summary>
    internal bool Dragged { get; set; }

    /// <summary>Gets or sets whether the contact was held still long enough to be a hold.</summary>
    internal bool Held { get; set; }

    /// <summary>Gets or sets whether the barrel button was held when the contact went down.</summary>
    internal bool BarrelAtDown { get; set; }

    /// <summary>Gets or sets whether the hold cancelled the left mouse press that was promoted, so the release becomes a right click.</summary>
    internal bool HoldCancelledMouse { get; set; }

    /// <summary>Gets the callbacks that the plug-ins asked for after the current event was processed.</summary>
    internal List<(StylusPlugIn PlugIn, object Data)> PendingProcessed { get; } = [];

    /// <summary>Gets the plug-in collection that the stylus is in, which is notified when the stylus leaves it.</summary>
    /// <returns>The collection, or null.</returns>
    internal StylusPlugInCollection? GetPlugInTarget() => _plugInTarget;

    /// <summary>Sets the plug-in collection that the stylus is in.</summary>
    /// <param name="collection">The collection, or null when the stylus is in none.</param>
    internal void SetPlugInTarget(StylusPlugInCollection? collection) => _plugInTarget = collection;
}
