// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a system gesture performed with a stylus.</summary>
public class StylusSystemGestureEventArgs : StylusEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="StylusSystemGestureEventArgs"/> class.</summary>
    /// <param name="stylusDevice">The stylus that performed the gesture.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    /// <param name="systemGesture">The gesture that was performed.</param>
    public StylusSystemGestureEventArgs(StylusDevice stylusDevice, int timestamp, SystemGesture systemGesture)
        : base(stylusDevice, timestamp)
    {
        SystemGesture = systemGesture;
    }

    /// <summary>Gets the gesture that was performed.</summary>
    public SystemGesture SystemGesture { get; }

    /// <summary>Invokes a <see cref="StylusSystemGestureEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="StylusSystemGestureEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (StylusSystemGestureEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Represents a method that handles a stylus system gesture.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The stylus system gesture event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF StylusSystemGestureEventHandler delegate name.")]
public delegate void StylusSystemGestureEventHandler(object sender, StylusSystemGestureEventArgs e);

#nullable restore annotations
