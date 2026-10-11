// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Ink;

namespace System.Windows.Controls;

/// <summary>Provides data for the InkCanvas selection-changing event.</summary>
public class InkCanvasSelectionChangingEventArgs : CancelEventArgs
{
    /// <summary>The strokes proposed for selection.</summary>
    private StrokeCollection _strokes;

    /// <summary>The elements proposed for selection.</summary>
    private List<UIElement> _elements;

    /// <summary>Initializes a new instance of the <see cref="InkCanvasSelectionChangingEventArgs"/> class.</summary>
    /// <param name="selectedStrokes">The strokes proposed for selection.</param>
    /// <param name="selectedElements">The elements proposed for selection.</param>
    internal InkCanvasSelectionChangingEventArgs(StrokeCollection selectedStrokes, IList<UIElement> selectedElements)
    {
        ArgumentNullException.ThrowIfNull(selectedStrokes);
        ArgumentNullException.ThrowIfNull(selectedElements);
        _strokes = selectedStrokes;
        _elements = new(selectedElements);
    }

    /// <summary>Gets the strokes that will be selected.</summary>
    /// <returns>The strokes.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "Preserves the canonical WPF method signature.")]
    public StrokeCollection GetSelectedStrokes() => new(_strokes);

    /// <summary>Gets the elements that will be selected.</summary>
    /// <returns>The elements.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "Preserves the canonical WPF method signature.")]
    public ReadOnlyCollection<UIElement> GetSelectedElements() => new(_elements);

    /// <summary>Replaces the strokes that will be selected.</summary>
    /// <param name="selectedStrokes">The new strokes.</param>
    public void SetSelectedStrokes(StrokeCollection selectedStrokes)
    {
        ArgumentNullException.ThrowIfNull(selectedStrokes);
        _strokes = new(selectedStrokes);
    }

    /// <summary>Replaces the elements that will be selected.</summary>
    /// <param name="selectedElements">The new elements.</param>
    public void SetSelectedElements(IEnumerable<UIElement> selectedElements)
    {
        ArgumentNullException.ThrowIfNull(selectedElements);
        _elements = new(selectedElements);
    }
}
