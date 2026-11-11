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
/// Strokes are drawn in <see cref="UIElement.OnRender"/>. Visuals passed to <see cref="AttachVisuals"/> are tracked
/// so that they can be detached again, but incremental (dynamic) rendering of them is not performed.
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
    }

    /// <summary>Detaches a visual previously attached with <see cref="AttachVisuals"/>.</summary>
    /// <param name="visual">The visual to detach.</param>
    public void DetachVisuals(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        _ = _attachedVisuals.Remove(visual);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new InkPresenterAutomationPeer(this);

    /// <summary>Draws the strokes.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        Strokes.Draw(drawingContext);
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
        }

        if (e.NewValue is StrokeCollection newStrokes)
        {
            newStrokes.StrokesChanged += presenter.OnStrokesCollectionChanged;
        }

        presenter.InvalidateVisual();
    }

    /// <summary>Redraws when strokes are added or removed.</summary>
    /// <param name="sender">The strokes.</param>
    /// <param name="e">The change data.</param>
    private void OnStrokesCollectionChanged(object sender, StrokeCollectionChangedEventArgs e) => InvalidateVisual();
}
