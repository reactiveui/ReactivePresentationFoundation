// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ToolBarTray.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Moving and resizing the tool bars of the tray by dragging the thumb of a tool bar.</summary>
public partial class ToolBarTray
{
    /// <summary>Moves a tool bar when its thumb is dragged, unless the tray is locked.</summary>
    /// <param name="sender">The tray.</param>
    /// <param name="e">The drag.</param>
    private static void OnThumbDragDelta(object sender, DragDeltaEventArgs e)
    {
        var toolBarTray = (ToolBarTray)sender;
        if (toolBarTray.IsLocked)
        {
            return;
        }

        toolBarTray.ProcessThumbDragDelta(e);
    }

    /// <summary>Swaps a tool bar with its neighbour in the band.</summary>
    /// <param name="band">The tool bars of the band.</param>
    /// <param name="toolBar">The tool bar that is dragged.</param>
    /// <param name="neighbour">The tool bar that takes the place of the dragged one.</param>
    /// <param name="neighbourIndex">The position that the neighbour has after the swap, and the dragged tool bar has before it.</param>
    private static void SwapToolBars(List<ToolBar> band, ToolBar toolBar, ToolBar neighbour, int neighbourIndex)
    {
        var toolBarIndex = toolBar.BandIndex;
        neighbour.BandIndex = toolBarIndex;
        band[toolBarIndex] = neighbour;
        toolBar.BandIndex = neighbourIndex;
        band[neighbourIndex] = toolBar;
    }

    /// <summary>Adds up the smallest lengths of a range of tool bars.</summary>
    /// <param name="band">The tool bars of the band.</param>
    /// <param name="startIndex">The first position.</param>
    /// <param name="endIndex">The last position.</param>
    /// <returns>The total length.</returns>
    private static double ToolBarsTotalMinimum(List<ToolBar> band, int startIndex, int endIndex)
    {
        var total = 0D;
        for (var i = startIndex; i <= endIndex; i++)
        {
            total += band[i].MinLength;
        }

        return total;
    }

    /// <summary>Adds up the largest lengths of a range of tool bars.</summary>
    /// <param name="band">The tool bars of the band.</param>
    /// <param name="startIndex">The first position.</param>
    /// <param name="endIndex">The last position.</param>
    /// <returns>The total length.</returns>
    private static double ToolBarsTotalMaximum(List<ToolBar> band, int startIndex, int endIndex)
    {
        var total = 0D;
        for (var i = startIndex; i <= endIndex; i++)
        {
            total += band[i].MaxLength;
        }

        return total;
    }

    /// <summary>Gets the part of a point along the band.</summary>
    /// <param name="point">The point.</param>
    /// <param name="horizontal">Whether the tray is horizontal.</param>
    /// <returns>The horizontal part in a horizontal tray, otherwise the vertical part.</returns>
    private static double Along(Point point, bool horizontal) => horizontal ? point.X : point.Y;

    /// <summary>Moves the tool bar of a dragged thumb: inside its band, to another band or to a new band.</summary>
    /// <param name="e">The drag.</param>
    private void ProcessThumbDragDelta(DragDeltaEventArgs e)
    {
        // Only the thumb of a tool bar of this tray moves anything.
        if (e.OriginalSource is not Thumb { TemplatedParent: ToolBar toolBar } || !ReferenceEquals(toolBar.Parent, this))
        {
            return;
        }

        // The bands are dirty here only when a measure was skipped between two mouse moves.
        if (_bandsDirty)
        {
            GenerateBands();
        }

        var horizontal = Orientation == Orientation.Horizontal;
        var currentBand = toolBar.Band;
        var pointRelativeToTray = Mouse.PrimaryDevice.GetPosition(this);
        var pointRelativeToToolBar = TransformPointToToolBar(toolBar, pointRelativeToTray);
        var hittestBand = GetBandFromOffset(horizontal ? pointRelativeToTray.Y : pointRelativeToTray.X);
        var thumbChange = horizontal ? e.HorizontalChange : e.VerticalChange;
        var toolBarPosition = Along(pointRelativeToTray, horizontal) - Along(pointRelativeToToolBar, horizontal);
        var newPosition = toolBarPosition + thumbChange;
        if (hittestBand == currentBand)
        {
            MoveWithinBand(toolBar, pointRelativeToTray, thumbChange, newPosition);
        }
        else
        {
            MoveToAnotherBand(toolBar, currentBand, hittestBand, newPosition);
        }

        e.Handled = true;
    }

