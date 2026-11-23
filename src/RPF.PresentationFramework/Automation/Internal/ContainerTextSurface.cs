// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>The text of a text container, which is the content of a rich text box, a text block or a flow document, for the UI Automation text pattern.</summary>
internal abstract class ContainerTextSurface : IFlowTextSurface
{
    /// <summary>The characters that end a paragraph in the text of a document.</summary>
    private const string ParagraphEnd = "\r\n";

    /// <summary>Gets the element whose coordinates the rectangles use.</summary>
    public abstract UIElement? RenderScope { get; }

    /// <inheritdoc/>
    public abstract DependencyObject Owner { get; }

    /// <inheritdoc/>
    public string Text => GetText(Container);

    /// <inheritdoc/>
    public abstract bool IsReadOnly { get; }

    /// <inheritdoc/>
    public bool CanSelect => Selection is not null;

    /// <summary>Gets the text container.</summary>
    protected abstract TextContainer Container { get; }

    /// <summary>Gets the selection of the control, or null when it has none.</summary>
    protected abstract TextRange? Selection { get; }

    /// <inheritdoc/>
    public void GetSelection(out int start, out int end)
    {
        var selection = Selection ?? throw new InvalidOperationException("The text does not support a selection.");
        start = selection.Start.Utf16Offset;
        end = selection.End.Utf16Offset;
    }

    /// <inheritdoc/>
    public virtual void Select(int start, int end) => Selection?.Select(At(start, LogicalDirection.Forward), At(end, LogicalDirection.Backward));

    /// <inheritdoc/>
    public virtual Rect GetSpanRect(int start, int end)
    {
        var first = At(start, LogicalDirection.Forward).GetCharacterRect(LogicalDirection.Forward);
        return end <= start ? first : Rect.Union(first, At(end, LogicalDirection.Backward).GetCharacterRect(LogicalDirection.Backward));
    }

    /// <inheritdoc/>
    public virtual bool TryGetLine(int offset, out int start, out int end)
    {
        start = 0;
        end = 0;
        var position = At(offset, LogicalDirection.Forward);
        if (!position.HasValidLayout)
        {
            return false;
        }

        start = position.GetLineStartPosition(0, out _).Utf16Offset;
        var next = position.GetLineStartPosition(1, out var moved);
        end = moved == 1 ? Math.Min(next.Utf16Offset, Text.Length) : Text.Length;
        return true;
    }

    /// <inheritdoc/>
    public int GetOffset(TextPointer pointer) => ReferenceEquals(pointer.Container, Container) ? pointer.Utf16Offset : -1;

    /// <inheritdoc/>
    public virtual IDisposable? ObserveTextChanges(Action changed) => null;

    /// <inheritdoc/>
    public abstract int GetOffsetFromPoint(Point point);

    /// <inheritdoc/>
    public virtual bool TryGetVisibleRange(out int start, out int end)
    {
        start = 0;
        end = 0;
        var area = GetVisibleArea();
        if (area.IsEmpty)
        {
            return false;
        }

        start = GetOffsetFromPoint(area.TopLeft);
        end = GetOffsetFromPoint(area.BottomRight);
        return start >= 0 && end >= start;
    }

    /// <inheritdoc/>
    public virtual Rect GetVisibleArea() => RenderScope is { } scope && scope.RenderSize is { Width: > 0, Height: > 0 } size ? new Rect(size) : Rect.Empty;

    /// <inheritdoc/>
    public virtual void ScrollIntoView(int start, int end, bool alignToTop)
    {
    }

    /// <inheritdoc/>
    public void GetRuns(int start, int end, List<FlowTextRun> runs)
    {
        var position = At(start, LogicalDirection.Forward);
        if (start >= end)
        {
            runs.Add(new(start, end, position.Parent));
            return;
        }

        TextPointer? current = position;
        while (current is not null && current.Utf16Offset < end)
        {
            AddTextRun(current, end, runs);
            current = current.GetNextContextPosition(LogicalDirection.Forward);
        }

        if (runs.Count > 0)
        {
            return;
        }

        runs.Add(new(start, end, position.Parent));
    }

