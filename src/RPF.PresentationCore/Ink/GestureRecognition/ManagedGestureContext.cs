// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>A context of the managed gesture recognizer: the enabled gestures and the conversion of strokes to the paths that the recognizer reads.</summary>
internal sealed class ManagedGestureContext : IGestureRecognizerContext
{
    /// <summary>The largest number of stylus points of a stroke that are read, as the recognizer of Windows reads.</summary>
    private const int MaximumStylusPoints = 10_000;

    /// <summary>The gestures that are enabled.</summary>
    private ApplicationGesture[] _enabledGestures = [ApplicationGesture.AllGestures];

    /// <inheritdoc />
    public void SetEnabledGestures(ApplicationGesture[] enabledGestures)
    {
        ArgumentNullException.ThrowIfNull(enabledGestures);
        _enabledGestures = (ApplicationGesture[])enabledGestures.Clone();
    }

    /// <inheritdoc />
    public GestureRecognitionResult[] Recognize(StrokeCollection strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (strokes.Count == 0)
        {
            return [];
        }

        var paths = new GestureStroke[strokes.Count];
        for (var index = 0; index < paths.Length; index++)
        {
            paths[index] = ToPath(strokes[index].StylusPoints);
        }

        return ManagedGestureClassifier.Recognize(paths, _enabledGestures);
    }

    /// <inheritdoc />
    public void Dispose()
    {
    }

    /// <summary>Converts stylus points to the path the recognizer reads.</summary>
    /// <param name="stylusPoints">The stylus points.</param>
    /// <returns>The path.</returns>
    private static GestureStroke ToPath(StylusPointCollection stylusPoints)
    {
        var count = Math.Min(stylusPoints.Count, MaximumStylusPoints);
        if (count == 0)
        {
            throw new InvalidOperationException("The gesture could not be recognized because a stroke has no stylus points.");
        }

        var points = new GesturePoint[count];
        for (var index = 0; index < count; index++)
        {
            points[index] = new(stylusPoints[index].X, stylusPoints[index].Y);
        }

        return GestureStroke.Create(points);
    }
}
