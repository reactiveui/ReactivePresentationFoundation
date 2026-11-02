// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Ink;

/// <summary>Provides data for a change that replaces the stylus points of a stroke.</summary>
public class StylusPointsReplacedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="StylusPointsReplacedEventArgs"/> class.</summary>
    /// <param name="newStylusPoints">The stylus points that replaced the previous ones, which must not be null.</param>
    /// <param name="previousStylusPoints">The stylus points that were replaced, which must not be null.</param>
    public StylusPointsReplacedEventArgs(StylusPointCollection newStylusPoints, StylusPointCollection previousStylusPoints)
    {
        ArgumentNullException.ThrowIfNull(newStylusPoints);
        ArgumentNullException.ThrowIfNull(previousStylusPoints);
        NewStylusPoints = newStylusPoints;
        PreviousStylusPoints = previousStylusPoints;
    }

    /// <summary>Gets the stylus points that replaced the previous ones.</summary>
    public StylusPointCollection NewStylusPoints { get; }

    /// <summary>Gets the stylus points that were replaced.</summary>
    public StylusPointCollection PreviousStylusPoints { get; }
}

/// <summary>Represents the method that handles a change of a stroke's stylus points.</summary>
/// <param name="sender">The object that raised the event.</param>
/// <param name="e">The event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF StylusPointsReplacedEventHandler delegate name.")]
public delegate void StylusPointsReplacedEventHandler(object sender, StylusPointsReplacedEventArgs e);
