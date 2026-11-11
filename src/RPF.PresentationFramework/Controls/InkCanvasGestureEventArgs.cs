// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Collections.ObjectModel;
using System.Windows.Ink;

namespace System.Windows.Controls;

/// <summary>Provides data for the InkCanvas gesture event.</summary>
public class InkCanvasGestureEventArgs : RoutedEventArgs
{
    /// <summary>The strokes that make up the gesture.</summary>
    private readonly StrokeCollection _strokes;

    /// <summary>The recognition results.</summary>
    private readonly ReadOnlyCollection<GestureRecognitionResult> _results;

    /// <summary>Initializes a new instance of the <see cref="InkCanvasGestureEventArgs"/> class.</summary>
    /// <param name="strokes">The strokes that make up the gesture.</param>
    /// <param name="gestureRecognitionResults">The recognition results.</param>
    public InkCanvasGestureEventArgs(StrokeCollection strokes, IEnumerable<GestureRecognitionResult> gestureRecognitionResults)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        ArgumentNullException.ThrowIfNull(gestureRecognitionResults);
        if (strokes.Count == 0)
        {
            throw new ArgumentException("The strokes collection cannot be empty.", nameof(strokes));
        }

        var results = new List<GestureRecognitionResult>(gestureRecognitionResults);
        if (results.Count == 0)
        {
            throw new ArgumentException("At least one recognition result is required.", nameof(gestureRecognitionResults));
        }

        _strokes = strokes;
        _results = new(results);
    }

    /// <summary>Gets or sets a value indicating whether the gesture should be treated as ink rather than a gesture.</summary>
    public bool Cancel { get; set; }

    /// <summary>Gets the strokes that make up the gesture.</summary>
    public StrokeCollection Strokes => _strokes;

    /// <summary>Gets the strokes that make up the gesture.</summary>
    /// <returns>The gesture strokes.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "Preserves the canonical WPF method signature.")]
    public StrokeCollection GetStrokes() => _strokes;

    /// <summary>Gets the possible gestures, ordered by confidence.</summary>
    /// <returns>The recognition results.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "Preserves the canonical WPF method signature.")]
    public ReadOnlyCollection<GestureRecognitionResult> GetGestureRecognitionResults() => _results;
}