    /// <summary>Moves a tool bar inside its band: it shrinks or expands the tool bars before it, or swaps places with its neighbour.</summary>
    /// <param name="toolBar">The tool bar that is dragged.</param>
    /// <param name="pointRelativeToTray">The pointer position relative to the tray.</param>
    /// <param name="thumbChange">The change of the thumb along the band.</param>
    /// <param name="newPosition">The new position of the tool bar along the band.</param>
    private void MoveWithinBand(ToolBar toolBar, Point pointRelativeToTray, double thumbChange, double newPosition)
    {
        var band = _bands[toolBar.Band].ToolBars;
        if (ScrollDoubleUtil.LessThan(thumbChange, 0))
        {
            MoveTowardTheStart(band, toolBar, pointRelativeToTray, thumbChange, newPosition);
            return;
        }

        MoveTowardTheEnd(band, toolBar, pointRelativeToTray, thumbChange, newPosition);
    }

    /// <summary>Moves a tool bar left or up inside its band.</summary>
    /// <param name="band">The tool bars of the band.</param>
    /// <param name="toolBar">The tool bar that is dragged.</param>
    /// <param name="pointRelativeToTray">The pointer position relative to the tray.</param>
    /// <param name="thumbChange">The change of the thumb along the band.</param>
    /// <param name="newPosition">The new position of the tool bar along the band.</param>
    private void MoveTowardTheStart(List<ToolBar> band, ToolBar toolBar, Point pointRelativeToTray, double thumbChange, double newPosition)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var toolBarIndex = toolBar.BandIndex;
        var toolBarsTotalMinimum = ToolBarsTotalMinimum(band, 0, toolBarIndex - 1);

        // The tool bars before it shrink while they still fit in the range.
        if (ScrollDoubleUtil.LessThanOrClose(toolBarsTotalMinimum, newPosition))
        {
            ShrinkToolBars(band, 0, toolBarIndex - 1, -thumbChange);
            return;
        }

        if (toolBarIndex <= 0)
        {
            return;
        }

        var previous = band[toolBarIndex - 1];
        var pointRelativeToPrevious = TransformPointToToolBar(previous, pointRelativeToTray);

        // The pointer is before the previous tool bar: swap places.
        if (ScrollDoubleUtil.LessThan(Along(pointRelativeToPrevious, horizontal), 0))
        {
            SwapToolBars(band, toolBar, previous, toolBarIndex - 1);
            if (toolBarIndex + 1 == band.Count)
            {
                previous.ClearValue(horizontal ? WidthProperty : HeightProperty);
            }

            return;
        }

        var toolBarStart = Along(pointRelativeToTray, horizontal) - Along(TransformPointToToolBar(toolBar, pointRelativeToTray), horizontal);
        if (!ScrollDoubleUtil.LessThan(toolBarsTotalMinimum, toolBarStart))
        {
            return;
        }

