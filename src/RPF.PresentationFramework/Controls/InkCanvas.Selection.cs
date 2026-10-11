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
/// A copy writes the strokes in ink serialized format and the selection, with a copy of every selected element, as XAML that holds an ink canvas.
/// Ink, text and XAML are pasted in the order of <see cref="PreferredPasteFormats"/>.
/// </remarks>
public partial class InkCanvas
{
    /// <summary>Gets the bounds of the selected strokes and elements.</summary>
    /// <returns>The selection bounds, or <see cref="Rect.Empty"/> when nothing is selected.</returns>
    public Rect GetSelectionBounds()
    {
        VerifyAccess();
        EnsureElementsLayout();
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
    public ReadOnlyCollection<UIElement> GetSelectedElements()
    {
        VerifyAccess();
        return new([.. _selectedElements]);
    }

    /// <summary>Gets the selected strokes.</summary>
    /// <returns>A copy of the selected strokes.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "Preserves the exact public WPF method signature.")]
    public StrokeCollection GetSelectedStrokes()
    {
        VerifyAccess();
        return new(_selectedStrokes);
    }

    /// <summary>Selects strokes and switches to the select mode.</summary>
    /// <param name="selectedStrokes">The strokes to select.</param>
    public void Select(StrokeCollection selectedStrokes) => Select(selectedStrokes, null);

    /// <summary>Selects elements and switches to the select mode.</summary>
    /// <param name="selectedElements">The elements to select.</param>
    public void Select(IEnumerable<UIElement> selectedElements) => Select(null, selectedElements);

    /// <summary>Selects strokes and elements and switches to the select mode.</summary>
    /// <param name="selectedStrokes">The strokes to select.</param>
    /// <param name="selectedElements">The elements to select.</param>
    public void Select(StrokeCollection? selectedStrokes, IEnumerable<UIElement>? selectedElements)
    {
        VerifyAccess();
        if (!EnsureSelectMode())
        {
            return;
        }

        ChangeSelection(ValidateSelectedStrokes(selectedStrokes), ValidateSelectedElements(selectedElements));
    }

    /// <summary>Hit tests the selection and its resize handles.</summary>
    /// <param name="point">The point to test.</param>
    /// <returns>The part of the selection hit.</returns>
    public InkCanvasSelectionHitResult HitTestSelection(Point point)
    {
        VerifyAccess();
        _ = ApplyTemplate();
        if (_session is { Kind: InkCanvasPointerKind.Move })
        {
            return InkCanvasSelectionHitResult.Selection;
        }

        if (_session is { Kind: InkCanvasPointerKind.Resize } resizing)
        {
            return resizing.Handle;
        }

        if (_selectedStrokes.Count == 0 && _selectedElements.Count == 0)
        {
            return InkCanvasSelectionHitResult.None;
        }

        var hitResult = SelectionAdorner.SelectionHandleHitTest(point);
        var insideSingleElement = hitResult == InkCanvasSelectionHitResult.Selection && _selectedElements.Count == 1 && _selectedStrokes.Count == 0
            && InkCanvasSelectionGeometry.GetElementBounds(_selectedElements[0]).Contains(point);
        return insideSingleElement ? InkCanvasSelectionHitResult.None : hitResult;
    }

    /// <summary>Copies the selected strokes in ink serialized format, and the selection as XAML, to the clipboard.</summary>
    public void CopySelection()
    {
        VerifyAccess();
        _ = CopyToClipboard();
    }

    /// <summary>Copies the selection to the clipboard and deletes what was copied.</summary>
    public void CutSelection()
    {
        VerifyAccess();
        var copied = CopyToClipboard();
        if (copied == InkCanvasClipboardDataFormats.None)
        {
            return;
        }

        DeleteSelection(
            (copied & (InkCanvasClipboardDataFormats.InkSerialized | InkCanvasClipboardDataFormats.Xaml)) != 0,
            (copied & InkCanvasClipboardDataFormats.Xaml) != 0);
    }

    /// <summary>Pastes the clipboard content at the default location, selecting it in select mode.</summary>
    public void Paste() => Paste(default);

    /// <summary>Pastes the clipboard content with its top left corner at a point, selecting it in select mode.</summary>
    /// <param name="point">The location of the pasted content.</param>
    /// <exception cref="ArgumentException">The point is not finite.</exception>
    public void Paste(Point point)
    {
        VerifyAccess();
        if (!double.IsFinite(point.X) || !double.IsFinite(point.Y))
        {
            throw new ArgumentException("The point must be finite.", nameof(point));
        }

        if (_session is not null || InkCanvasClipboard.GetDataObject() is not { } data)
        {
            return;
        }

        PasteFromDataObject(data, point);
    }

    /// <summary>Determines whether the clipboard holds a preferred paste format.</summary>
    /// <returns><see langword="true"/> when content can be pasted.</returns>
    public bool CanPaste()
    {
        VerifyAccess();
        return _session is null && InkCanvasClipboard.GetDataObject() is { } data && _clipboard.CheckDataFormats(data);
    }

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

        ApplySelectionBounds(oldBounds, args.NewRectangle);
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

        ApplySelectionBounds(oldBounds, args.NewRectangle);
        OnSelectionResized(EventArgs.Empty);
    }

