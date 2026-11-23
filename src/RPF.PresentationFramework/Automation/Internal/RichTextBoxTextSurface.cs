// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>The text of a <see cref="RichTextBox"/> for the UI Automation text pattern.</summary>
/// <param name="box">The rich text box.</param>
internal sealed class RichTextBoxTextSurface(RichTextBox box) : ContainerTextSurface
{
    /// <summary>The rich text box.</summary>
    private readonly RichTextBox _box = box;

    /// <inheritdoc/>
    public override UIElement? RenderScope => _box;

    /// <inheritdoc/>
    public override DependencyObject Owner => _box;

    /// <inheritdoc/>
    public override bool IsReadOnly => _box.IsReadOnly;

    /// <inheritdoc/>
    protected override TextContainer Container => _box.Document.TextContainer;

    /// <inheritdoc/>
    protected override TextRange? Selection => _box.Selection;

    /// <inheritdoc/>
    public override int GetOffsetFromPoint(Point point) => _box.HitTestPosition(point);

    /// <inheritdoc/>
    public override Rect GetVisibleArea()
    {
        var padding = _box.Padding;
        var border = _box.BorderThickness;
        var area = new Rect(
            border.Left + padding.Left,
            border.Top + padding.Top,
            Math.Max(0, _box.RenderSize.Width - border.Left - border.Right - padding.Left - padding.Right),
            Math.Max(0, _box.RenderSize.Height - border.Top - border.Bottom - padding.Top - padding.Bottom));
        return area.Width > 0 && area.Height > 0 ? area : Rect.Empty;
    }

    /// <inheritdoc/>
    public override void ScrollIntoView(int start, int end, bool alignToTop)
    {
        var rectangle = GetSpanRect(start, end);
        var area = GetVisibleArea();
        if (rectangle.IsEmpty || area.IsEmpty)
        {
            return;
        }

        _box.ScrollToVerticalOffset(Math.Max(0, _box.VerticalOffset + (alignToTop ? rectangle.Top - area.Top : rectangle.Bottom - area.Bottom)));
    }
}