        ShrinkToolBars(band, 0, toolBarIndex - 1, toolBarStart - toolBarsTotalMinimum);
    }

    /// <summary>Moves a tool bar right or down inside its band.</summary>
    /// <param name="band">The tool bars of the band.</param>
    /// <param name="toolBar">The tool bar that is dragged.</param>
    /// <param name="pointRelativeToTray">The pointer position relative to the tray.</param>
    /// <param name="thumbChange">The change of the thumb along the band.</param>
    /// <param name="newPosition">The new position of the tool bar along the band.</param>
    private void MoveTowardTheEnd(List<ToolBar> band, ToolBar toolBar, Point pointRelativeToTray, double thumbChange, double newPosition)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var toolBarIndex = toolBar.BandIndex;
        var toolBarsTotalMaximum = ToolBarsTotalMaximum(band, 0, toolBarIndex - 1);

        // The tool bars before it expand while they are below their largest length.
        if (ScrollDoubleUtil.GreaterThan(toolBarsTotalMaximum, newPosition))
        {
            ExpandToolBars(band, 0, toolBarIndex - 1, thumbChange);
            return;
        }

        if (toolBarIndex < band.Count - 1)
        {
            var next = band[toolBarIndex + 1];
            var pointRelativeToNext = TransformPointToToolBar(next, pointRelativeToTray);

            // The pointer is past the start of the next tool bar: swap places.
            if (ScrollDoubleUtil.GreaterThanOrClose(Along(pointRelativeToNext, horizontal), 0))
            {
                var nextIndex = toolBarIndex + 1;
                SwapToolBars(band, toolBar, next, nextIndex);
                if (nextIndex + 1 == band.Count)
                {
                    toolBar.ClearValue(horizontal ? WidthProperty : HeightProperty);
                }

                return;
            }
        }

        ExpandToolBars(band, 0, toolBarIndex - 1, thumbChange);
    }

    /// <summary>Moves a tool bar into another band, or into a new band before or after the existing ones.</summary>
    /// <param name="toolBar">The tool bar that is dragged.</param>
    /// <param name="currentBand">The band that the tool bar is in.</param>
    /// <param name="hittestBand">The band under the pointer.</param>
    /// <param name="newPosition">The new position of the tool bar along the band.</param>
    private void MoveToAnotherBand(ToolBar toolBar, int currentBand, int hittestBand, double newPosition)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var lengthProperty = horizontal ? WidthProperty : HeightProperty;
        _bandsDirty = true;
        toolBar.Band = hittestBand;
        toolBar.ClearValue(lengthProperty);

        if (hittestBand >= 0 && hittestBand < _bands.Count)
        {
            MoveToolBar(toolBar, hittestBand, newPosition);
        }

        // The band that the tool bar left gets its automatic sizes back.
        var oldBand = _bands[currentBand].ToolBars;
        for (var i = 0; i < oldBand.Count; i++)
        {
            oldBand[i].ClearValue(lengthProperty);
        }
    }

    /// <summary>Gives a tool bar the position in a band that matches a position along the band.</summary>
    /// <param name="toolBar">The tool bar.</param>
    /// <param name="newBandNumber">The band to move to.</param>
    /// <param name="position">The position along the band.</param>
    private void MoveToolBar(ToolBar toolBar, int newBandNumber, double position)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var newBand = _bands[newBandNumber].ToolBars;

        // A position at or before the start puts the tool bar first.
        if (ScrollDoubleUtil.LessThanOrClose(position, 0))
        {
            toolBar.BandIndex = NoBand;
            return;
        }

        var toolBarOffset = 0D;
        var newToolBarIndex = NoBand;
        int i;
        for (i = 0; i < newBand.Count; i++)
        {
            var currentToolBar = newBand[i];
            if (newToolBarIndex != NoBand)
            {
                // After the tool bar is inserted, the positions of the ones behind it increase.
                currentToolBar.BandIndex = i + 1;
                continue;
            }

            var length = horizontal ? currentToolBar.RenderSize.Width : currentToolBar.RenderSize.Height;
            toolBarOffset += length;
            if (!ScrollDoubleUtil.GreaterThan(toolBarOffset, position))
            {
                continue;
            }

            newToolBarIndex = i + 1;
            toolBar.BandIndex = newToolBarIndex;

            // The tool bar that the pointer is over gives up the part behind the pointer.
            var newLength = Math.Max(currentToolBar.MinLength, length - toolBarOffset + position);
            currentToolBar.SetValue(horizontal ? WidthProperty : HeightProperty, newLength);
        }

        if (newToolBarIndex != NoBand)
        {
            return;
        }

        toolBar.BandIndex = i;
    }

    /// <summary>Transforms a point of the tray to the coordinates of one of its tool bars.</summary>
    /// <param name="toolBar">The tool bar.</param>
    /// <param name="point">The point in the coordinates of the tray.</param>
    /// <returns>The point in the coordinates of the tool bar, or the point itself when it cannot be transformed.</returns>
    private Point TransformPointToToolBar(ToolBar toolBar, Point point)
    {
        var transformed = point;
        var transform = TransformToDescendant(toolBar);
        _ = transform?.TryTransform(point, out transformed);
        return transformed;
    }

    /// <summary>Shrinks a range of tool bars, starting with the last, by up to an amount, never below their smallest length.</summary>
    /// <param name="band">The tool bars of the band.</param>
    /// <param name="startIndex">The first position.</param>
    /// <param name="endIndex">The last position.</param>
    /// <param name="shrinkAmount">The amount to shrink by.</param>
    private void ShrinkToolBars(List<ToolBar> band, int startIndex, int endIndex, double shrinkAmount)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var lengthProperty = horizontal ? WidthProperty : HeightProperty;
        for (var i = endIndex; i >= startIndex; i--)
        {
            var toolBar = band[i];
            var length = horizontal ? toolBar.RenderSize.Width : toolBar.RenderSize.Height;
            if (ScrollDoubleUtil.GreaterThanOrClose(length - shrinkAmount, toolBar.MinLength))
            {
                toolBar.SetValue(lengthProperty, length - shrinkAmount);
                break;
            }

            toolBar.SetValue(lengthProperty, toolBar.MinLength);
            shrinkAmount -= length - toolBar.MinLength;
        }
    }

    /// <summary>Expands a range of tool bars, starting with the last, by up to an amount, never above their largest length.</summary>
    /// <param name="band">The tool bars of the band.</param>
    /// <param name="startIndex">The first position.</param>
    /// <param name="endIndex">The last position.</param>
    /// <param name="expandAmount">The amount to expand by.</param>
    private void ExpandToolBars(List<ToolBar> band, int startIndex, int endIndex, double expandAmount)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var lengthProperty = horizontal ? WidthProperty : HeightProperty;
        for (var i = endIndex; i >= startIndex; i--)
        {
            var toolBar = band[i];
            var length = horizontal ? toolBar.RenderSize.Width : toolBar.RenderSize.Height;
            if (ScrollDoubleUtil.LessThanOrClose(length + expandAmount, toolBar.MaxLength))
            {
                toolBar.SetValue(lengthProperty, length + expandAmount);
                break;
            }

            toolBar.SetValue(lengthProperty, toolBar.MaxLength);
            expandAmount -= toolBar.MaxLength - length;
        }
    }
}
