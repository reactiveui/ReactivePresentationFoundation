// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <content>
/// The scroll methods. As in WPF, each one queues a command that runs on the scrolling component after the next layout, one command per
/// layout pass; when the queue is empty, the viewer takes the offsets, the extent and the viewport from the scrolling component and raises
/// <see cref="ScrollChanged"/>.
/// </content>
public partial class ScrollViewer
{
    /// <summary>The commands waiting for the next layout.</summary>
    private CommandQueue _queue;

    /// <summary>The handler of LayoutUpdated, while the viewer has commands to run or metrics to take.</summary>
    private EventHandler? _layoutUpdatedHandler;

    /// <summary>The scroll commands the queue holds.</summary>
    private enum Commands
    {
        /// <summary>No command; the queue is empty.</summary>
        Invalid,

        /// <summary>Scrolls up a line.</summary>
        LineUp,

        /// <summary>Scrolls down a line.</summary>
        LineDown,

        /// <summary>Scrolls left a line.</summary>
        LineLeft,

        /// <summary>Scrolls right a line.</summary>
        LineRight,

        /// <summary>Scrolls up a page.</summary>
        PageUp,

        /// <summary>Scrolls down a page.</summary>
        PageDown,

        /// <summary>Scrolls left a page.</summary>
        PageLeft,

        /// <summary>Scrolls right a page.</summary>
        PageRight,

        /// <summary>Sets the horizontal offset.</summary>
        SetHorizontalOffset,

        /// <summary>Sets the vertical offset.</summary>
        SetVerticalOffset,

        /// <summary>Scrolls a rectangle of a descendant into view.</summary>
        MakeVisible,
    }

    /// <summary>Scrolls up one line.</summary>
    public void LineUp() => EnqueueCommand(Commands.LineUp, 0, null);

    /// <summary>Scrolls down one line.</summary>
    public void LineDown() => EnqueueCommand(Commands.LineDown, 0, null);

    /// <summary>Scrolls left one line.</summary>
    public void LineLeft() => EnqueueCommand(Commands.LineLeft, 0, null);

    /// <summary>Scrolls right one line.</summary>
    public void LineRight() => EnqueueCommand(Commands.LineRight, 0, null);

    /// <summary>Scrolls up one page.</summary>
    public void PageUp() => EnqueueCommand(Commands.PageUp, 0, null);

    /// <summary>Scrolls down one page.</summary>
    public void PageDown() => EnqueueCommand(Commands.PageDown, 0, null);

    /// <summary>Scrolls left one page.</summary>
    public void PageLeft() => EnqueueCommand(Commands.PageLeft, 0, null);

    /// <summary>Scrolls right one page.</summary>
    public void PageRight() => EnqueueCommand(Commands.PageRight, 0, null);

    /// <summary>Scrolls to the left end of the content.</summary>
    public void ScrollToLeftEnd() => EnqueueCommand(Commands.SetHorizontalOffset, double.NegativeInfinity, null);

    /// <summary>Scrolls to the right end of the content.</summary>
    public void ScrollToRightEnd() => EnqueueCommand(Commands.SetHorizontalOffset, double.PositiveInfinity, null);

    /// <summary>Scrolls to the top left corner of the content.</summary>
    public void ScrollToHome()
    {
        EnqueueCommand(Commands.SetHorizontalOffset, double.NegativeInfinity, null);
        EnqueueCommand(Commands.SetVerticalOffset, double.NegativeInfinity, null);
    }

    /// <summary>Scrolls to the bottom left corner of the content.</summary>
    public void ScrollToEnd()
    {
        EnqueueCommand(Commands.SetHorizontalOffset, double.NegativeInfinity, null);
        EnqueueCommand(Commands.SetVerticalOffset, double.PositiveInfinity, null);
    }

    /// <summary>Scrolls to the top of the content.</summary>
    public void ScrollToTop() => EnqueueCommand(Commands.SetVerticalOffset, double.NegativeInfinity, null);

    /// <summary>Scrolls to the bottom of the content.</summary>
    public void ScrollToBottom() => EnqueueCommand(Commands.SetVerticalOffset, double.PositiveInfinity, null);

