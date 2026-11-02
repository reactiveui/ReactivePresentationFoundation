// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Provides data for a change to the strokes that a lasso selects.</summary>
public class LassoSelectionChangedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="LassoSelectionChangedEventArgs"/> class.</summary>
    /// <param name="selectedStrokes">The strokes that the lasso newly selected.</param>
    /// <param name="deselectedStrokes">The strokes that the lasso no longer selects.</param>
    internal LassoSelectionChangedEventArgs(StrokeCollection selectedStrokes, StrokeCollection deselectedStrokes)
    {
        SelectedStrokes = selectedStrokes;
        DeselectedStrokes = deselectedStrokes;
    }

    /// <summary>Gets the strokes that the lasso no longer selects.</summary>
    public StrokeCollection DeselectedStrokes { get; }

    /// <summary>Gets the strokes that the lasso newly selected.</summary>
    public StrokeCollection SelectedStrokes { get; }
}

/// <summary>Represents the method that handles a change to the strokes that a lasso selects.</summary>
/// <param name="sender">The object that raised the event.</param>
/// <param name="e">The event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF LassoSelectionChangedEventHandler delegate name.")]
public delegate void LassoSelectionChangedEventHandler(object sender, LassoSelectionChangedEventArgs e);

#nullable restore annotations
