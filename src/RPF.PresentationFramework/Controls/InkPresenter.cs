// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/InkPresenter.cs.
using System.Windows.Automation.Peers;
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Controls;

/// <summary>Renders a <see cref="StrokeCollection"/> on a surface.</summary>
/// <remarks>
/// The strokes are rendered by a visual tree that is the second visual child of the presenter, above the child: highlighters at the bottom
/// grouped by colour, then regular ink, then the visuals passed to <see cref="AttachVisuals"/>. The presenter measures to include the strokes.
/// </remarks>
public class InkPresenter : Decorator
{
    /// <summary>Identifies the <see cref="Strokes"/> dependency property.</summary>
    public static readonly DependencyProperty StrokesProperty = DependencyProperty.Register(
        nameof(Strokes),
        typeof(StrokeCollection),
        typeof(InkPresenter),
        new FrameworkPropertyMetadata(null, OnStrokesChanged));

    /// <summary>The renderer that builds the visuals of the strokes.</summary>
    private readonly Renderer _renderer = new();

    /// <summary>The bounds of the strokes, or null when they have to be computed again.</summary>
    private Rect? _cachedBounds;

    /// <summary>Whether the root of the renderer is a visual child.</summary>
    private bool _hasAddedRoot;

    /// <summary>The constraint that the child was measured with, or empty when there is no child.</summary>
    private Size _constraintSize = Size.Empty;

    /// <summary>Initializes a new instance of the <see cref="InkPresenter"/> class.</summary>
    public InkPresenter()
    {
        SetValue(StrokesProperty, new StrokeCollection());
        FollowHighContrast();
    }

    /// <summary>Gets or sets the strokes to render.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "Preserves the canonical WPF settable dependency property.")]
    public StrokeCollection Strokes
    {
        get => (StrokeCollection)GetValue(StrokesProperty)!;
        set => SetValue(StrokesProperty, value ?? throw new ArgumentNullException(nameof(value)));
    }

    /// <summary>Gets the number of visual children, which are the child and the root of the stroke visuals once they exist.</summary>
    protected override int VisualChildrenCount => base.VisualChildrenCount + (_hasAddedRoot ? 1 : 0);

    /// <summary>Gets the bounds of the strokes.</summary>
    private Rect StrokesBounds => _cachedBounds ??= Strokes.GetBounds();

    /// <summary>Attaches a visual that renders a stroke incrementally.</summary>
    /// <param name="visual">The visual to attach.</param>
    /// <param name="drawingAttributes">The drawing attributes of the stroke; highlighter visuals are placed below regular ink.</param>
    /// <exception cref="InvalidOperationException">The visual is attached already.</exception>
    public void AttachVisuals(Visual visual, DrawingAttributes drawingAttributes)
    {
        VerifyAccess();
        EnsureRootVisual();
        _renderer.AttachIncrementalRendering(visual, drawingAttributes);
    }

    /// <summary>Detaches a visual previously attached with <see cref="AttachVisuals"/>.</summary>
    /// <param name="visual">The visual to detach.</param>
    /// <exception cref="InvalidOperationException">The visual is not attached.</exception>
    public void DetachVisuals(Visual visual)
    {
        VerifyAccess();
        EnsureRootVisual();
        _renderer.DetachIncrementalRendering(visual);
    }

    /// <summary>Determines whether a visual is attached.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns><see langword="true"/> when the visual was attached and not detached since.</returns>
    internal bool ContainsAttachedVisual(Visual visual)
    {
        VerifyAccess();
        return _renderer.ContainsAttachedIncrementalRenderingVisual(visual);
    }

    /// <summary>Determines whether an attached visual is in the part of the visual tree that its drawing attributes select.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="drawingAttributes">The drawing attributes.</param>
    /// <returns>Whether the visual is positioned correctly.</returns>
    internal bool AttachedVisualIsPositionedCorrectly(Visual visual, DrawingAttributes drawingAttributes)
    {
        VerifyAccess();
        return _renderer.AttachedVisualIsPositionedCorrectly(visual, drawingAttributes);
    }

    /// <summary>Measures the child and grows to include the right and bottom edges of the strokes.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The desired size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        var newSize = base.MeasureOverride(constraint);
        if (Strokes.Count != 0)
        {
            var bounds = StrokesBounds;
            if (!bounds.IsEmpty && bounds.Right > 0 && bounds.Bottom > 0)
            {
                newSize.Width = Math.Max(newSize.Width, bounds.Right);
                newSize.Height = Math.Max(newSize.Height, bounds.Bottom);
            }
        }

