// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a stylus button transition.</summary>
public class StylusButtonEventArgs : StylusEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="StylusButtonEventArgs"/> class.</summary>
    /// <param name="stylusDevice">The stylus that owns the button.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    /// <param name="button">The button that changed.</param>
    public StylusButtonEventArgs(StylusDevice stylusDevice, int timestamp, StylusButton button)
        : base(stylusDevice, timestamp)
    {
        StylusButton = button;
    }

    /// <summary>Gets the button that changed.</summary>
    public StylusButton StylusButton { get; }

    /// <summary>Invokes a <see cref="StylusButtonEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="StylusButtonEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (StylusButtonEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Represents a method that handles a stylus button transition.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The stylus button event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF StylusButtonEventHandler delegate name.")]
public delegate void StylusButtonEventHandler(object sender, StylusButtonEventArgs e);

#nullable restore annotations
