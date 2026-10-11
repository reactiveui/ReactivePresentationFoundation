// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentGrid.cs.
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace MS.Internal.Documents;

/// <summary>Bringing an object of the document into view: the grid goes to the page of the object and then scrolls the object into the viewport.</summary>
internal sealed partial class DocumentGrid
{
    /// <summary>The page that a request to bring something into view waits for, or <see cref="NoPage"/>.</summary>
    private int _makeVisiblePageNeeded = NoPage;

    /// <summary>The request that waits for its page to load while a dispatcher frame runs.</summary>
    private DispatcherOperation? _makeVisibleDispatcher;

    /// <summary>The request that waits for its page to load when no dispatcher frame runs, and the page that it waits for.</summary>
    private (MakeVisibleData Data, int PageNumber)? _pendingMakeVisible;

    /// <summary>Whether the grid waits for a layout to make the pending request visible.</summary>
    private bool _makeVisibleLayoutAttached;

    /// <inheritdoc/>
    public Rect MakeVisible(object o, Rect r, int pageNumber)
    {
        ArgumentNullException.ThrowIfNull(o);
        if (Content is { } content)
        {
            QueueMakeVisible(new(o as Visual, content.GetObjectPosition(o), r), pageNumber);
        }

        return r;
    }

    /// <summary>Forgets a request to bring something into view, because the document changed.</summary>
    private void CancelPendingMakeVisible()
    {
        _makeVisiblePageNeeded = NoPage;
        _pendingMakeVisible = null;
        if (_makeVisibleDispatcher is { Status: DispatcherOperationStatus.Pending } operation)
        {
            _ = operation.Abort();
        }

        _makeVisibleDispatcher = null;
        if (_makeVisibleLayoutAttached)
        {
            _makeVisibleLayoutAttached = false;
            LayoutUpdated -= OnMakeVisibleLayoutUpdated;
        }
    }

    /// <summary>Starts to find the page of a content position, and then brings the data into view.</summary>
    /// <param name="data">What to bring into view.</param>
    private void MakeContentPositionVisible(MakeVisibleData data)
    {
        if (data.ContentPosition is { } position && position != ContentPosition.Missing)
        {
            Content?.GetPageNumberAsync(position, data);
        }
    }

    /// <summary>Brings what was asked for into view when its page number is known.</summary>
    /// <param name="sender">The paginator.</param>
    /// <param name="e">The page number.</param>
    private void OnGetPageNumberCompleted(object? sender, GetPageNumberCompletedEventArgs e)
    {
        if (e.UserState is MakeVisibleData data)
        {
            QueueMakeVisible(data, e.PageNumber);
        }
    }

    /// <summary>Brings an object into view in the background, after the layout.</summary>
    /// <param name="data">What to bring into view.</param>
    /// <param name="pageNumber">The zero-based number of the page that holds it.</param>
    private void QueueMakeVisible(MakeVisibleData data, int pageNumber) =>
        _ = DocumentGridDispatch.Run(Dispatcher, DispatcherPriority.Background, () => BringPageIntoView(data, pageNumber));

    /// <summary>Goes to the page of what was asked for, and brings it into view as soon as the page is loaded.</summary>
    /// <param name="data">What to bring into view.</param>
    /// <param name="pageNumber">The zero-based number of the page that holds it.</param>
    private void BringPageIntoView(MakeVisibleData data, int pageNumber)
    {
        if (!_rowCache.HasValidLayout
            || (data.Visual is FixedPage && VisualTreeHelper.GetDescendantBounds(data.Visual) == data.Rect)
            || pageNumber < _firstVisiblePageNumber
            || pageNumber > _lastVisiblePageNumber)
        {
            MakePageVisible(pageNumber);
        }

        if (IsPageLoaded(pageNumber))
        {
            MakeVisibleImpl(data);
            return;
        }

        _makeVisiblePageNeeded = pageNumber;
        if (DocumentGridDispatch.IsQueueing(Dispatcher))
        {
            // The request runs when the page is loaded, which raises its priority.
            _makeVisibleDispatcher = Dispatcher.BeginInvoke(() => MakeVisibleImpl(data), DispatcherPriority.Inactive);
            return;
        }

        _pendingMakeVisible = (data, pageNumber);
        if (!_makeVisibleLayoutAttached)
        {
            _makeVisibleLayoutAttached = true;
            LayoutUpdated += OnMakeVisibleLayoutUpdated;
        }
    }

    /// <summary>Brings the pending request into view once its page is loaded and laid out.</summary>
    /// <param name="sender">The grid.</param>
    /// <param name="e">The event data.</param>
    private void OnMakeVisibleLayoutUpdated(object? sender, EventArgs e)
    {
        if (_pendingMakeVisible is not var (data, pageNumber) || !IsPageLoaded(pageNumber))
        {
            return;
        }

        _pendingMakeVisible = null;
        _makeVisibleLayoutAttached = false;
        LayoutUpdated -= OnMakeVisibleLayoutUpdated;
        MakeVisibleImpl(data);
    }

    /// <summary>Scrolls an object of a page that is in view into the viewport.</summary>
    /// <param name="data">What to bring into view.</param>
    private void MakeVisibleImpl(MakeVisibleData data)
    {
        if (data.Visual is not { } visual)
        {
            // A position of the text is made visible by its rectangle in the text view of the pages in view.
            if (data.ContentPosition is ITextPointer position && TextViewContains(position))
            {
                MakeRectVisible(TextView!.GetRectangleFromTextPosition(position), false);
            }

            return;
        }

        if (!IsAncestorOf(visual))
        {
            return;
        }

        var transform = visual.TransformToAncestor(this);
        var boundingRect = data.Rect != Rect.Empty ? data.Rect : VisualTreeHelper.GetDescendantBounds(visual);
        MakeRectVisible(transform.TransformBounds(boundingRect), false);
    }

    /// <summary>Scrolls a rectangle of the grid into the viewport when it is out of it.</summary>
    /// <param name="r">The rectangle, in the coordinates of the grid.</param>
    /// <param name="alwaysCenter">Whether to center the rectangle even when it is in the viewport.</param>
    private void MakeRectVisible(Rect r, bool alwaysCenter)
    {
        if (r == Rect.Empty)
        {
            return;
        }

        Rect translatedRect = new(HorizontalOffset + r.X, VerticalOffset + r.Y, r.Width, r.Height);
        Rect viewportRect = new(HorizontalOffset, VerticalOffset, ViewportWidth, ViewportHeight);
        if (alwaysCenter || !translatedRect.IntersectsWith(viewportRect))
        {
            SetHorizontalOffsetInternal(translatedRect.X - (ViewportWidth / Half));
            SetVerticalOffsetInternal(translatedRect.Y - (ViewportHeight / Half));
        }
    }

    /// <summary>The object to bring into view: a visual, a position in the content, or both, and the part of it to show.</summary>
    /// <param name="Visual">The visual.</param>
    /// <param name="ContentPosition">The position of the object in the content.</param>
    /// <param name="Rect">The part of the object to show, or empty for all of it.</param>
    private sealed record MakeVisibleData(Visual? Visual, ContentPosition? ContentPosition, Rect Rect);
}