    /// <summary>Scrolls to a horizontal offset.</summary>
    /// <param name="offset">The offset; a negative offset scrolls to the start.</param>
    /// <exception cref="ArgumentOutOfRangeException">The offset is NaN.</exception>
    public void ScrollToHorizontalOffset(double offset)
    {
        var validatedOffset = ScrollContentPresenter.ValidateInputOffset(offset, nameof(offset));
        EnqueueCommand(Commands.SetHorizontalOffset, validatedOffset, null);
    }

    /// <summary>Scrolls to a vertical offset.</summary>
    /// <param name="offset">The offset; a negative offset scrolls to the start.</param>
    /// <exception cref="ArgumentOutOfRangeException">The offset is NaN.</exception>
    public void ScrollToVerticalOffset(double offset)
    {
        var validatedOffset = ScrollContentPresenter.ValidateInputOffset(offset, nameof(offset));
        EnqueueCommand(Commands.SetVerticalOffset, validatedOffset, null);
    }

    /// <summary>
    /// Tells the viewer that the scrolling component changed its extent, viewport or offsets: the viewer measures again when an automatic
    /// scroll bar has to appear or go, and takes the new metrics after the next layout.
    /// </summary>
    public void InvalidateScrollInfo()
    {
        if (ScrollInfo is not { } scrollInfo)
        {
            return;
        }

        // A change reported while this viewer measures, or arranges after an arrange that invalidated its measure, is measured anyway.
        var canMeasureAgain = !_measureInProgress && (!_arrangeInProgress || !InvalidatedMeasureFromArrange);
        if (canMeasureAgain && NeedsScrollBarChange(scrollInfo))
        {
            InvalidateMeasure();
        }

        if (MatchesScrollInfo(scrollInfo))
        {
            return;
        }

        EnsureLayoutUpdatedHandler();
    }

    /// <summary>Queues scrolling a rectangle of a descendant into view.</summary>
    /// <param name="child">The descendant.</param>
    /// <param name="rect">The rectangle, in the coordinates of the descendant; empty for the whole descendant.</param>
    internal void MakeVisible(Visual child, Rect rect) => EnqueueCommand(Commands.MakeVisible, 0, new(child, rect));

    /// <summary>Runs a line or page command on the scrolling component.</summary>
    /// <param name="scrollInfo">The scrolling component.</param>
    /// <param name="code">The command.</param>
    private static void ExecuteStep(IScrollInfo scrollInfo, Commands code)
    {
        Action step = code switch
        {
            Commands.LineUp => scrollInfo.LineUp,
            Commands.LineDown => scrollInfo.LineDown,
            Commands.LineLeft => scrollInfo.LineLeft,
            Commands.LineRight => scrollInfo.LineRight,
            Commands.PageUp => scrollInfo.PageUp,
            Commands.PageDown => scrollInfo.PageDown,
            Commands.PageLeft => scrollInfo.PageLeft,
            _ => scrollInfo.PageRight,
        };
        step();
    }

    /// <summary>Tells whether a scroll bar is collapsed while the content overflows, or visible while it fits.</summary>
    /// <param name="visibility">The computed visibility of the scroll bar.</param>
    /// <param name="extent">The extent along the axis.</param>
    /// <param name="viewport">The viewport along the axis.</param>
    /// <returns>Whether the visibility disagrees with the extent.</returns>
    private static bool DisagreesWithExtent(Visibility visibility, double extent, double viewport) =>
        (visibility == Visibility.Collapsed && ScrollDoubleUtil.GreaterThan(extent, viewport)) ||
        (visibility == Visibility.Visible && ScrollDoubleUtil.LessThanOrClose(extent, viewport));

