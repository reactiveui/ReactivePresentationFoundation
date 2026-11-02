// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Selects the strokes that a lasso covers, as its vertices are added.</summary>
public class IncrementalLassoHitTester : IncrementalHitTester
{
    /// <summary>Stores the strokes that the lasso tests.</summary>
    private readonly StrokeCollection _strokes;

    /// <summary>Stores the percentage of a stroke that must be inside the lasso.</summary>
    private readonly int _percentageWithinLasso;

    /// <summary>Stores the vertices of the lasso, in order.</summary>
    private readonly List<Point> _lasso = [];

    /// <summary>Stores the strokes that the lasso currently selects.</summary>
    private readonly StrokeCollection _selected = new();

    /// <summary>Stores the subscribers to the selection changed event.</summary>
    private LassoSelectionChangedEventHandler _selectionChanged;

    /// <summary>Initializes a new instance of the <see cref="IncrementalLassoHitTester"/> class.</summary>
    /// <param name="strokes">The strokes to test.</param>
    /// <param name="percentageWithinLasso">The percentage of a stroke that must be inside the lasso.</param>
    internal IncrementalLassoHitTester(StrokeCollection strokes, int percentageWithinLasso)
    {
        _strokes = strokes;
        _percentageWithinLasso = percentageWithinLasso;
    }

    /// <summary>Occurs when the strokes that the lasso selects change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the LassoSelectionChangedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the LassoSelectionChangedEventHandler delegate identity.")]
    public event LassoSelectionChangedEventHandler SelectionChanged
    {
        add => _selectionChanged += value;
        remove => _selectionChanged -= value;
    }

    /// <summary>Adds vertices to the lasso and reports the strokes whose selection changed.</summary>
    /// <param name="points">The vertices to add.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1208", Justification = "The guard keeps the selection event raised only when the selection changed.")]
    protected override void AddPointsCore(IEnumerable<Point> points)
    {
        _lasso.AddRange(points);
        var selected = new StrokeCollection();
        foreach (var stroke in _strokes)
        {
            if (stroke.HitTest(_lasso, _percentageWithinLasso))
            {
                selected.Add(stroke);
            }
        }

        var newlySelected = new StrokeCollection();
        foreach (var stroke in selected)
        {
            if (_selected.IndexOf(stroke) < 0)
            {
                newlySelected.Add(stroke);
            }
        }

        var deselected = new StrokeCollection();
        foreach (var stroke in _selected)
        {
            if (selected.IndexOf(stroke) < 0)
            {
                deselected.Add(stroke);
            }
        }

        _selected.Clear();
        _selected.Add(selected);
        if (newlySelected.Count > 0 || deselected.Count > 0)
        {
            OnSelectionChanged(new(newlySelected, deselected));
        }
    }

    /// <summary>Raises the selection changed event.</summary>
    /// <param name="eventArgs">The event data.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1208", Justification = "The guard keeps the event raised only when the selection changed.")]
    protected void OnSelectionChanged(LassoSelectionChangedEventArgs eventArgs) => _selectionChanged?.Invoke(this, eventArgs);
}

#nullable restore annotations