    /// <inheritdoc/>
    public bool TryGetElementRange(DependencyObject element, out int start, out int end)
    {
        start = 0;
        end = 0;
        if (GetElementEdges(element) is not { } edges || !ReferenceEquals(edges.First.Container, Container))
        {
            return false;
        }

        start = edges.First.Utf16Offset;
        end = edges.Last.Utf16Offset;
        return true;
    }

    /// <inheritdoc/>
    public DependencyObject? GetEnclosingElement(int start, int end)
    {
        for (var element = At(start, LogicalDirection.Forward).Parent as TextElement; element is not null and not FlowDocument; element = element.Parent as TextElement)
        {
            if (ContentElementAutomationPeer.CreatePeerForElement(element) is not null && TryGetElementRange(element, out var first, out var last) && first <= start && last >= end)
            {
                return element;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    public void GetChildElements(int start, int end, List<DependencyObject> elements)
    {
        TextPointer? current = At(start, LogicalDirection.Forward);
        var limit = At(end, LogicalDirection.Backward);
        while (current?.CompareTo(limit) < 0)
        {
            current = AddChild(current, elements);
        }
    }

    /// <summary>Gets the text of a container.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The plain text; for a document without the paragraph end that closes it.</returns>
    protected static string GetText(TextContainer container)
    {
        var text = container.GetSnapshot().GetPlainText();
        return container.Document is not null && text.EndsWith(ParagraphEnd, StringComparison.Ordinal) ? text[..^ParagraphEnd.Length] : text;
    }

    /// <summary>Creates a position.</summary>
    /// <param name="offset">The offset in the text.</param>
    /// <param name="direction">The direction of the position.</param>
    /// <returns>The position.</returns>
    protected TextPointer At(int offset, LogicalDirection direction)
    {
        var container = Container;
        var snapshot = container.GetSnapshot();
        return TextPointer.CreateSymbol(container, snapshot.FromUtf16Offset(Math.Clamp(offset, 0, snapshot.Utf16Length), direction), direction);
    }

    /// <summary>Gets the edges of the text that an element covers.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The first and the last position, or null when the element is not part of the text.</returns>
    private static (TextPointer First, TextPointer Last)? GetElementEdges(DependencyObject element) => element is TextElement textElement
        ? (textElement.ElementStart, textElement.ElementEnd)
        : LogicalTreeHelper.GetParent(element) switch
        {
            InlineUIContainer inline => (inline.ContentStart, inline.ContentEnd),
            BlockUIContainer block => (block.ContentStart, block.ContentEnd),
            _ => null,
        };

    /// <summary>Adds the stretch of text that starts at a position.</summary>
    /// <param name="position">The position.</param>
    /// <param name="end">The offset where the range ends.</param>
    /// <param name="runs">Receives the stretch when text follows the position.</param>
    private static void AddTextRun(TextPointer position, int end, List<FlowTextRun> runs)
    {
        if (position.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text)
        {
            return;
        }

        var runStart = position.Utf16Offset;
        runs.Add(new(runStart, Math.Min(end, runStart + position.GetTextRunLength(LogicalDirection.Forward)), position.Parent));
    }

    /// <summary>Adds the element that starts at a position when it is a child in the automation tree.</summary>
    /// <param name="position">The position.</param>
    /// <param name="elements">Receives the child.</param>
    /// <returns>The position to go on from, or null at the end of the text.</returns>
    private static TextPointer? AddChild(TextPointer position, List<DependencyObject> elements)
    {
        var context = position.GetPointerContext(LogicalDirection.Forward);
        var adjacent = context is TextPointerContext.ElementStart or TextPointerContext.EmbeddedElement ? position.GetAdjacentElement(LogicalDirection.Forward) : null;
        if (adjacent is ContentElement content && ContentElementAutomationPeer.CreatePeerForElement(content) is not null)
        {
            elements.Add(adjacent);
            return content is TextElement textElement && context == TextPointerContext.ElementStart ? textElement.ElementEnd : position.GetNextContextPosition(LogicalDirection.Forward);
        }

        if (adjacent is UIElement visual)
        {
            elements.Add(visual);
        }

        return position.GetNextContextPosition(LogicalDirection.Forward);
    }
}
