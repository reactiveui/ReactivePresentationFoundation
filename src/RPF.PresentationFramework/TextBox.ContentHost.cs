// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows.Controls;

#nullable disable annotations

/// <content>Hosts the text in the template part <c>PART_ContentHost</c> when the template has one.</content>
public partial class TextBox
{
    /// <summary>The name of the template part that hosts the text.</summary>
    private const string ContentHostTemplatePart = "PART_ContentHost";

    /// <summary>The width of the caret, which the view makes room for after the last character.</summary>
    private const double CaretWidth = 1;

    /// <summary>The element of the template that holds the view, or null when the text box draws its own text.</summary>
    private FrameworkElement _contentHost;

    /// <summary>The view that shows the text inside the content host, or null when the text box draws its own text.</summary>
    private TextBoxView _view;

    /// <inheritdoc/>
    internal override ScrollViewer ScrollHostCore => _view is null ? null : _contentHost as ScrollViewer;

    /// <inheritdoc/>
    internal override double HorizontalOffsetCore => _view is null ? base.HorizontalOffsetCore : ScrollHostCore?.HorizontalOffset ?? 0;

    /// <inheritdoc/>
    internal override double VerticalOffsetCore => _view is null ? base.VerticalOffsetCore : ScrollHostCore?.VerticalOffset ?? 0;

    /// <summary>Gets the size of the area the text is shown in while the template hosts the text.</summary>
    private Size ContentViewport => _contentHost is ScrollViewer host ? new(host.ViewportWidth, host.ViewportHeight) : _view.RenderSize;

    /// <summary>Gets the width the lines are aligned in.</summary>
    private double AlignmentWidth => _view is null ? ViewportSize.Width : _view.RenderSize.Width;

    /// <summary>Gets the position of the first line in the coordinates of <see cref="ToTextSpace"/>.</summary>
    private Point TextOrigin => _view is null ? new(BorderThickness.Left + Padding.Left - HorizontalOffset, BorderThickness.Top + Padding.Top - VerticalOffset) : default;

