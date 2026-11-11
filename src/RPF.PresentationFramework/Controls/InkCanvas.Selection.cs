// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Collections.ObjectModel;
using System.Windows.Ink;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Selection and clipboard behaviour of the <see cref="InkCanvas"/>.</summary>
/// <remarks>
/// Only strokes are copied, into a process-wide buffer rather than the operating system clipboard; selected elements are removed by
/// <see cref="CutSelection"/> but cannot be serialized, and text or XAML clipboard content is not pasted.
/// </remarks>
public partial class InkCanvas
{
    /// <summary>Gets the bounds of the selected strokes and elements.</summary>
    /// <returns>The selection bounds, or <see cref="Rect.Empty"/> when nothing is selected.</returns>
    public Rect GetSelectionBounds()
    {
        var bounds = _selectedStrokes.Count > 0 ? _selectedStrokes.GetBounds() : Rect.Empty;
        foreach (var element in _selectedElements)
        {
            bounds.Union(InkCanvasSelectionGeometry.GetElementBounds(element));
        }

        return bounds;
    }

    /// <summary>Gets the selected elements.</summary>
    /// <returns>A copy of the selected elements.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "Preserves the exact public WPF method signature.")]
    public ReadOnlyCollection<UIElement> GetSelectedElements() => new([.. _selectedElements]);

    /// <summary>Gets the selected strokes.</summary>
    /// <returns>A copy of the selected strokes.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "Preserves the exact public WPF method signature.")]
    public StrokeCollection GetSelectedStrokes() => new(_selectedStrokes);

    /// <summary>Selects strokes and switches to the select mode.</summary>
    /// <param name="selectedStrokes">The strokes to select.</param>
    public void Select(StrokeCollection selectedStrokes) => Select(selectedStrokes, null);

    /// <summary>Selects elements and switches to the select mode.</summary>
    /// <param name="selectedElements">The elements to select.</param>
    public void Select(IEnumerable<UIElement> selectedElements) => Select(null, selectedElements);

    /// <summary>Selects strokes and elements and switches to the select mode.</summary>
    /// <param name="selectedStrokes">The strokes to select.</param>
    /// <param name="selectedElements">The elements to select.</param>
    /// <exception cref="ArgumentException">A stroke is not in <see cref="Strokes"/> or an element is not a child.</exception>
    public void Select(StrokeCollection? selectedStrokes, IEnumerable<UIElement>? selectedElements)
    {
        var strokes = selectedStrokes ?? [];
        var elements = ValidateSelection(strokes, selectedElements);
        if (EditingMode != InkCanvasEditingMode.Select)
        {
            EditingMode = InkCanvasEditingMode.Select;
        }

        ChangeSelection(new(strokes), elements);
    }

    /// <summary>Hit tests the selection and its resize handles.</summary>
    /// <param name="point">The point to test.</param>
    /// <returns>The part of the selection hit.</returns>
    public InkCanvasSelectionHitResult HitTestSelection(Point point) =>
        InkCanvasSelectionGeometry.HitTest(GetSelectionBounds(), point);

    /// <summary>Copies the selected strokes to the clipboard.</summary>
    public void CopySelection()
    {
        if (_selectedStrokes.Count == 0)
        {
            return;
        }

        InkCanvasClipboard.Copy(_selectedStrokes);
    }

    /// <summary>Copies the selected strokes to the clipboard and deletes the selection.</summary>
    public void CutSelection()
    {
        if (_selectedStrokes.Count == 0 && _selectedElements.Count == 0)
        {
            return;
        }

        CopySelection();
        DeleteSelection();
    }

    /// <summary>Pastes the clipboard content at the default location and selects it.</summary>
    public void Paste() => Paste(default);

    /// <summary>Pastes the clipboard content with its top left corner at a point and selects it.</summary>
    /// <param name="point">The location of the pasted content.</param>
    /// <exception cref="ArgumentException">The point is not finite.</exception>
    public void Paste(Point point)
    {
        if (!double.IsFinite(point.X) || !double.IsFinite(point.Y))
        {
            throw new ArgumentException("The point must be finite.", nameof(point));
        }

        var pasted = InkCanvasClipboard.Read();
        if (pasted is null || pasted.Count == 0)
        {
            return;
        }

        var bounds = pasted.GetBounds();
        var translation = Matrix.Identity;
        translation.Translate(point.X - bounds.X, point.Y - bounds.Y);
        pasted.Transform(translation, applyToStylusTip: false);
        Strokes.Add(pasted);
        Select(pasted, null);
    }

    /// <summary>Determines whether strokes can be pasted.</summary>
    /// <returns><see langword="true"/> when the clipboard contains strokes.</returns>
    public bool CanPaste() => InkCanvasClipboard.CanPaste();

    /// <summary>Moves the selection.</summary>
    /// <param name="delta">The offset to move by.</param>
    internal void MoveSelection(Vector delta)
    {
        var oldBounds = GetSelectionBounds();
        if (oldBounds.IsEmpty || !MoveEnabled || delta == default)
        {
            return;
        }

        var newBounds = oldBounds;
        newBounds.Offset(delta);
        var args = new InkCanvasSelectionEditingEventArgs(oldBounds, newBounds);
        OnSelectionMoving(args);
        if (args.Cancel)
        {
            return;
        }

        ApplySelectionBounds(oldBounds, args.NewRectangle, resizeElements: false);
        OnSelectionMoved(EventArgs.Empty);
    }