    /// <summary>Tells whether an automatic scroll bar no longer matches the extent and viewport of the scrolling component.</summary>
    /// <param name="scrollInfo">The scrolling component.</param>
    /// <returns>Whether the scroll bar has to appear or go.</returns>
    private bool NeedsScrollBarChange(IScrollInfo scrollInfo)
    {
        if (HorizontalScrollBarVisibility == ScrollBarVisibility.Auto && DisagreesWithExtent(_scrollVisibilityX, scrollInfo.ExtentWidth, scrollInfo.ViewportWidth))
        {
            return true;
        }

        return VerticalScrollBarVisibility == ScrollBarVisibility.Auto && DisagreesWithExtent(_scrollVisibilityY, scrollInfo.ExtentHeight, scrollInfo.ViewportHeight);
    }

    /// <summary>Tells whether a visual is the scrolling component or inside it, and the scrolling component is inside this viewer.</summary>
    /// <param name="scrollVisual">The scrolling component.</param>
    /// <param name="child">The visual.</param>
    /// <returns>Whether the visual can be scrolled into view.</returns>
    private bool ContainsInScrollInfo(Visual scrollVisual, Visual? child) =>
        child is not null && (ReferenceEquals(scrollVisual, child) || scrollVisual.IsAncestorOf(child)) && IsAncestorOf(scrollVisual);

    /// <summary>Tells whether the offsets, the viewport and the extent of the viewer are those of the scrolling component.</summary>
    /// <param name="scrollInfo">The scrolling component.</param>
    /// <returns>Whether all six metrics are close.</returns>
    private bool MatchesScrollInfo(IScrollInfo scrollInfo) =>
        ScrollDoubleUtil.AreClose(HorizontalOffset, scrollInfo.HorizontalOffset) &&
        ScrollDoubleUtil.AreClose(VerticalOffset, scrollInfo.VerticalOffset) &&
        ScrollDoubleUtil.AreClose(ViewportWidth, scrollInfo.ViewportWidth) &&
        ScrollDoubleUtil.AreClose(ViewportHeight, scrollInfo.ViewportHeight) &&
        ScrollDoubleUtil.AreClose(ExtentWidth, scrollInfo.ExtentWidth) &&
        ScrollDoubleUtil.AreClose(ExtentHeight, scrollInfo.ExtentHeight);

    /// <summary>Moves the horizontal offset of a deferred scroll: the offset property follows the thumb, the content stays.</summary>
    /// <param name="offset">The offset.</param>
    private void DeferScrollToHorizontalOffset(double offset) =>
        HorizontalOffset = ScrollContentPresenter.ValidateInputOffset(offset, nameof(offset));

    /// <summary>Moves the vertical offset of a deferred scroll: the offset property follows the thumb, the content stays.</summary>
    /// <param name="offset">The offset.</param>
    private void DeferScrollToVerticalOffset(double offset) =>
        VerticalOffset = ScrollContentPresenter.ValidateInputOffset(offset, nameof(offset));

    /// <summary>Listens to LayoutUpdated and asks for a layout, so that the queue and the metrics are processed after it.</summary>
    private void EnsureLayoutUpdatedHandler()
    {
        if (_layoutUpdatedHandler is null)
        {
            _layoutUpdatedHandler = OnLayoutUpdated;
            LayoutUpdated += _layoutUpdatedHandler;
        }

        // There may be no layout pending, so make sure one runs.
        InvalidateArrange();
    }

    /// <summary>Stops listening to LayoutUpdated once the queue is empty.</summary>
    private void ClearLayoutUpdatedHandler()
    {
        if (_layoutUpdatedHandler is null || !_queue.IsEmpty())
        {
            return;
        }

        LayoutUpdated -= _layoutUpdatedHandler;
        _layoutUpdatedHandler = null;
    }

    /// <summary>Queues a command and makes sure a layout runs it.</summary>
    /// <param name="code">The command.</param>
    /// <param name="param">The offset of an offset command.</param>
    /// <param name="makeVisibleParams">The target of a make visible command.</param>
    private void EnqueueCommand(Commands code, double param, MakeVisibleParams? makeVisibleParams)
    {
        _queue.Enqueue(new(code, param, makeVisibleParams));
        EnsureQueueProcessing();
    }

    /// <summary>Makes sure a layout runs the queued commands.</summary>
    private void EnsureQueueProcessing()
    {
        if (_queue.IsEmpty())
        {
            return;
        }

        EnsureLayoutUpdatedHandler();
    }

