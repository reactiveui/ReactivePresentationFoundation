// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>Lets the column views of a paginated flow document show one layout of the document instead of laying it out again.</content>
public partial class RichTextBox
{
    /// <summary>The rank added to a column view in a tree that has keyboard focus, which is more than any depth of a visual tree.</summary>
    private const int FocusedTreeRank = 1 << 20;

    /// <summary>Stores the number of document layouts that the current thread built, which the tests of the paginator read.</summary>
    [ThreadStatic]
    private static long _layoutBuildCount;

    /// <summary>Stores the text box whose document and layout this text box shows, or null when it lays out its own document.</summary>
    private RichTextBox? _layoutSource;

    /// <summary>Stores whether text boxes show the layout of this text box.</summary>
    private bool _isLayoutSource;

    /// <summary>Stores the column views that show the layout of this text box, which are not kept alive by it.</summary>
    private List<WeakReference<RichTextBox>>? _layoutViews;

    /// <summary>Stores whether this text box lays out its own copy of a document for one column of a page and takes the elements of the block containers in its band.</summary>
    private bool _isPageColumn;

    /// <summary>Stores the top of the vertical band of the document that is drawn.</summary>
    private double _renderBandTop = double.NegativeInfinity;

    /// <summary>Stores the bottom of the vertical band of the document that is drawn.</summary>
    private double _renderBandBottom = double.PositiveInfinity;

    /// <summary>Gets the number of document layouts that text boxes built on the current thread.</summary>
    internal static long LayoutBuildCount => _layoutBuildCount;

    /// <summary>
    /// Gets or sets the text box whose document and layout this text box shows, or null to lay out its own document.
    /// A text box with a source never lays out a document: it draws the part of the layout of the source that lies in its render band
    /// (<see cref="SetRenderBand"/>), and its <see cref="Document"/> is the document of the source. It is for read-only column views.
    /// </summary>
    internal RichTextBox? LayoutSource
    {
        get => _layoutSource;
        set
        {
            if (ReferenceEquals(_layoutSource, value))
            {
                return;
            }

            _layoutSource = value;
            if (value is not null)
            {
                value._isLayoutSource = true;
                value.AddLayoutView(this);
            }

            InvalidateRichLayout();
            InvalidateContentMeasure();
            InvalidateContent();
        }
    }

    /// <summary>Gets the text box that edits and selects the document this text box shows: the text box that owns the layout of a column view, otherwise this text box.</summary>
    internal RichTextBox SelectionHost => _layoutSource ?? this;

    /// <summary>Gets a value indicating whether the text box shows a band of a page: it takes the elements of the block containers that lie in its band.</summary>
    private bool ShowsPageElements => _layoutSource is not null || _isPageColumn;

    /// <summary>Makes the text box the column of a page that lays out its own copy of the document: it shows the elements of the block containers in a band.</summary>
    /// <param name="top">The top of the band.</param>
    /// <param name="bottom">The bottom of the band.</param>
    internal void SetPageColumnBand(double top, double bottom)
    {
        _isPageColumn = true;
        SetRenderBand(top, bottom);
    }

    /// <summary>Limits what the text box draws to a vertical band of the document, in the coordinates the document is laid out in.</summary>
    /// <param name="top">The top of the band.</param>
    /// <param name="bottom">The bottom of the band.</param>
    internal void SetRenderBand(double top, double bottom)
    {
        _renderBandTop = top;
        _renderBandBottom = bottom;
        InvalidateContent();
    }

    /// <summary>
    /// Finds the text box that shows a text element of the document: for a document whose layout column views share, the column
    /// whose band holds the first line of the element, otherwise this text box.
    /// </summary>
    /// <param name="element">The text element.</param>
    /// <returns>The column view that shows the element, or this text box when the layout is not shared or no column shows the element.</returns>
    internal RichTextBox FindColumnShowing(Documents.TextElement element)
    {
        var source = _layoutSource ?? this;
        if (source._layoutViews is not { } views)
        {
            return this;
        }

        RichTextBox? best = null;
        var bestRank = -1;
        for (var index = views.Count - 1; index >= 0; index--)
        {
            if (!views[index].TryGetTarget(out var view) || !ReferenceEquals(view._layoutSource, source))
            {
                views.RemoveAt(index);
                continue;
            }

            if (!view.ShowsFirstLineOf(element))
            {
                continue;
            }

            var rank = view.GetShownRank();
            if (rank > bestRank)
            {
                best = view;
                bestRank = rank;
            }
        }

        return best ?? this;
    }

    /// <summary>Counts a document layout.</summary>
    private static void CountLayoutBuild() => _layoutBuildCount++;

    /// <summary>Checks whether something at a vertical position may be seen in the band that the text box draws.</summary>
    /// <param name="y">The top of the thing.</param>
    /// <param name="height">The height of the thing, which is also the room that is added on both sides for what is drawn outside the box of the thing.</param>
    /// <returns>Whether the thing is drawn.</returns>
    private bool IsInRenderBand(double y, double height) => y + height + height >= _renderBandTop && y - height <= _renderBandBottom;

    /// <summary>Checks whether a line of the document belongs to the band of this text box: every line when it draws the whole document, otherwise the lines whose middle lies in the band.</summary>
    /// <param name="y">The top of the line.</param>
    /// <param name="height">The height of the line.</param>
    /// <returns>Whether the text box shows the line.</returns>
    private bool ShowsLine(double y, double height)
    {
        if (!ShowsPageElements)
        {
            return true;
        }

        var middle = y + (height * HalfExtent);
        return middle >= _renderBandTop && middle < _renderBandBottom;
    }

    /// <summary>Registers a column view that shows the layout of this text box, dropping the views that were collected when the list is full.</summary>
    /// <param name="view">The column view.</param>
    private void AddLayoutView(RichTextBox view)
    {
        var views = _layoutViews ??= [];
        if (views.Count == views.Capacity)
        {
            for (var index = views.Count - 1; index >= 0; index--)
            {
                if (!views[index].TryGetTarget(out _))
                {
                    views.RemoveAt(index);
                }
            }
        }

        views.Add(new(view));
    }

    /// <summary>Invalidates a pagination source before a changed property is published to observers.</summary>
    /// <param name="change">The property change.</param>
    private void InvalidateSourceLayout(DependencyPropertyChangedEventArgs change)
    {
        if (_isLayoutSource && change.IsValueChange)
        {
            InvalidateRichLayout();
        }
    }

    /// <summary>Checks whether the first line of a text element lies in the band of this column view, at the width the view is shown at.</summary>
    /// <param name="element">The text element.</param>
    /// <returns>Whether the view is shown and its band holds the first line of the element.</returns>
    private bool ShowsFirstLineOf(Documents.TextElement element)
    {
        if (_view is null)
        {
            return false;
        }

        foreach (var glyph in ResolveScrollLayout(LayoutSize, false).Glyphs)
        {
            if (IsInside(glyph.Element, element))
            {
                return ShowsLine(glyph.Y, glyph.Height);
            }
        }

        return false;
    }

    /// <summary>
    /// Ranks how surely this column view is on screen, for a document that more than one page shows: a view in a tree that has
    /// keyboard focus comes first, then the view with the most ancestors, because a page that no viewer shows has only its own canvases above it.
    /// </summary>
    /// <returns>The rank; a higher rank is preferred.</returns>
    private int GetShownRank()
    {
        var depth = 0;
        Visual root = this;
        while (root.ParentVisual is { } parent)
        {
            root = parent;
            depth++;
        }

        return root is UIElement { IsKeyboardFocusWithin: true } ? depth + FocusedTreeRank : depth;
    }
}