    /// <summary>Resizes the selection.</summary>
    /// <param name="newBounds">The new selection bounds.</param>
    internal void ResizeSelection(Rect newBounds)
    {
        var oldBounds = GetSelectionBounds();
        if (oldBounds.IsEmpty || !ResizeEnabled || newBounds.IsEmpty || newBounds == oldBounds)
        {
            return;
        }

        var args = new InkCanvasSelectionEditingEventArgs(oldBounds, newBounds);
        OnSelectionResizing(args);
        if (args.Cancel)
        {
            return;
        }

        ApplySelectionBounds(oldBounds, args.NewRectangle, resizeElements: true);
        OnSelectionResized(EventArgs.Empty);
    }

    /// <summary>Clears the selection without raising events.</summary>
    private void ClearSelectionSilently()
    {
        if (_selectedStrokes.Count == 0 && _selectedElements.Count == 0)
        {
            return;
        }

        ApplySelection([], []);
    }

    /// <summary>Validates a requested selection.</summary>
    /// <param name="strokes">The strokes to select.</param>
    /// <param name="elements">The elements to select.</param>
    /// <returns>The distinct elements to select.</returns>
    private List<UIElement> ValidateSelection(StrokeCollection strokes, IEnumerable<UIElement>? elements)
    {
        foreach (var stroke in strokes)
        {
            if (!Strokes.Contains(stroke))
            {
                throw new ArgumentException("A selected stroke is not in the Strokes collection.", nameof(strokes));
            }
        }

        List<UIElement> result = [];
        foreach (var element in elements ?? [])
        {
            if (element is null || !_innerCanvas.InternalChildren.Contains(element))
            {
                throw new ArgumentException("A selected element is not a child of the InkCanvas.", nameof(elements));
            }

            if (!result.Contains(element))
            {
                result.Add(element);
            }
        }

        return result;
    }

    /// <summary>Changes the selection, letting listeners cancel or alter it.</summary>
    /// <param name="strokes">The strokes to select.</param>
    /// <param name="elements">The elements to select.</param>
    private void ChangeSelection(StrokeCollection strokes, List<UIElement> elements)
    {
        if (IsCurrentSelection(strokes, elements))
        {
            return;
        }

        var args = new InkCanvasSelectionChangingEventArgs(strokes, elements);
        OnSelectionChanging(args);
        if (args.Cancel)
        {
            return;
        }

        ApplySelection(args.GetSelectedStrokes(), [.. args.GetSelectedElements()]);
        OnSelectionChanged(EventArgs.Empty);
    }

    /// <summary>Determines whether a selection equals the current one.</summary>
    /// <param name="strokes">The strokes.</param>
    /// <param name="elements">The elements.</param>
    /// <returns><see langword="true"/> when equal.</returns>
    private bool IsCurrentSelection(StrokeCollection strokes, List<UIElement> elements)
    {
        if (strokes.Count != _selectedStrokes.Count || elements.Count != _selectedElements.Count)
        {
            return false;
        }

        foreach (var stroke in strokes)
        {
            if (!_selectedStrokes.Contains(stroke))
            {
                return false;
            }
        }

        foreach (var element in elements)
        {
            if (!_selectedElements.Contains(element))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Stores a selection and redraws the overlay.</summary>
    /// <param name="strokes">The strokes.</param>
    /// <param name="elements">The elements.</param>
    private void ApplySelection(StrokeCollection strokes, List<UIElement> elements)
    {
        _selectedStrokes.Clear();
        _selectedStrokes.Add(strokes);
        _selectedElements.Clear();
        _selectedElements.AddRange(elements);
        RefreshOverlay();
    }

    /// <summary>Deletes the selected strokes and elements.</summary>
    private void DeleteSelection()
    {
        var strokes = new StrokeCollection(_selectedStrokes);
        var elements = _selectedElements.ToArray();
        ApplySelection([], []);
        Strokes.Remove(strokes);
        foreach (var element in elements)
        {
            Children.Remove(element);
        }

        OnSelectionChanged(EventArgs.Empty);
    }

    /// <summary>Maps the selected content from one bounds rectangle to another.</summary>
    /// <param name="oldBounds">The current selection bounds.</param>
    /// <param name="newBounds">The new selection bounds.</param>
    /// <param name="resizeElements">Whether the size of the elements follows the new bounds.</param>
    private void ApplySelectionBounds(Rect oldBounds, Rect newBounds, bool resizeElements)
    {
        var scaleX = oldBounds.Width > 0 ? newBounds.Width / oldBounds.Width : 1;
        var scaleY = oldBounds.Height > 0 ? newBounds.Height / oldBounds.Height : 1;
        var map = Matrix.Identity;
        map.Translate(-oldBounds.X, -oldBounds.Y);
        map.Scale(scaleX, scaleY);
        map.Translate(newBounds.X, newBounds.Y);
        _selectedStrokes.Transform(map, applyToStylusTip: false);
        foreach (var element in _selectedElements)
        {
            var bounds = InkCanvasSelectionGeometry.GetElementBounds(element);
            var topLeft = map.Transform(bounds.TopLeft);
            var bottomRight = map.Transform(bounds.BottomRight);
            SetLeft(element, topLeft.X);
            SetTop(element, topLeft.Y);
            if (resizeElements && element is FrameworkElement frameworkElement)
            {
                frameworkElement.Width = Math.Max(0, bottomRight.X - topLeft.X);
                frameworkElement.Height = Math.Max(0, bottomRight.Y - topLeft.Y);
            }
        }

        RefreshOverlay();
    }

    /// <summary>Redraws the selection frame and the interaction preview.</summary>
    private void RefreshOverlay()
    {
        _overlay.Update(GetSelectionBounds(), GetPreviewBounds(), GetPreviewStroke());
        _innerCanvas.InvalidateArrange();
    }
}
