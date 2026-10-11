// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/Renderer.cs.
using System.Windows.Media;

namespace System.Windows.Ink;

/// <summary>
/// Renders a stroke collection into a visual tree: highlighters at the bottom, grouped by colour in containers that
/// carry the highlighter opacity, then regular ink in stroke order, then the visuals of incremental rendering on top.
/// </summary>
internal sealed class Renderer
{
    /// <summary>The opacity of the container of a highlighter colour.</summary>
    internal const double HighlighterOpacity = 0.5;

    /// <summary>The alpha of the colour that a highlighter stroke is drawn with.</summary>
    private const byte SolidStrokeAlpha = byte.MaxValue;

    /// <summary>The container of the highlighter containers.</summary>
    private readonly ContainerVisual _highlightersRoot = new();

    /// <summary>The container of the incremental rendering visuals of regular ink.</summary>
    private readonly ContainerVisual _incrementalRenderingVisuals = new();

    /// <summary>The container of the visuals of regular ink.</summary>
    private readonly ContainerVisual _regularInkVisuals = new();

    /// <summary>The visual of each stroke.</summary>
    private readonly Dictionary<Stroke, StrokeVisual> _visuals = [];

    /// <summary>The highlighter containers by colour.</summary>
    private readonly Dictionary<Color, HighlighterContainerVisual> _highlighters = [];

    /// <summary>The visuals attached for incremental rendering.</summary>
    private readonly List<Visual> _attachedVisuals = [];

    /// <summary>The strokes that are rendered; created on first use.</summary>
    private StrokeCollection? _strokes;

    /// <summary>Whether the strokes are rendered in the colour of high contrast.</summary>
    private bool _highContrast;

    /// <summary>The colour that strokes are rendered with in high contrast.</summary>
    private Color _highContrastColor = Colors.White;

    /// <summary>Initializes a new instance of the <see cref="Renderer"/> class.</summary>
    internal Renderer()
    {
        RootVisual = new();
        var children = RootVisual.Children;
        _ = children.Add(_highlightersRoot);
        _ = children.Add(_regularInkVisuals);
        _ = children.Add(_incrementalRenderingVisuals);
    }

    /// <summary>Gets the root of the visuals that the renderer builds.</summary>
    internal ContainerVisual RootVisual { get; }

    /// <summary>Gets the strokes that are rendered.</summary>
    internal StrokeCollection Strokes
    {
        get
        {
            if (_strokes is null)
            {
                _strokes = [];
                _strokes.StrokesChanged += OnStrokesChanged;
            }

            return _strokes;
        }
    }

    /// <summary>Gets the opaque colour of the highlighters that a colour belongs to.</summary>
    /// <param name="color">The colour of a highlighter stroke.</param>
    /// <returns>The colour with the alpha that highlighters ignore replaced by the opaque one.</returns>
    internal static Color GetHighlighterColor(Color color)
    {
        color.A = SolidStrokeAlpha;
        return color;
    }

    /// <summary>Replaces the strokes that are rendered and builds the visuals of the new strokes.</summary>
    /// <param name="value">The new strokes.</param>
    internal void SetStrokes(StrokeCollection value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (ReferenceEquals(value, _strokes))
        {
            return;
        }

        DetachStrokes();
        _strokes = value;
        for (var i = 0; i < value.Count; i++)
        {
            var stroke = value[i];
            var visual = new StrokeVisual(stroke, this);
            _visuals.Add(stroke, visual);
            stroke.Invalidated += OnStrokeInvalidated;
            AttachVisual(visual, buildingStrokeCollection: true);
        }

        value.StrokesChanged += OnStrokesChanged;
    }

    /// <summary>Attaches a visual that renders ink incrementally.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="drawingAttributes">The attributes of the ink; highlighter ink goes below regular ink.</param>
    /// <exception cref="InvalidOperationException">The visual is attached already.</exception>
    internal void AttachIncrementalRendering(Visual visual, DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(drawingAttributes);
        if (_attachedVisuals.Contains(visual))
        {
            throw new InvalidOperationException("A visual cannot be attached twice.");
        }

        var parent = drawingAttributes.IsHighlighter ? GetContainerVisual(drawingAttributes) : _incrementalRenderingVisuals;
        _ = parent.Children.Add(visual);
        _attachedVisuals.Add(visual);
    }