    /// <summary>Runs the next queued command on the scrolling component.</summary>
    /// <returns>Whether a command ran.</returns>
    private bool ExecuteNextCommand()
    {
        if (ScrollInfo is not { } scrollInfo)
        {
            return false;
        }

        var command = _queue.Fetch();
        if (command.Code == Commands.Invalid)
        {
            return false;
        }

        if (command.Code == Commands.SetHorizontalOffset)
        {
            scrollInfo.SetHorizontalOffset(command.Param);
        }
        else if (command.Code == Commands.SetVerticalOffset)
        {
            scrollInfo.SetVerticalOffset(command.Param);
        }
        else if (command.Code == Commands.MakeVisible)
        {
            ExecuteMakeVisible(scrollInfo, command.MakeVisibleParam!);
        }
        else
        {
            ExecuteStep(scrollInfo, command.Code);
        }

        return true;
    }

    /// <summary>
    /// Scrolls a rectangle of a descendant of the scrolling component into view, and asks the elements around the viewer to show the
    /// part of it that is now visible.
    /// </summary>
    /// <param name="scrollInfo">The scrolling component.</param>
    /// <param name="parameters">The descendant and its rectangle.</param>
    private void ExecuteMakeVisible(IScrollInfo scrollInfo, MakeVisibleParams parameters)
    {
        var child = parameters.Child;
        if (scrollInfo is not Visual visual || !ContainsInScrollInfo(visual, child))
        {
            return;
        }

        var targetRect = parameters.TargetRect;
        if (targetRect.IsEmpty)
        {
            // An empty rectangle cannot be made visible, so the whole descendant is.
            targetRect = child is UIElement element ? new(element.RenderSize) : default;
        }

        var visible = scrollInfo is ScrollContentPresenter presenter
            ? presenter.MakeVisible(child, targetRect, false)
            : scrollInfo.MakeVisible(child, targetRect);
        if (!visible.IsEmpty && visual is UIElement scrollElement)
        {
            visible.Intersect(new(scrollElement.RenderSize));
        }

        // A rectangle outside the scrolling component leaves nothing visible; an empty rectangle cannot be moved.
        if (!visible.IsEmpty)
        {
            var origin = ScrollMetrics.OffsetWithin(this, visual);
            visible.Offset(origin.X, origin.Y);
        }

        BringIntoView(visible);
    }

    /// <summary>
    /// Runs the next queued command after a layout; with no command left, takes the offsets, the extent and the viewport from the
    /// scrolling component and raises <see cref="ScrollChanged"/> when any changed.
    /// </summary>
    /// <param name="sender">The sender of LayoutUpdated.</param>
    /// <param name="e">The event data.</param>
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (ExecuteNextCommand())
        {
            InvalidateArrange();
            return;
        }

        var old = new ScrollState(HorizontalOffset, VerticalOffset, ViewportWidth, ViewportHeight, ExtentWidth, ExtentHeight);
        var oldScrollableWidth = ScrollableWidth;
        var oldScrollableHeight = ScrollableHeight;
        var changed = ScrollInfo is { } scrollInfo && TakeScrollInfoMetrics(scrollInfo);
        if (!ScrollDoubleUtil.AreClose(oldScrollableWidth, ScrollableWidth))
        {
            SetValue(ScrollableWidthPropertyKey, ScrollableWidth);
            changed = true;
        }

        if (!ScrollDoubleUtil.AreClose(oldScrollableHeight, ScrollableHeight))
        {
            SetValue(ScrollableHeightPropertyKey, ScrollableHeight);
            changed = true;
        }

        if (changed)
        {
            try
            {
                OnScrollChanged(CreateScrollChangedEventArgs(old));
            }
            finally
            {
                ClearLayoutUpdatedHandler();
            }
        }

