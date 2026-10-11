// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes stylus input and the stylus that produced it.</summary>
public class StylusEventArgs : InputEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="StylusEventArgs"/> class.</summary>
    /// <param name="stylus">The stylus that produced the input.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    public StylusEventArgs(StylusDevice stylus, int timestamp)
        : base(stylus, timestamp)
    {
        StylusDevice = stylus;
    }

    /// <summary>Gets whether the stylus was in the air above the tablet when the input occurred.</summary>
    public bool InAir => StylusDevice?.InAir ?? false;

    /// <summary>Gets whether the stylus was inverted when the input occurred.</summary>
    public bool Inverted => StylusDevice?.Inverted ?? false;

    /// <summary>Gets the stylus that produced the input.</summary>
    public StylusDevice StylusDevice { get; }

    /// <summary>Gets the stylus position relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The position relative to the element.</returns>
    public Point GetPosition(IInputElement relativeTo) => StylusDevice.GetPosition(relativeTo);

    /// <summary>Gets the stylus points relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The stylus points relative to the element.</returns>
    public StylusPointCollection GetStylusPoints(IInputElement relativeTo) => StylusDevice.GetStylusPoints(relativeTo);

    /// <summary>Gets the stylus points relative to an element in a subset description.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <param name="subsetToReformatTo">The subset description to convert to.</param>
    /// <returns>The stylus points relative to the element.</returns>
    public StylusPointCollection GetStylusPoints(IInputElement relativeTo, StylusPointDescription subsetToReformatTo) =>
        StylusDevice.GetStylusPoints(relativeTo, subsetToReformatTo);

    /// <summary>Invokes a <see cref="StylusEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="StylusEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (StylusEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Represents a method that handles stylus input.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The stylus event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF StylusEventHandler delegate name.")]
public delegate void StylusEventHandler(object sender, StylusEventArgs e);

#nullable restore annotations
