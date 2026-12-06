// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows.Controls;

/// <content>Hosts the mask in the template part <c>PART_ContentHost</c>, as the text of a text box is hosted.</content>
public sealed partial class PasswordBox
{
    /// <summary>The name of the template part that hosts the mask.</summary>
    private const string ContentHostTemplatePart = "PART_ContentHost";

    /// <summary>The view that shows the mask inside the content host, or null when the password box draws its own mask.</summary>
    private PasswordBoxView? _view;

    /// <summary>Finds the content host of the template and shows the mask in it.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        AttachContentView(GetTemplateChild(ContentHostTemplatePart) as FrameworkElement);
    }

    /// <summary>Measures the mask of the view.</summary>
    /// <returns>The size of the line the mask is shown in, which is as wide as the area the content host gives it.</returns>
    internal Size MeasureView() => new(0, LineHeight);

    /// <summary>Draws the mask of the view.</summary>
    /// <param name="drawingContext">The drawing context of the view.</param>
    /// <param name="size">The size of the view.</param>
    internal void DrawView(DrawingContext drawingContext, Size size) => DrawMask(drawingContext, new(0, 0, size.Width, size.Height));

    /// <summary>Draws the mask, the selection and the caret.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="area">The area that shows the mask, in the coordinates of the drawing context.</param>
    internal void DrawMask(DrawingContext drawingContext, Rect area)
    {
        var mask = Mask();
        var left = area.X;
        var top = area.Y;
        var width = area.Width;
        var caretX = WidthOf(mask.AsSpan(0, _caret));
        _horizontalOffset = OffsetIsPinned
            ? Math.Clamp(_horizontalOffset, 0, Math.Max(0, WidthOf(mask) - width))
            : Math.Clamp(_horizontalOffset, Math.Max(0, caretX - Math.Max(1, width) + 1), caretX);
        drawingContext.PushClip(area);
        var selected = SelectionLength > 0 && (IsSelectionActive || IsInactiveSelectionHighlightEnabled);
        if (selected)
        {
            var selectionX = WidthOf(mask.AsSpan(0, SelectionStart));
            var selectionWidth = WidthOf(mask.AsSpan(SelectionStart, SelectionLength));
            drawingContext.DrawRectangle(SelectionBackground(), null, new(left + selectionX - _horizontalOffset, top, selectionWidth, LineHeight));
        }

        drawingContext.DrawText(FormatMask(mask, Foreground), new(left - _horizontalOffset, top));
        if (selected && SelectionTextBrush is { } selectionForeground)
        {
            var selectionX = WidthOf(mask.AsSpan(0, SelectionStart));
            drawingContext.DrawText(FormatMask(mask.Substring(SelectionStart, SelectionLength), selectionForeground), new(left + selectionX - _horizontalOffset, top));
        }

        if (IsKeyboardFocused)
        {
            drawingContext.DrawRectangle(CaretBrush ?? Foreground, null, new(left + caretX - _horizontalOffset, top, 1, LineHeight));
        }

        drawingContext.Pop();
    }

    /// <summary>Drops the view when the template changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected override void OnTemplateChanged(ControlTemplate? oldTemplate, ControlTemplate? newTemplate)
    {
        base.OnTemplateChanged(oldTemplate, newTemplate);
        DetachContentView();
    }

    /// <summary>Draws the mask again when something that it shows changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!e.IsValueChange)
        {
            return;
        }

        _view?.InvalidateVisual();
    }

    /// <summary>Draws the mask again, wherever the control shows it.</summary>
    private void InvalidateContent()
    {
        InvalidateVisual();
        _view?.InvalidateVisual();
    }

    /// <summary>Shows the mask in the content host.</summary>
    /// <param name="host">The template part, or null when the template has none.</param>
    private void AttachContentView(FrameworkElement? host)
    {
        DetachContentView();
        if (host is not (ScrollViewer or Decorator))
        {
            return;
        }

        var view = new PasswordBoxView(this);
        if (host is ScrollViewer scrollViewer)
        {
            scrollViewer.Focusable = false;
            scrollViewer.Content = view;
        }
        else
        {
            ((Decorator)host).Child = view;
        }

        _view = view;
        InvalidateContent();
    }

    /// <summary>Returns to drawing the mask in the control itself.</summary>
    private void DetachContentView()
    {
        if (_view is null)
        {
            return;
        }

        _view = null;
        InvalidateMeasure();
        InvalidateVisual();
    }
}