    /// <summary>Finds the content host of the template and shows the text in it.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        AttachContentView(GetTemplateChild(ContentHostTemplatePart) as FrameworkElement);
    }

    /// <summary>Measures the text of the view.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The size of the text.</returns>
    internal Size MeasureView(Size availableSize)
    {
        RefreshTextStyle();
        _lineLayout.Update(EditingText, TextWrapping, double.IsFinite(availableSize.Width) ? availableSize.Width : double.PositiveInfinity, TextStyle);
        return new(_lineLayout.GetMaxWidth() + CaretWidth, Math.Max(1, _lineLayout.Lines.Count) * LineHeight);
    }

    /// <summary>Draws the text of the view.</summary>
    /// <param name="drawingContext">The drawing context of the view.</param>
    /// <param name="size">The size of the view.</param>
    internal void DrawView(DrawingContext drawingContext, Size size) => DrawText(drawingContext, new(0, 0, size.Width, size.Height), default, size.Width);

    /// <summary>Drops the view when the template changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        base.OnTemplateChanged(oldTemplate, newTemplate);
        DetachContentView();
    }

    /// <summary>Converts a point of the control to the coordinates the lines are laid out in.</summary>
    /// <param name="point">The point relative to the control.</param>
    /// <returns>The point relative to the text.</returns>
    private Point ToTextSpace(Point point) => _view is null ? point : TranslatePoint(point, _view);

    /// <summary>Converts a point of the coordinates the lines are laid out in to a point of the control.</summary>
    /// <param name="point">The point relative to the text.</param>
    /// <returns>The point relative to the control.</returns>
    private Point FromTextSpace(Point point) => _view is null ? point : _view.TranslatePoint(point, this);

    /// <summary>Draws the selection, the text lines and the caret.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="clip">The area that shows text.</param>
    /// <param name="origin">The position of the first line, in the coordinates of the drawing context.</param>
    /// <param name="layoutWidth">The width the lines are laid out in.</param>
    private void DrawText(DrawingContext drawingContext, Rect clip, Point origin, double layoutWidth)
    {
        drawingContext.PushClip(clip);
        RefreshTextStyle();
        _lineLayout.Update(EditingText, TextWrapping, layoutWidth, TextStyle);
        TextStyle.BeginDrawing();
        var lineHeight = LineHeight;
        var (firstLine, endLine) = GetVisibleLines(clip, origin.Y, lineHeight);
        for (var lineIndex = firstLine; lineIndex < endLine; lineIndex++)
        {
            var visualLine = _lineLayout.Lines[lineIndex];
            var line = EditingText.AsSpan(visualLine.Start, visualLine.Length);
            var start = Math.Clamp(SelectionStart - visualLine.Start, 0, line.Length);
            var end = IsSelectionVisible ? Math.Clamp(SelectionStart + SelectionLength - visualLine.Start, 0, line.Length) : start;
            var y = origin.Y + (lineIndex * lineHeight);
            if (TryDrawPlacedLine(drawingContext, visualLine, lineIndex, origin.X, y))
            {
                continue;
            }

            var x = origin.X + AlignmentOffset(_lineLayout.GetLineWidth(lineIndex));
            if (end > start)
            {
                drawingContext.PushOpacity(SelectionOpacity);
                drawingContext.DrawRectangle(SelectionBrush, null, new(x + WidthOf(line[..start]), y, WidthOf(line[start..end]), lineHeight));
                drawingContext.Pop();
            }

            DrawLineText(drawingContext, line, start, end, x, y);
            DrawImeUnderline(drawingContext, visualLine, line, x, y);
            DrawSpellingErrors(drawingContext, visualLine, line, x, y);
            DrawDropCaret(drawingContext, visualLine, line, x, y);
            if (IsCaretVisible && IsCaretOnLine(lineIndex))
            {
                drawingContext.DrawRectangle(CaretBrush ?? Foreground, null, new(x + WidthOf(line[..(_caret - visualLine.Start)]), y, CaretWidth, lineHeight));
            }
        }

        drawingContext.Pop();
    }

    /// <summary>Finds the lines that intersect the area the text is shown in, so that lines outside it are neither shaped nor recorded.</summary>
    /// <param name="clip">The area that shows text, in the coordinates of the drawing context.</param>
    /// <param name="originY">The top of the first line, in the coordinates of the drawing context.</param>
    /// <param name="lineHeight">The height of a line.</param>
    /// <returns>The index of the first line to draw and the index after the last one.</returns>
    private (int First, int End) GetVisibleLines(Rect clip, double originY, double lineHeight)
    {
        var (top, bottom) = (clip.Top, clip.Bottom);
        if (_contentHost is ScrollViewer host)
        {
            // A scroll viewer without a scrolling component reports no viewport, so its own height bounds what is shown.
            var viewport = host.ViewportHeight > 0 ? host.ViewportHeight : host.RenderSize.Height;
            if (viewport > 0)
            {
                (top, bottom) = (host.VerticalOffset, host.VerticalOffset + viewport);
            }
        }

        var count = _lineLayout.Lines.Count;
        var first = Math.Clamp((int)Math.Floor((top - originY) / lineHeight), 0, count);
        var end = Math.Clamp((int)Math.Ceiling((bottom - originY) / lineHeight), first, count);
        return (first, end);
    }

    /// <summary>Redraws the text, wherever the control shows it.</summary>
    private void InvalidateContent()
    {
        InvalidateVisual();
        _view?.InvalidateVisual();
    }

    /// <summary>Passes a change of a property on to the view.</summary>
    /// <param name="property">The property that changed.</param>
    private void NotifyContentView(DependencyProperty property)
    {
        if (_view is null)
        {
            return;
        }

        if (property == HorizontalScrollBarVisibilityProperty || property == VerticalScrollBarVisibilityProperty)
        {
            SynchronizeScrollHost();
        }

        if (property == TextProperty || property == TextWrappingProperty || IsTextStyleProperty(property))
        {
            InvalidateContentMeasure();
        }

        _view.InvalidateVisual();
    }

    /// <summary>Measures the view and everything between it and the text box again, since a scroll viewer does not pass on the change of the size of its content.</summary>
    private void InvalidateContentMeasure()
    {
        _view.InvalidateMeasure();
        for (var visual = _view.ParentVisual; visual is not null && !ReferenceEquals(visual, this); visual = visual.ParentVisual)
        {
            if (visual is UIElement element)
            {
                element.InvalidateMeasure();
            }
        }

        InvalidateMeasure();
    }

    /// <summary>Shows the text in the content host.</summary>
    /// <param name="host">The template part, or null when the template has none.</param>
    private void AttachContentView(FrameworkElement host)
    {
        DetachContentView();
        if (host is not (ScrollViewer or Decorator))
        {
            return;
        }

        var view = new TextBoxView(this);
        if (host is ScrollViewer scrollViewer)
        {
            scrollViewer.Focusable = false;
            scrollViewer.Content = view;
        }
        else
        {
            ((Decorator)host).Child = view;
        }

        _contentHost = host;
        _view = view;
        SynchronizeScrollHost();
        InvalidateContent();
    }

    /// <summary>Returns to drawing the text in the control itself.</summary>
    private void DetachContentView()
    {
        if (_view is null)
        {
            return;
        }

        _view = null;
        _contentHost = null;
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>Gives the scroll viewer that hosts the text the scroll bar visibility of the control.</summary>
    private void SynchronizeScrollHost()
    {
        if (_contentHost is not ScrollViewer host)
        {
            return;
        }

        host.SetCurrentValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, HorizontalScrollBarVisibility);
        host.SetCurrentValue(ScrollViewer.VerticalScrollBarVisibilityProperty, VerticalScrollBarVisibility);
    }
}
