// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Reports each stroke that an eraser passes over, as the segments of the eraser's path are added. Only the segments added since the previous call are tested.</summary>
public class IncrementalStrokeHitTester : IncrementalHitTester
{
    /// <summary>Stores the strokes that the eraser tests.</summary>
    private readonly StrokeCollection _strokes;

    /// <summary>Stores the shape of the eraser.</summary>
    private readonly StylusShape _eraserShape;

    /// <summary>Stores the last point of the path of the eraser, which the next segment starts at.</summary>
    private Point? _last;

    /// <summary>Stores the subscribers to the stroke hit event.</summary>
    private StrokeHitEventHandler _strokeHit;

    /// <summary>Initializes a new instance of the <see cref="IncrementalStrokeHitTester"/> class.</summary>
    /// <param name="strokes">The strokes to test.</param>
    /// <param name="eraserShape">The shape of the eraser.</param>
    internal IncrementalStrokeHitTester(StrokeCollection strokes, StylusShape eraserShape)
    {
        _strokes = strokes;
        _eraserShape = eraserShape;
    }

    /// <summary>Occurs when a segment of the path of the eraser passes over a stroke.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the StrokeHitEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the StrokeHitEventHandler delegate identity.")]
    public event StrokeHitEventHandler StrokeHit
    {
        add => _strokeHit += value;
        remove => _strokeHit -= value;
    }

    /// <summary>Adds points to the eraser's path and reports each stroke that the path now passes over.</summary>
    /// <param name="points">The points to add.</param>
    protected override void AddPointsCore(IEnumerable<Point> points)
    {
        List<Point> segment = [];
        if (_last is { } previous)
        {
            segment.Add(previous);
        }

        segment.AddRange(points);
        if (segment.Count == 0)
        {
            return;
        }

        _last = segment[^1];
        var snapshot = new Stroke[_strokes.Count];
        _strokes.CopyTo(snapshot, 0);
        foreach (var stroke in snapshot)
        {
            if (_strokes.Contains(stroke) && stroke.HitTest(segment, _eraserShape))
            {
                OnStrokeHit(new(stroke, segment, _eraserShape));
            }
        }
    }

    /// <summary>Raises the stroke hit event.</summary>
    /// <param name="eventArgs">The event data.</param>
    protected void OnStrokeHit(StrokeHitEventArgs eventArgs) => _strokeHit?.Invoke(this, eventArgs);
}

#nullable restore annotations