    /// <summary>Detaches a visual that was attached for incremental rendering.</summary>
    /// <param name="visual">The visual.</param>
    /// <exception cref="InvalidOperationException">The visual is not attached.</exception>
    internal void DetachIncrementalRendering(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        if (!_attachedVisuals.Remove(visual))
        {
            throw new InvalidOperationException("The visual was not attached for incremental rendering.");
        }

        DetachVisual(visual);
    }

    /// <summary>Determines whether a visual was attached for incremental rendering and not detached since.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>Whether the visual is attached.</returns>
    internal bool ContainsAttachedIncrementalRenderingVisual(Visual? visual) => visual is not null && _attachedVisuals.Contains(visual);

    /// <summary>Determines whether an attached visual is in the container that its drawing attributes select.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="drawingAttributes">The attributes of the ink.</param>
    /// <returns>Whether the visual is attached to the right container.</returns>
    internal bool AttachedVisualIsPositionedCorrectly(Visual? visual, DrawingAttributes? drawingAttributes)
    {
        if (visual is null || drawingAttributes is null || !_attachedVisuals.Contains(visual))
        {
            return false;
        }

        var correctParent = drawingAttributes.IsHighlighter ? GetContainerVisual(drawingAttributes) : _incrementalRenderingVisuals;
        return VisualTreeHelper.GetParent(visual) is ContainerVisual currentParent && ReferenceEquals(correctParent, currentParent);
    }

    /// <summary>Renders every stroke in the colour of high contrast.</summary>
    /// <param name="strokeColor">The colour.</param>
    internal void TurnHighContrastOn(Color strokeColor)
    {
        if (_highContrast && strokeColor == _highContrastColor)
        {
            return;
        }

        _highContrast = true;
        _highContrastColor = strokeColor;
        UpdateStrokeVisuals();
    }

    /// <summary>Renders the strokes in their own colours again.</summary>
    internal void TurnHighContrastOff()
    {
        if (!_highContrast)
        {
            return;
        }

        _highContrast = false;
        UpdateStrokeVisuals();
    }

    /// <summary>Gets a value indicating whether the strokes render in the colour of high contrast.</summary>
    /// <returns>Whether high contrast is on.</returns>
    internal bool IsHighContrast() => _highContrast;

    /// <summary>Gets the colour that strokes render with in high contrast.</summary>
    /// <returns>The colour.</returns>
    internal Color GetHighContrastColor() => _highContrastColor;

    /// <summary>Stops following the current strokes and removes their visuals.</summary>
    private void DetachStrokes()
    {
        if (_strokes is null)
        {
            return;
        }

        _strokes.StrokesChanged -= OnStrokesChanged;
        foreach (var pair in _visuals)
        {
            pair.Key.Invalidated -= OnStrokeInvalidated;
            DetachVisual(pair.Value);
        }

        _visuals.Clear();
    }

    /// <summary>Adds the visuals of added strokes and removes those of removed ones.</summary>
    /// <param name="sender">The strokes.</param>
    /// <param name="eventArgs">The change.</param>
    private void OnStrokesChanged(object sender, StrokeCollectionChangedEventArgs eventArgs)
    {
        var added = eventArgs.Added;
        for (var i = 0; i < added.Count; i++)
        {
            var stroke = added[i];
            if (_visuals.ContainsKey(stroke))
            {
                throw new ArgumentException("The stroke was added twice.", nameof(eventArgs));
            }

            var visual = new StrokeVisual(stroke, this);
            _visuals.Add(stroke, visual);
            stroke.Invalidated += OnStrokeInvalidated;
            AttachVisual(visual, buildingStrokeCollection: false);
        }

        var removed = eventArgs.Removed;
        for (var i = 0; i < removed.Count; i++)
        {
            var stroke = removed[i];
            if (!_visuals.Remove(stroke, out var visual))
            {
                throw new ArgumentException("The stroke is not known to the renderer.", nameof(eventArgs));
            }

            DetachVisual(visual);
            stroke.Invalidated -= OnStrokeInvalidated;
        }
    }