    /// <summary>Brings the layout of the selected elements up to date, because their bounds are read from it.</summary>
    private void EnsureElementsLayout()
    {
        if (_selectedElements.Count == 0 || _ensuringLayout || (_innerCanvas.IsMeasureValid && _innerCanvas.IsArrangeValid))
        {
            return;
        }

        _ensuringLayout = true;
        try
        {
            _innerCanvas.UpdateLayout();
        }
        finally
        {
            _ensuringLayout = false;
        }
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

    /// <summary>Clears the selected strokes, keeping the selected elements, without raising events.</summary>
    private void ClearSelectedStrokesSilently()
    {
        if (_selectedStrokes.Count == 0)
        {
            return;
        }

        ApplySelection([], [.. _selectedElements]);
    }

    /// <summary>Switches to the select mode when needed and reports whether it is active.</summary>
    /// <returns>True when the select mode is active.</returns>
    private bool EnsureSelectMode()
    {
        if (ActiveEditingMode != InkCanvasEditingMode.Select)
        {
            if (_editingCoordinator.IsStylusInverted)
            {
                EditingModeInverted = InkCanvasEditingMode.Select;
            }
            else
            {
                EditingMode = InkCanvasEditingMode.Select;
            }
        }

        return ActiveEditingMode == InkCanvasEditingMode.Select;
    }

    /// <summary>Keeps the requested strokes that are part of <see cref="Strokes"/>.</summary>
    /// <param name="strokes">The requested strokes, or null.</param>
    /// <returns>The valid strokes.</returns>
    private StrokeCollection ValidateSelectedStrokes(StrokeCollection? strokes)
    {
        StrokeCollection valid = [];
        if (strokes is null)
        {
            return valid;
        }

        foreach (var stroke in strokes)
        {
            if (Strokes.Contains(stroke))
            {
                valid.Add(stroke);
            }
        }

        return valid;
    }

    /// <summary>Keeps the distinct requested elements that are descendants of the canvas.</summary>
    /// <param name="elements">The requested elements, or null.</param>
    /// <returns>The valid elements.</returns>
    private List<UIElement> ValidateSelectedElements(IEnumerable<UIElement>? elements)
    {
        List<UIElement> valid = [];
        if (elements is null)
        {
            return valid;
        }

        foreach (var element in elements)
        {
            if (element is not null && !valid.Contains(element) && !ReferenceEquals(element, this) && IsAncestorOf(element))
            {
                valid.Add(element);
            }
        }

        return valid;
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

        var validStrokes = ValidateSelectedStrokes(args.GetSelectedStrokes());
        var validElements = ValidateSelectedElements(args.GetSelectedElements());
        if (IsCurrentSelection(validStrokes, validElements))
        {
            return;
        }

        ApplySelection(validStrokes, validElements);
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
        foreach (var stroke in _selectedStrokes)
        {
            stroke.IsSelected = false;
        }

        _selectedStrokes.Clear();
        _selectedStrokes.Add(strokes);
        _selectedElements.Clear();
        _selectedElements.AddRange(elements);
        if (ActiveEditingMode == InkCanvasEditingMode.Select)
        {
            foreach (var stroke in _selectedStrokes)
            {
                stroke.IsSelected = true;
            }
        }

        RefreshOverlay();
    }

    /// <summary>Deletes the selected strokes and elements.</summary>
    private void DeleteSelection() => DeleteSelection(true, true);

    /// <summary>Deletes the selected strokes, the selected elements, or both.</summary>
    /// <param name="removeStrokes">Whether the selected strokes are removed.</param>
    /// <param name="removeElements">Whether the selected elements are removed.</param>
    private void DeleteSelection(bool removeStrokes, bool removeElements)
    {
        var strokes = new StrokeCollection(_selectedStrokes);
        var elements = _selectedElements.ToArray();
        var changed = (removeStrokes && strokes.Count > 0) || (removeElements && elements.Length > 0);
        ApplySelection(removeStrokes ? [] : strokes, removeElements ? [] : [.. elements]);
        if (removeStrokes)
        {
            Strokes.Remove(strokes);
        }

        foreach (var element in removeElements ? elements : [])
        {
            Children.Remove(element);
        }

        if (!changed)
        {
            return;
        }

        OnSelectionChanged(EventArgs.Empty);
    }

    /// <summary>Copies the selected strokes, in the order of the strokes and moved to the origin, to the clipboard.</summary>
    /// <returns>The formats that were copied.</returns>
    private InkCanvasClipboardDataFormats CopyToClipboard()
    {
        if (_session is not null || (_selectedStrokes.Count == 0 && _selectedElements.Count == 0))
        {
            return InkCanvasClipboardDataFormats.None;
        }

        var bounds = GetSelectionBounds();
        StrokeCollection ordered = [];
        foreach (var stroke in Strokes)
        {
            if (_selectedStrokes.Contains(stroke))
            {
                ordered.Add(stroke);
            }
        }

        var copy = ordered.Clone();
        var transform = Matrix.Identity;
        transform.OffsetX = -bounds.Left;
        transform.OffsetY = -bounds.Top;
        copy.Transform(transform, applyToStylusTip: false);
        DataObject data = new();
        var formats = InkCanvasClipboard.CopyStrokes(data, copy);
        formats |= InkCanvasClipboard.CopyXaml(data, [.. _selectedElements], transform, bounds.Size);
        if (formats != InkCanvasClipboardDataFormats.None)
        {
            InkCanvasClipboard.SetDataObject(data);
        }

        return formats;
    }

    /// <summary>Adds the pasted content with the top left corner of its bounds at a point, selecting it only in select mode.</summary>
    /// <param name="data">The clipboard content.</param>
    /// <param name="point">The location of the pasted content.</param>
    private void PasteFromDataObject(IDataObject data, Point point)
    {
        ClearSelectionSilently();
        if (!_clipboard.PasteData(data, out var strokes, out var elements) || (strokes.Count == 0 && elements.Count == 0))
        {
            return;
        }

        foreach (var element in elements)
        {
            _ = Children.Add(element);
        }

        Strokes.Add(strokes);
        var selecting = EditingMode == InkCanvasEditingMode.Select;
        ApplySelection(new(strokes), elements);
        var bounds = GetSelectionBounds();
        if (!bounds.IsEmpty)
        {
            ApplySelectionBounds(bounds, Rect.Offset(bounds, point.X - bounds.Left, point.Y - bounds.Top));
        }

        if (selecting)
        {
            OnSelectionChanged(EventArgs.Empty);
            return;
        }

        ClearSelectionSilently();
    }

    /// <summary>Maps the selected content from one bounds rectangle to another.</summary>
    /// <param name="oldBounds">The current selection bounds.</param>
    /// <param name="newBounds">The new selection bounds.</param>
    private void ApplySelectionBounds(Rect oldBounds, Rect newBounds)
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
            InkCanvasSelectionGeometry.UpdateElementBounds(element, element, map);
        }

        RefreshOverlay();
    }

    /// <summary>Redraws the selection adorner, the feedback adorner and the preview of the interaction.</summary>
    private void RefreshOverlay()
    {
        UpdateSelectionAdorner();
        UpdateFeedbackAdorner();
        UpdatePreviewVisual();
        UpdateLayoutUpdatedHandler();
        _innerCanvas.InvalidateArrange();
    }
}
