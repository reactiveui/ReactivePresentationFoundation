// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Ink/InkCanvasSelection.cs.
using System.Windows.Documents;
using System.Windows.Ink;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>The selection adorner, the feedback adorner and the previews of an interaction of the <see cref="InkCanvas"/>.</summary>
public partial class InkCanvas
{
    /// <summary>Whether the layout of the inner canvas is being brought up to date to read the bounds of the selected elements.</summary>
    private bool _ensuringLayout;

    /// <summary>The handler of the layout updates of the inner canvas, which follows the bounds of the selected elements.</summary>
    private EventHandler? _layoutUpdatedHandler;

    /// <summary>Takes an element that left the canvas out of the selection.</summary>
    /// <param name="removedElement">The element.</param>
    internal void RemoveSelectedElement(UIElement removedElement)
    {
        if (_selectedElements.Count == 0 || !_selectedElements.Remove(removedElement))
        {
            return;
        }

        UpdateSelectionAdorner();
        UpdateLayoutUpdatedHandler();
    }

    /// <summary>Hands the bounds of the selection to the selection adorner.</summary>
    private void UpdateSelectionAdorner()
    {
        if (ActiveEditingMode == InkCanvasEditingMode.None)
        {
            return;
        }

        List<Rect> elementsBounds = [];
        foreach (var element in _selectedElements)
        {
            elementsBounds.Add(InkCanvasSelectionGeometry.GetElementBounds(element));
        }

        SelectionAdorner.UpdateSelectionWireFrame(_selectedStrokes.Count > 0 ? _selectedStrokes.GetBounds() : Rect.Empty, elementsBounds);
    }

    /// <summary>Shows the selection adorner unless the active editing mode is none.</summary>
    private void UpdateSelectionAdornerVisibility()
    {
        if (_selectionAdorner is null)
        {
            return;
        }

        _selectionAdorner.Visibility = ActiveEditingMode == InkCanvasEditingMode.None ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Puts the feedback adorner in the adorner layer while the selection is moved or resized, and follows the pointer with it.</summary>
    private void UpdateFeedbackAdorner()
    {
        var feedback = _session is { Kind: InkCanvasPointerKind.Move or InkCanvasPointerKind.Resize } ? GetPreviewBounds() : Rect.Empty;
        if (feedback.IsEmpty && _feedbackAdorner is null)
        {
            return;
        }

        _ = ApplyTemplate();
        var layer = AdornerLayer.GetAdornerLayer(_innerCanvas);
        var adorner = FeedbackAdorner;
        var attached = ReferenceEquals(VisualTreeHelper.GetParent(adorner), layer);
        if (feedback.IsEmpty)
        {
            adorner.UpdateBounds(Rect.Empty);
            if (attached)
            {
                layer?.Remove(adorner);
            }

            return;
        }

        if (!attached)
        {
            layer?.Add(adorner);
        }

        adorner.UpdateBounds(feedback);
    }

    /// <summary>Draws the preview of the stroke that the mouse collects and the dots of the lasso, and attaches the preview to the presenter while there is one.</summary>
    private void UpdatePreviewVisual()
    {
        var session = _session;
        var stroke = session is { Kind: InkCanvasPointerKind.Ink, FromStylus: false, StylusPoints: { } points }
            ? new Stroke(points.Clone(), session.StrokeAttributes ?? DefaultDrawingAttributes)
            : null;
        var lasso = session?.Lasso;
        var attached = _inkPresenter.ContainsAttachedVisual(_previewVisual);
        if (stroke is null && lasso is null)
        {
            if (attached)
            {
                _inkPresenter.DetachVisuals(_previewVisual);
            }

            return;
        }

        using (var context = _previewVisual.RenderOpen())
        {
            stroke?.Draw(context);
            lasso?.Draw(context);
        }

        if (attached)
        {
            return;
        }

        _inkPresenter.AttachVisuals(_previewVisual, DefaultDrawingAttributes);
    }

    /// <summary>Follows the layout of the inner canvas while elements are selected, because their bounds change with it.</summary>
    private void UpdateLayoutUpdatedHandler()
    {
        if (_selectedElements.Count > 0)
        {
            if (_layoutUpdatedHandler is null)
            {
                _layoutUpdatedHandler = OnInnerCanvasLayoutUpdated;
                _innerCanvas.LayoutUpdated += _layoutUpdatedHandler;
            }

            return;
        }

        if (_layoutUpdatedHandler is null)
        {
            return;
        }

        _innerCanvas.LayoutUpdated -= _layoutUpdatedHandler;
        _layoutUpdatedHandler = null;
    }

    /// <summary>Updates the selection adorner when the layout of the selected elements changed.</summary>
    /// <param name="sender">The inner canvas.</param>
    /// <param name="e">The event data.</param>
    private void OnInnerCanvasLayoutUpdated(object? sender, EventArgs e) => UpdateSelectionAdorner();
}