        ClearLayoutUpdatedHandler();
    }

    /// <summary>Takes the offsets, the viewport and the extent from the scrolling component, where they changed.</summary>
    /// <param name="scrollInfo">The scrolling component.</param>
    /// <returns>Whether any value changed.</returns>
    private bool TakeScrollInfoMetrics(IScrollInfo scrollInfo)
    {
        var offsetsChanged = TakeScrollInfoOffsets(scrollInfo);
        var sizesChanged = TakeScrollInfoSizes(scrollInfo);
        return offsetsChanged || sizesChanged;
    }

    /// <summary>Takes the offsets from the scrolling component, where they changed.</summary>
    /// <param name="scrollInfo">The scrolling component.</param>
    /// <returns>Whether an offset changed.</returns>
    private bool TakeScrollInfoOffsets(IScrollInfo scrollInfo)
    {
        var changed = false;
        if (!ScrollDoubleUtil.AreClose(HorizontalOffset, scrollInfo.HorizontalOffset))
        {
            _horizontalOffset = scrollInfo.HorizontalOffset;
            HorizontalOffset = _horizontalOffset;
            ContentHorizontalOffset = _horizontalOffset;
            changed = true;
        }

        if (!ScrollDoubleUtil.AreClose(VerticalOffset, scrollInfo.VerticalOffset))
        {
            _verticalOffset = scrollInfo.VerticalOffset;
            VerticalOffset = _verticalOffset;
            ContentVerticalOffset = _verticalOffset;
            changed = true;
        }

        return changed;
    }

    /// <summary>Takes the viewport and the extent from the scrolling component, where they changed.</summary>
    /// <param name="scrollInfo">The scrolling component.</param>
    /// <returns>Whether the viewport or the extent changed.</returns>
    private bool TakeScrollInfoSizes(IScrollInfo scrollInfo)
    {
        var changed = false;
        if (!ScrollDoubleUtil.AreClose(ViewportWidth, scrollInfo.ViewportWidth))
        {
            _viewportWidth = scrollInfo.ViewportWidth;
            SetValue(ViewportWidthPropertyKey, _viewportWidth);
            changed = true;
        }

        if (!ScrollDoubleUtil.AreClose(ViewportHeight, scrollInfo.ViewportHeight))
        {
            _viewportHeight = scrollInfo.ViewportHeight;
            SetValue(ViewportHeightPropertyKey, _viewportHeight);
            changed = true;
        }

        if (!ScrollDoubleUtil.AreClose(ExtentWidth, scrollInfo.ExtentWidth))
        {
            _extentWidth = scrollInfo.ExtentWidth;
            SetValue(ExtentWidthPropertyKey, _extentWidth);
            changed = true;
        }

        if (!ScrollDoubleUtil.AreClose(ExtentHeight, scrollInfo.ExtentHeight))
        {
            _extentHeight = scrollInfo.ExtentHeight;
            SetValue(ExtentHeightPropertyKey, _extentHeight);
            changed = true;
        }

        return changed;
    }

    /// <summary>Creates the arguments of <see cref="ScrollChanged"/> from the metrics before and after the change.</summary>
    /// <param name="old">The metrics before the change.</param>
    /// <returns>The event data.</returns>
    private ScrollChangedEventArgs CreateScrollChangedEventArgs(in ScrollState old) =>
        new(
            new Vector(HorizontalOffset, VerticalOffset),
            new Vector(HorizontalOffset - old.HorizontalOffset, VerticalOffset - old.VerticalOffset),
            new Size(ExtentWidth, ExtentHeight),
            new Vector(ExtentWidth - old.ExtentWidth, ExtentHeight - old.ExtentHeight),
            new Size(ViewportWidth, ViewportHeight),
            new Vector(ViewportWidth - old.ViewportWidth, ViewportHeight - old.ViewportHeight))
        {
            RoutedEvent = ScrollChangedEvent,
            Source = this,
        };

    /// <summary>A queued scroll command.</summary>
    /// <param name="code">The command.</param>
    /// <param name="param">The offset of an offset command.</param>
    /// <param name="makeVisibleParam">The target of a make visible command.</param>
    private struct Command(Commands code, double param, MakeVisibleParams? makeVisibleParam)
    {
        /// <summary>Gets the command.</summary>
        internal readonly Commands Code { get; } = code;

        /// <summary>Gets or sets the offset of an offset command.</summary>
        internal double Param { get; set; } = param;

        /// <summary>Gets or sets the target of a make visible command.</summary>
        internal MakeVisibleParams? MakeVisibleParam { get; set; } = makeVisibleParam;
    }

    /// <summary>
    /// The ring buffer of queued commands. When the newest command sets the same offset, or makes something visible, a new one of the same
    /// kind replaces its parameter instead of being queued, and a full buffer drops the oldest command.
    /// </summary>
    private struct CommandQueue
    {
        /// <summary>The number of commands the buffer holds.</summary>
        private const int Capacity = 32;

        /// <summary>The position of the newest command.</summary>
        private int _lastWritePosition;

        /// <summary>The position of the command fetched last.</summary>
        private int _lastReadPosition;

        /// <summary>The buffer, while it holds commands.</summary>
        private Command[]? _array;

        /// <summary>Adds a command, or folds it into the newest one of the same kind.</summary>
        /// <param name="command">The command.</param>
        internal void Enqueue(Command command)
        {
            if (_lastWritePosition == _lastReadPosition)
            {
                _array = new Command[Capacity];
                _lastWritePosition = 0;
                _lastReadPosition = 0;
            }

            if (OptimizeCommand(command))
            {
                return;
            }

            _lastWritePosition = (_lastWritePosition + 1) % Capacity;
            if (_lastWritePosition == _lastReadPosition)
            {
                _lastReadPosition = (_lastReadPosition + 1) % Capacity;
            }

            _array![_lastWritePosition] = command;
        }

        /// <summary>Takes the oldest command.</summary>
        /// <returns>The command, or an invalid command when the queue is empty.</returns>
        internal Command Fetch()
        {
            if (_lastWritePosition == _lastReadPosition)
            {
                return new(Commands.Invalid, 0, null);
            }

            _lastReadPosition = (_lastReadPosition + 1) % Capacity;
            var command = _array![_lastReadPosition];
            _array[_lastReadPosition].MakeVisibleParam = null;
            if (_lastWritePosition == _lastReadPosition)
            {
                _array = null;
            }

            return command;
        }

        /// <summary>Tells whether the queue is empty.</summary>
        /// <returns>Whether no command is queued.</returns>
        internal readonly bool IsEmpty() => _lastWritePosition == _lastReadPosition;

        /// <summary>Folds a command into the newest queued one when both set the same offset or both make something visible.</summary>
        /// <param name="command">The command.</param>
        /// <returns>Whether the command was folded.</returns>
        private readonly bool OptimizeCommand(Command command)
        {
            if (_lastWritePosition == _lastReadPosition)
            {
                return false;
            }

            var last = _array![_lastWritePosition].Code;
            var sameKind = command.Code == last && command.Code is Commands.SetHorizontalOffset or Commands.SetVerticalOffset or Commands.MakeVisible;
            if (!sameKind)
            {
                return false;
            }

            _array[_lastWritePosition].Param = command.Param;
            _array[_lastWritePosition].MakeVisibleParam = command.MakeVisibleParam;
            return true;
        }
    }

    /// <summary>The metrics of a viewer before a change.</summary>
    /// <param name="HorizontalOffset">The horizontal offset.</param>
    /// <param name="VerticalOffset">The vertical offset.</param>
    /// <param name="ViewportWidth">The viewport width.</param>
    /// <param name="ViewportHeight">The viewport height.</param>
    /// <param name="ExtentWidth">The extent width.</param>
    /// <param name="ExtentHeight">The extent height.</param>
    private readonly record struct ScrollState(double HorizontalOffset, double VerticalOffset, double ViewportWidth, double ViewportHeight, double ExtentWidth, double ExtentHeight);

    /// <summary>The target of a make visible command.</summary>
    /// <param name="child">The descendant.</param>
    /// <param name="targetRect">The rectangle of the descendant.</param>
    private sealed class MakeVisibleParams(Visual child, Rect targetRect)
    {
        /// <summary>Gets the descendant.</summary>
        internal Visual Child { get; } = child;

        /// <summary>Gets the rectangle of the descendant.</summary>
        internal Rect TargetRect { get; } = targetRect;
    }
}
