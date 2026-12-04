// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/KeyboardNavigation.cs.
using System.Windows.Documents;

namespace System.Windows.Input;

/// <summary>Draws the focus visual of an element, or of a content element over the rectangles that its host gives it, in the adorner layer above it.</summary>
internal sealed class FocusVisualAdorner : Adorner
{
    /// <summary>The content element that is adorned, or null when an element is.</summary>
    private readonly ContentElement? _adornedContentElement;

    /// <summary>The style of the focus visual of a content element, which is applied to one control for each rectangle.</summary>
    private readonly Style? _focusVisualStyle;

    /// <summary>The visual child: the control of an element, or the canvas that holds the controls of a content element.</summary>
    private readonly UIElement _adornerChild;

    /// <summary>The canvas of a content element, or null when an element is adorned.</summary>
    private readonly Canvas? _canvas;

    /// <summary>The content host that shows the adorned content element.</summary>
    private IContentHost? _contentHost;

    /// <summary>Whether the rectangles are read again after the next layout pass, because the host showed none while it was laid out.</summary>
    private bool _retryPending;

    /// <summary>Initializes a new instance of the <see cref="FocusVisualAdorner"/> class that adorns an element.</summary>
    /// <param name="adornedElement">The element.</param>
    /// <param name="focusVisualStyle">The style of the focus visual.</param>
    internal FocusVisualAdorner(UIElement adornedElement, Style focusVisualStyle)
        : base(adornedElement)
    {
        _adornerChild = new Control { Style = focusVisualStyle, Focusable = false, IsTabStop = false };
        Initialize();
    }

    /// <summary>Initializes a new instance of the <see cref="FocusVisualAdorner"/> class that adorns a content element.</summary>
    /// <param name="adornedElement">The content element.</param>
    /// <param name="adornedElementParent">The element of the content host, which is the element that the adorner layer places the adorner over.</param>
    /// <param name="contentHostParent">The content host.</param>
    /// <param name="focusVisualStyle">The style of the focus visual.</param>
    internal FocusVisualAdorner(ContentElement adornedElement, UIElement adornedElementParent, IContentHost contentHostParent, Style focusVisualStyle)
        : base(adornedElementParent)
    {
        _adornedContentElement = adornedElement;
        _contentHost = contentHostParent;
        _focusVisualStyle = focusVisualStyle;
        _canvas = new();
        _adornerChild = _canvas;
        Initialize();
    }

    /// <summary>Gets the number of visual children, which is the control or the canvas.</summary>
    protected override int VisualChildrenCount => 1;

    /// <summary>Gets the control or the canvas.</summary>
    /// <param name="index">The visual child index, which is zero.</param>
    /// <returns>The control or the canvas.</returns>
    protected override Visual GetVisualChild(int index) =>
        index == 0 ? _adornerChild : throw new ArgumentOutOfRangeException(nameof(index), index, "The visual child index is out of range.");

    /// <summary>Measures the control to the size of the adorned element; the canvas of a content element needs no room.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The size of the adorned element, or the empty size for a content element.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (_adornedContentElement is not null)
        {
            UpdateRectangles();
            _adornerChild.Measure(constraint);
            return default;
        }

        var desiredSize = AdornedElement.RenderSize;
        _adornerChild.Measure(desiredSize);
        return desiredSize;
    }

    /// <summary>Arranges the child, after the rectangles of a content element were read again from its host.</summary>
    /// <param name="finalSize">The size the layer gives the adorner.</param>
    /// <returns>The size the layer gave.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_adornedContentElement is not null)
        {
            UpdateRectangles();
            _adornerChild.Measure(finalSize);
        }

        _adornerChild.Arrange(new(default, finalSize));
        return finalSize;
    }

    /// <summary>Prepares the adorner so that it takes no input.</summary>
    private void Initialize()
    {
        IsClipEnabled = true;
        IsHitTestVisible = false;
        IsEnabled = false;
        AddVisualChild(_adornerChild);
    }

    /// <summary>Puts one control with the focus visual style over each rectangle of the content element.</summary>
    private void UpdateRectangles()
    {
        var canvas = _canvas!;
        if (GetContentHost() is not { } host || host is not Visual hostVisual || (!ReferenceEquals(AdornedElement, hostVisual) && !AdornedElement.IsAncestorOf(hostVisual)))
        {
            canvas.Children.Clear();
            return;
        }

        var rectangles = host.GetRectangles(_adornedContentElement!);
        QueueRetryWhenEmpty(rectangles.Count);
        GeneralTransform transform = ReferenceEquals(AdornedElement, hostVisual) ? Transform.Identity : hostVisual.TransformToAncestor(AdornedElement);
        if (canvas.Children.Count != rectangles.Count)
        {
            canvas.Children.Clear();
            for (var index = 0; index < rectangles.Count; index++)
            {
                _ = canvas.Children.Add(new Control { Style = _focusVisualStyle, Focusable = false, IsTabStop = false });
            }
        }

        for (var index = 0; index < rectangles.Count; index++)
        {
            var rectangle = transform.TransformBounds(rectangles[index]);
            var control = (Control)canvas.Children[index];
            control.Width = rectangle.Width;
            control.Height = rectangle.Height;
            Canvas.SetLeft(control, rectangle.X);
            Canvas.SetTop(control, rectangle.Y);
        }

        canvas.InvalidateArrange();
    }

    /// <summary>The host gives no rectangles while its own layout is not complete, so the rectangles are read again once after the next layout pass.</summary>
    /// <param name="count">The number of rectangles that were read.</param>
    private void QueueRetryWhenEmpty(int count)
    {
        if (count != 0 || _retryPending)
        {
            return;
        }

        _retryPending = true;
        LayoutUpdated += OnLayoutUpdated;
    }

    /// <summary>Reads the rectangles again once, after the layout pass that left the host without any.</summary>
    /// <param name="sender">The adorner.</param>
    /// <param name="e">The event data.</param>
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        LayoutUpdated -= OnLayoutUpdated;
        UpdateRectangles();
        _retryPending = false;
        InvalidateMeasure();
    }

    /// <summary>Gets the content host, which is found again when the one that was used is gone.</summary>
    /// <returns>The host, or null when the content element has none.</returns>
    private IContentHost? GetContentHost()
    {
        if (_contentHost is not Visual { ParentVisual: not null })
        {
            _contentHost = KeyboardNavigation.FindContentHost(_adornedContentElement!);
        }

        return _contentHost;
    }
}
