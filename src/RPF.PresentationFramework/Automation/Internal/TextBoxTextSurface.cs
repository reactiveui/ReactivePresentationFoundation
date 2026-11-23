// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>The text of a <see cref="TextBox"/> for the UI Automation text pattern.</summary>
/// <param name="box">The text box.</param>
internal sealed class TextBoxTextSurface(TextBox box) : IFlowTextSurface
{
    /// <summary>The text box.</summary>
    private readonly TextBox _box = box;

    /// <inheritdoc/>
    public UIElement? RenderScope => _box;

    /// <inheritdoc/>
    public DependencyObject Owner => _box;

    /// <inheritdoc/>
    public string Text => _box.Text;

    /// <inheritdoc/>
    public bool IsReadOnly => _box.IsReadOnly;

    /// <inheritdoc/>
    public bool CanSelect => true;

    /// <inheritdoc/>
    public void GetSelection(out int start, out int end)
    {
        start = _box.SelectionStart;
        end = start + _box.SelectionLength;
    }

    /// <inheritdoc/>
    public void Select(int start, int end) => _box.Select(start, end - start);

    /// <inheritdoc/>
    public Rect GetSpanRect(int start, int end)
    {
        var first = _box.GetRectFromCharacterIndex(start, false);
        return end <= start ? first : Rect.Union(first, _box.GetRectFromCharacterIndex(end - 1, true));
    }

    /// <inheritdoc/>
    public bool TryGetLine(int offset, out int start, out int end)
    {
        var line = _box.GetLineIndexFromCharacterIndex(Math.Clamp(offset, 0, _box.Text.Length));
        start = _box.GetCharacterIndexFromLineIndex(line);
        end = start + _box.GetLineLength(line);
        return true;
    }

    /// <inheritdoc/>
    public int GetOffset(TextPointer pointer) => -1;

    /// <inheritdoc/>
    public IDisposable? ObserveTextChanges(Action changed) => null;

    /// <inheritdoc/>
    public int GetOffsetFromPoint(Point point) => _box.GetCharacterIndexFromPoint(point, true);

    /// <inheritdoc/>
    public bool TryGetVisibleRange(out int start, out int end)
    {
        start = 0;
        end = 0;
        var first = _box.GetFirstVisibleLineIndex();
        if (first < 0)
        {
            return false;
        }

        var last = _box.GetLastVisibleLineIndex();
        start = _box.GetCharacterIndexFromLineIndex(first);
        end = _box.GetCharacterIndexFromLineIndex(last) + _box.GetLineLength(last);
        return true;
    }

    /// <inheritdoc/>
    public Rect GetVisibleArea()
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
    public void ScrollIntoView(int start, int end, bool alignToTop)
    {
        var length = _box.Text.Length;
        var line = _box.GetLineIndexFromCharacterIndex(Math.Clamp(alignToTop ? start : end, 0, length));
        if (alignToTop)
        {
            _box.ScrollToLine(line);
            return;
        }

        _box.ScrollToVerticalOffset(Math.Max(0, ((line + 1) * _box.ScrollLineHeight) - _box.ViewportHeight));
    }

    /// <inheritdoc/>
    public void GetRuns(int start, int end, List<FlowTextRun> runs) => runs.Add(new(0, _box.Text.Length, _box));

    /// <inheritdoc/>
    public bool TryGetElementRange(DependencyObject element, out int start, out int end)
    {
        start = 0;
        end = 0;
        return false;
    }

    /// <inheritdoc/>
    public DependencyObject? GetEnclosingElement(int start, int end) => null;

    /// <inheritdoc/>
    public void GetChildElements(int start, int end, List<DependencyObject> elements)
    {
    }
}
