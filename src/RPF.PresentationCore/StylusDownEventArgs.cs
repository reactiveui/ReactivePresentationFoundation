// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes the moment a stylus touches the tablet.</summary>
public class StylusDownEventArgs : StylusEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="StylusDownEventArgs"/> class.</summary>
    /// <param name="stylusDevice">The stylus that touched the tablet.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    public StylusDownEventArgs(StylusDevice stylusDevice, int timestamp)
        : base(stylusDevice, timestamp)
    {
    }

    /// <summary>Gets the number of taps in the current tap sequence, which is zero until tap tracking reports one.</summary>
    public int TapCount { get; internal set; }

    /// <summary>Invokes a <see cref="StylusDownEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="StylusDownEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (StylusDownEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Represents a method that handles a stylus touching the tablet.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The stylus down event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF StylusDownEventHandler delegate name.")]
public delegate void StylusDownEventHandler(object sender, StylusDownEventArgs e);

#nullable restore annotations
