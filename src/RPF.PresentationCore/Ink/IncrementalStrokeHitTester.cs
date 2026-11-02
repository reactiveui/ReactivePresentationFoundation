// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Reports each stroke that an eraser passes over, as the eraser's path is added.</summary>
public class IncrementalStrokeHitTester : IncrementalHitTester
{
    /// <summary>Stores the strokes that the eraser tests.</summary>
    private readonly StrokeCollection _strokes;

    /// <summary>Stores the shape of the eraser.</summary>
    private readonly StylusShape _eraserShape;

    /// <summary>Stores the path the eraser has followed so far.</summary>
    private readonly List<Point> _path = [];

    /// <summary>Stores the strokes that have already been reported.</summary>
    private readonly StrokeCollection _reported = new();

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

    /// <summary>Occurs when the eraser passes over a stroke for the first time.</summary>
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
        _path.AddRange(points);
        foreach (var stroke in _strokes)
        {
            if (_reported.IndexOf(stroke) < 0 && stroke.HitTest(_path, _eraserShape))
            {
                _reported.Add(stroke);
                OnStrokeHit(new(stroke, _path, _eraserShape));
            }
        }
    }

    /// <summary>Raises the stroke hit event.</summary>
    /// <param name="eventArgs">The event data.</param>
    protected void OnStrokeHit(StrokeHitEventArgs eventArgs) => _strokeHit?.Invoke(this, eventArgs);
}

#nullable restore annotations