    /// <summary>Redraws the visual of a stroke that changed, and moves it when it became a highlighter or changed the highlighter colour.</summary>
    /// <param name="sender">The stroke.</param>
    /// <param name="eventArgs">The event data.</param>
    private void OnStrokeInvalidated(object? sender, EventArgs eventArgs)
    {
        var stroke = (Stroke)sender!;
        if (!_visuals.TryGetValue(stroke, out var visual))
        {
            throw new ArgumentException("The stroke is not known to the renderer.", nameof(sender));
        }

        var attributes = stroke.DrawingAttributes;
        if (visual.CachedIsHighlighter != attributes.IsHighlighter
            || (attributes.IsHighlighter && GetHighlighterColor(visual.CachedColor) != GetHighlighterColor(attributes.Color)))
        {
            DetachVisual(visual);
            AttachVisual(visual, buildingStrokeCollection: false);
            visual.CachedIsHighlighter = attributes.IsHighlighter;
            visual.CachedColor = attributes.Color;
        }

        visual.Update();
    }

    /// <summary>Redraws every stroke visual.</summary>
    private void UpdateStrokeVisuals()
    {
        foreach (var pair in _visuals)
        {
            pair.Value.Update();
        }
    }

    /// <summary>Puts the visual of a stroke where its drawing attributes and its place in the collection require.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="buildingStrokeCollection">Whether the visuals of a collection are being created in order.</param>
    private void AttachVisual(StrokeVisual visual, bool buildingStrokeCollection)
    {
        if (visual.Stroke.DrawingAttributes.IsHighlighter)
        {
            AttachHighlighterVisual(visual);
            return;
        }

        var strokes = _strokes!;
        var own = buildingStrokeCollection ? FindIndexWhileBuilding(strokes, visual.Stroke) : strokes.IndexOf(visual.Stroke);
        for (var index = own - 1; index >= 0; index--)
        {
            var stroke = strokes[index];
            if (stroke.DrawingAttributes.IsHighlighter
                || !_visuals.TryGetValue(stroke, out var precedingVisual)
                || VisualTreeHelper.GetParent(precedingVisual) is not ContainerVisual parent)
            {
                continue;
            }

            parent.Children.Insert(parent.Children.IndexOf(precedingVisual) + 1, visual);
            return;
        }

        GetContainerVisual(visual.Stroke.DrawingAttributes).Children.Insert(0, visual);
    }

    /// <summary>Finds the index of a stroke whose visual is created while the visuals of a collection are created in order.</summary>
    /// <param name="strokes">The collection.</param>
    /// <param name="stroke">The stroke.</param>
    /// <returns>The index of the stroke, or minus one.</returns>
    private int FindIndexWhileBuilding(StrokeCollection strokes, Stroke stroke)
    {
        var index = Math.Min(_visuals.Count, strokes.Count) - 1;
        while (index >= 0)
        {
            if (ReferenceEquals(strokes[index], stroke))
            {
                break;
            }

            index--;
        }

        return index;
    }

    /// <summary>Adds a highlighter visual to the container of its colour, below the visuals that are not strokes.</summary>
    /// <param name="visual">The visual.</param>
    private void AttachHighlighterVisual(StrokeVisual visual)
    {
        var parent = GetContainerVisual(visual.Stroke.DrawingAttributes);
        var index = 0;
        for (var j = parent.Children.Count - 1; j >= 0; j--)
        {
            if (parent.Children[j] is StrokeVisual)
            {
                index = j + 1;
                break;
            }
        }

        parent.Children.Insert(index, visual);
    }

