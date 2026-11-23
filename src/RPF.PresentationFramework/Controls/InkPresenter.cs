// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Automation.Peers;
using System.Windows.Ink;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Renders a <see cref="StrokeCollection"/> on a surface.</summary>
/// <remarks>
/// Strokes are drawn in <see cref="UIElement.OnRender"/>. Visuals passed to <see cref="AttachVisuals"/> become visual children
/// of the presenter, drawn above the strokes, until they are detached again.
/// </remarks>
public class InkPresenter : Decorator
{
    /// <summary>Identifies the <see cref="Strokes"/> dependency property.</summary>
    public static readonly DependencyProperty StrokesProperty = DependencyProperty.Register(
        nameof(Strokes),
        typeof(StrokeCollection),
        typeof(InkPresenter),
        new FrameworkPropertyMetadata(null, OnStrokesChanged));

    /// <summary>The visuals attached for incremental rendering.</summary>
    private readonly List<Visual> _attachedVisuals = [];

    /// <summary>Initializes a new instance of the <see cref="InkPresenter"/> class.</summary>
    public InkPresenter() => SetValue(StrokesProperty, new StrokeCollection());

    /// <summary>Gets or sets the strokes to render.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "Preserves the canonical WPF settable dependency property.")]
    public StrokeCollection Strokes
    {
        get => (StrokeCollection)GetValue(StrokesProperty)!;
        set => SetValue(StrokesProperty, value ?? throw new ArgumentNullException(nameof(value)));
    }

    /// <summary>Gets the number of visual children, which are the child and the attached visuals.</summary>
    protected override int VisualChildrenCount => base.VisualChildrenCount + _attachedVisuals.Count;

    /// <summary>Attaches a visual that renders a stroke incrementally.</summary>
    /// <param name="visual">The visual to attach.</param>
    /// <param name="drawingAttributes">The drawing attributes of the stroke.</param>
    public void AttachVisuals(Visual visual, DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(drawingAttributes);
        if (_attachedVisuals.Contains(visual))
        {
            return;
        }

        _attachedVisuals.Add(visual);
        AddVisualChild(visual);
        InvalidateVisual();
    }

    /// <summary>Detaches a visual previously attached with <see cref="AttachVisuals"/>.</summary>
    /// <param name="visual">The visual to detach.</param>
    public void DetachVisuals(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        if (!_attachedVisuals.Remove(visual))
        {
            return;
        }

        RemoveVisualChild(visual);
        InvalidateVisual();
    }

    /// <summary>Determines whether a visual is attached.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns><see langword="true"/> when the visual was attached and not detached since.</returns>
    internal bool ContainsAttachedVisual(Visual visual) => _attachedVisuals.Contains(visual);

    /// <summary>Gets the visual child at an index.</summary>
    /// <param name="index">The zero-based index; the attached visuals follow the child.</param>
    /// <returns>The child.</returns>
    protected override Visual GetVisualChild(int index)
    {
        var childCount = base.VisualChildrenCount;
        return index < childCount ? base.GetVisualChild(index) : _attachedVisuals[index - childCount];
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new InkPresenterAutomationPeer(this);

    /// <summary>Draws the strokes.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        foreach (var stroke in Strokes)
        {
            stroke.DrawInternal(drawingContext, stroke.DrawingAttributes, stroke.IsSelected);
        }
    }

    /// <summary>Re-subscribes to the new strokes and redraws.</summary>
    /// <param name="d">The presenter.</param>
    /// <param name="e">The change data.</param>
    private static void OnStrokesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var presenter = (InkPresenter)d;
        if (e.OldValue is StrokeCollection oldStrokes)
        {
            oldStrokes.StrokesChanged -= presenter.OnStrokesCollectionChanged;
            foreach (var stroke in oldStrokes)
            {
                stroke.Invalidated -= presenter.OnStrokeInvalidated;
            }
        }

        if (e.NewValue is StrokeCollection newStrokes)
        {
            newStrokes.StrokesChanged += presenter.OnStrokesCollectionChanged;
            foreach (var stroke in newStrokes)
            {
                stroke.Invalidated += presenter.OnStrokeInvalidated;
            }
        }

        presenter.InvalidateVisual();
    }

    /// <summary>Redraws when strokes are added or removed.</summary>
    /// <param name="sender">The strokes.</param>
    /// <param name="e">The change data.</param>
    private void OnStrokesCollectionChanged(object sender, StrokeCollectionChangedEventArgs e)
    {
        foreach (var stroke in e.Removed)
        {
            stroke.Invalidated -= OnStrokeInvalidated;
        }

        foreach (var stroke in e.Added)
        {
            stroke.Invalidated += OnStrokeInvalidated;
        }

        InvalidateVisual();
    }

    /// <summary>Redraws when a stroke changes, for instance because it is transformed or selected.</summary>
    /// <param name="sender">The stroke.</param>
    /// <param name="e">The event data.</param>
    private void OnStrokeInvalidated(object? sender, EventArgs e) => InvalidateVisual();
}