        _constraintSize = Child is null ? Size.Empty : constraint;
        return newSize;
    }

    /// <summary>Arranges the child within the constraint that it was measured with, not within the strokes.</summary>
    /// <param name="arrangeSize">The final size.</param>
    /// <returns>The size that was used.</returns>
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        VerifyAccess();
        EnsureRootVisual();
        var availableSize = arrangeSize;
        if (!_constraintSize.IsEmpty)
        {
            availableSize = new(Math.Min(arrangeSize.Width, _constraintSize.Width), Math.Min(arrangeSize.Height, _constraintSize.Height));
        }

        Child?.Arrange(new(availableSize));
        return arrangeSize;
    }

    /// <summary>Gets the layout clip, which applies only when <see cref="UIElement.ClipToBounds"/> is set, so ink can exceed the layout box.</summary>
    /// <param name="layoutSlotSize">The size of the layout slot.</param>
    /// <returns>The clip, or null.</returns>
    protected override Geometry? GetLayoutClip(Size layoutSlotSize) => ClipToBounds ? base.GetLayoutClip(layoutSlotSize) : null;

    /// <summary>Gets the visual child at an index.</summary>
    /// <param name="index">The zero-based index; the root of the stroke visuals follows the child.</param>
    /// <returns>The child.</returns>
    protected override Visual GetVisualChild(int index)
    {
        var childCount = base.VisualChildrenCount;
        if (index < childCount)
        {
            return base.GetVisualChild(index);
        }

        if (_hasAddedRoot && index == childCount)
        {
            return _renderer.RootVisual;
        }

        throw new ArgumentOutOfRangeException(nameof(index), index, "The index is not a visual child.");
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new InkPresenterAutomationPeer(this);

    /// <summary>Follows the new strokes and renders them.</summary>
    /// <param name="d">The presenter.</param>
    /// <param name="e">The change data.</param>
    private static void OnStrokesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var presenter = (InkPresenter)d;
        presenter.SetStrokesChangedHandlers((StrokeCollection)e.NewValue, e.OldValue as StrokeCollection);
        presenter.OnStrokeChanged();
    }

    /// <summary>Follows another collection of strokes and renders it.</summary>
    /// <param name="newStrokes">The new strokes.</param>
    /// <param name="oldStrokes">The strokes that were followed.</param>
    private void SetStrokesChangedHandlers(StrokeCollection newStrokes, StrokeCollection? oldStrokes)
    {
        if (oldStrokes is not null)
        {
            oldStrokes.StrokesChanged -= OnStrokesCollectionChanged;
        }

        newStrokes.StrokesChanged += OnStrokesCollectionChanged;
        _renderer.SetStrokes(newStrokes);
        SetStrokeChangedHandlers(newStrokes, oldStrokes);
    }

    /// <summary>Follows the strokes that were added and stops following those that were removed.</summary>
    /// <param name="addedStrokes">The strokes to follow.</param>
    /// <param name="removedStrokes">The strokes to stop following.</param>
    private void SetStrokeChangedHandlers(StrokeCollection addedStrokes, StrokeCollection? removedStrokes)
    {
        if (removedStrokes is not null)
        {
            for (var i = 0; i < removedStrokes.Count; i++)
            {
                removedStrokes[i].Invalidated -= OnStrokeInvalidated;
            }
        }

        for (var i = 0; i < addedStrokes.Count; i++)
        {
            addedStrokes[i].Invalidated += OnStrokeInvalidated;
        }
    }

    /// <summary>Measures again when strokes are added or removed.</summary>
    /// <param name="sender">The strokes.</param>
    /// <param name="e">The change data.</param>
    private void OnStrokesCollectionChanged(object sender, StrokeCollectionChangedEventArgs e)
    {
        SetStrokeChangedHandlers(e.Added, e.Removed);
        OnStrokeChanged();
    }

    /// <summary>Measures again when a stroke changes, for instance because it is transformed.</summary>
    /// <param name="sender">The stroke.</param>
    /// <param name="e">The event data.</param>
    private void OnStrokeInvalidated(object? sender, EventArgs e) => OnStrokeChanged();

    /// <summary>Registers for the high contrast changes; the base object is complete here, the derived constructor body is not.</summary>
    private void FollowHighContrast()
    {
        var callback = new HighContrastCallback(this);
        InkHighContrastHelper.RegisterHighContrastCallback(callback);
        if (SystemParameters.HighContrast)
        {
            callback.TurnHighContrastOn(SystemColors.WindowTextColor);
        }
    }

    /// <summary>Drops the cached bounds and measures again.</summary>
    private void OnStrokeChanged()
    {
        _cachedBounds = null;
        InvalidateMeasure();
    }

    /// <summary>Makes the root of the stroke visuals a visual child.</summary>
    private void EnsureRootVisual()
    {
        if (_hasAddedRoot)
        {
            return;
        }

        AddVisualChild(_renderer.RootVisual);
        _hasAddedRoot = true;
    }

    /// <summary>Receives the changes of the high contrast setting for a presenter and applies them to its renderer; the presenter is held weakly.</summary>
    private sealed class HighContrastCallback : IInkHighContrastCallback
    {
        /// <summary>The presenter.</summary>
        private readonly WeakReference<InkPresenter> _presenter;

        /// <summary>Initializes a new instance of the <see cref="HighContrastCallback"/> class.</summary>
        /// <param name="presenter">The presenter.</param>
        internal HighContrastCallback(InkPresenter presenter) => _presenter = new(presenter);

        /// <inheritdoc/>
        public bool IsAlive => _presenter.TryGetTarget(out _);

        /// <inheritdoc/>
        public Dispatcher? Dispatcher => _presenter.TryGetTarget(out var presenter) ? presenter.Dispatcher : null;

        /// <inheritdoc/>
        public void TurnHighContrastOn(Color highContrastColor)
        {
            if (!_presenter.TryGetTarget(out var presenter))
            {
                return;
            }

            presenter._renderer.TurnHighContrastOn(highContrastColor);
            presenter.OnStrokeChanged();
        }

        /// <inheritdoc/>
        public void TurnHighContrastOff()
        {
            if (!_presenter.TryGetTarget(out var presenter))
            {
                return;
            }

            presenter._renderer.TurnHighContrastOff();
            presenter.OnStrokeChanged();
        }
    }
}