    /// <summary>Removes a visual from its parent, and the parent too when it is a highlighter container that became empty.</summary>
    /// <param name="visual">The visual.</param>
    private void DetachVisual(Visual visual)
    {
        if (VisualTreeHelper.GetParent(visual) is not ContainerVisual parent)
        {
            return;
        }

        parent.Children.Remove(visual);
        if (parent is HighlighterContainerVisual highlighter && highlighter.Children.Count == 0 && _highlighters.ContainsKey(highlighter.Color))
        {
            DetachVisual(highlighter);
            _ = _highlighters.Remove(highlighter.Color);
        }
    }

    /// <summary>Gets the container that ink with the drawing attributes belongs to, creating the highlighter container of a colour on first use.</summary>
    /// <param name="drawingAttributes">The drawing attributes.</param>
    /// <returns>The container.</returns>
    private ContainerVisual GetContainerVisual(DrawingAttributes drawingAttributes)
    {
        if (!drawingAttributes.IsHighlighter)
        {
            return _regularInkVisuals;
        }

        var color = GetHighlighterColor(drawingAttributes.Color);
        if (!_highlighters.TryGetValue(color, out var container))
        {
            container = new(color) { Opacity = HighlighterOpacity };
            _ = _highlightersRoot.Children.Add(container);
            _highlighters.Add(color, container);
        }
        else if (VisualTreeHelper.GetParent(container) is null)
        {
            _ = _highlightersRoot.Children.Add(container);
        }

        return container;
    }

    /// <summary>The visual of one stroke.</summary>
    private sealed class StrokeVisual : DrawingVisual
    {
        /// <summary>The renderer that owns the visual.</summary>
        private readonly Renderer _renderer;

        /// <summary>Initializes a new instance of the <see cref="StrokeVisual"/> class and draws the stroke.</summary>
        /// <param name="stroke">The stroke.</param>
        /// <param name="renderer">The renderer.</param>
        internal StrokeVisual(Stroke stroke, Renderer renderer)
        {
            Stroke = stroke;
            _renderer = renderer;
            CachedColor = stroke.DrawingAttributes.Color;
            CachedIsHighlighter = stroke.DrawingAttributes.IsHighlighter;
            Update();
        }

        /// <summary>Gets the stroke.</summary>
        internal Stroke Stroke { get; }

        /// <summary>Gets or sets a value indicating whether the stroke was a highlighter when the visual was last placed.</summary>
        internal bool CachedIsHighlighter { get; set; }

        /// <summary>Gets or sets the colour of the stroke when the visual was last placed.</summary>
        internal Color CachedColor { get; set; }

        /// <summary>Draws the stroke again.</summary>
        internal void Update()
        {
            using var drawingContext = RenderOpen();
            var attributes = Stroke.DrawingAttributes;
            var highContrast = _renderer.IsHighContrast();
            if (highContrast && attributes.IsHighlighter)
            {
                return;
            }

            DrawingAttributes drawWith;
            if (highContrast)
            {
                drawWith = attributes.Clone();
                drawWith.Color = _renderer.GetHighContrastColor();
            }
            else if (attributes.IsHighlighter)
            {
                drawWith = attributes.Clone();
                drawWith.Color = GetHighlighterColor(attributes.Color);
            }
            else
            {
                drawWith = attributes;
            }

            Stroke.DrawInternal(drawingContext, drawWith, Stroke.IsSelected);
        }

        /// <summary>Lets the ink pass hit tests through.</summary>
        /// <param name="hitTestParameters">The parameters.</param>
        /// <returns>Null.</returns>
#nullable disable annotations
        protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters) => null;
#nullable restore annotations
    }

    /// <summary>The container of the highlighter strokes of one colour.</summary>
    private sealed class HighlighterContainerVisual : ContainerVisual
    {
        /// <summary>Initializes a new instance of the <see cref="HighlighterContainerVisual"/> class.</summary>
        /// <param name="color">The colour of the highlighters.</param>
        internal HighlighterContainerVisual(Color color) => Color = color;

        /// <summary>Gets the colour of the highlighters.</summary>
        internal Color Color { get; }
    }
}
