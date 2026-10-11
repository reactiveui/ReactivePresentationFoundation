// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/ToolBarOverflowPanel.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Arranges the items that do not fit in the main bar of a tool bar in rows that wrap at the wrap width.</summary>
public class ToolBarOverflowPanel : Panel
{
    /// <summary>Identifies the WrapWidth dependency property.</summary>
    public static readonly DependencyProperty WrapWidthProperty = DependencyProperty.Register(
        nameof(WrapWidth),
        typeof(double),
        typeof(ToolBarOverflowPanel),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsWrapWidthValid);

    /// <summary>The width at which the rows wrap, which the measure pass computes and the arrange pass uses.</summary>
    private double _wrapWidth;

    /// <summary>The size of the rows, which the measure pass computes.</summary>
    private Size _panelSize;

    /// <summary>Gets or sets the width at which items wrap onto a new row; NaN wraps at the available width.</summary>
    public double WrapWidth
    {
        get => (double)GetValue(WrapWidthProperty)!;
        set => SetValue(WrapWidthProperty, value);
    }

    /// <summary>Gets the tool bar that the panel is part of the template of, or null.</summary>
    private ToolBar? ToolBar => TemplatedParent as ToolBar;

    /// <summary>Gets the panel of the items of the tool bar, or null.</summary>
    private ToolBarPanel? ToolBarPanel => ToolBar?.ToolBarPanel;

    /// <summary>Takes the items that are in the overflow into the children, measures them and wraps them into rows.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The size of the rows.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        _panelSize = default;
        _wrapWidth = double.IsNaN(WrapWidth) ? availableSize.Width : WrapWidth;
        var children = InternalChildren;
        TakeOverflowItems(children);

        // A child that is wider than the wrap width widens it, up to the available width.
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            child.Measure(availableSize);
            _wrapWidth = Math.Max(_wrapWidth, child.DesiredSize.Width);
        }

        _wrapWidth = Math.Min(_wrapWidth, availableSize.Width);
        var currentLine = default(Size);
        for (var i = 0; i < children.Count; i++)
        {
            currentLine = AddToLine(children[i].DesiredSize, currentLine);
        }

        _panelSize = new(Math.Max(currentLine.Width, _panelSize.Width), _panelSize.Height + currentLine.Height);
        return _panelSize;
    }

    /// <summary>Places the rows one below the other.</summary>
    /// <param name="finalSize">The size to arrange in.</param>
    /// <returns>The size of the rows.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var firstInLine = 0;
        var currentLine = default(Size);
        var accumulatedHeight = 0.0;
        _wrapWidth = Math.Min(_wrapWidth, finalSize.Width);
        var children = Children;
        for (var i = 0; i < children.Count; i++)
        {
            var size = children[i].DesiredSize;
            if (ScrollDoubleUtil.GreaterThan(currentLine.Width + size.Width, _wrapWidth))
            {
                // The items of the line that is full are arranged, and the current item starts the next line.
                ArrangeLine(accumulatedHeight, currentLine.Height, firstInLine, i);
                accumulatedHeight += currentLine.Height;
                firstInLine = i;
                currentLine = size;
            }
            else
            {
                currentLine = new(currentLine.Width + size.Width, Math.Max(size.Height, currentLine.Height));
            }
        }

        ArrangeLine(accumulatedHeight, currentLine.Height, firstInLine, children.Count);
        return _panelSize;
    }

    /// <summary>Creates the children collection, whose members belong to the panel only visually while the panel is part of a tool bar template.</summary>
    /// <param name="logicalParent">The logical parent that the collection would give its members.</param>
    /// <returns>The collection.</returns>
    protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent) =>
        new(this, TemplatedParent is null ? logicalParent : null!);

    /// <summary>Gets a value that indicates whether a wrap width is valid.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True for NaN and for a finite width that is not negative.</returns>
    private static bool IsWrapWidthValid(object? value)
    {
        var width = (double)value!;
        return double.IsNaN(width) || (ScrollDoubleUtil.GreaterThanOrClose(width, 0D) && !double.IsPositiveInfinity(width));
    }

    /// <summary>Adds an item to the line that is being measured, or starts a new line for it.</summary>
    /// <param name="size">The desired size of the item.</param>
    /// <param name="currentLine">The size of the line so far.</param>
    /// <returns>The size of the line that the item is in.</returns>
    private Size AddToLine(Size size, Size currentLine)
    {
        if (!ScrollDoubleUtil.GreaterThan(currentLine.Width + size.Width, _wrapWidth))
        {
            return new(currentLine.Width + size.Width, Math.Max(size.Height, currentLine.Height));
        }

        // The item does not fit into the line, so the line is complete.
        _panelSize = new(Math.Max(currentLine.Width, _panelSize.Width), _panelSize.Height + currentLine.Height);
        if (!ScrollDoubleUtil.GreaterThan(size.Width, _wrapWidth))
        {
            return size;
        }

        // An element that is wider than the wrap width has a line of its own.
        _panelSize = new(Math.Max(size.Width, _panelSize.Width), _panelSize.Height + size.Height);
        return default;
    }

    /// <summary>Adds the items of the tool bar that are in the overflow to the children, in the order of the items.</summary>
    /// <param name="children">The children of the panel.</param>
    private void TakeOverflowItems(UIElementCollection children)
    {
        if (ToolBarPanel is not { } toolBarPanel)
        {
            return;
        }

        // The children that were removed from the items are already out of the children, and the order of both lists matters.
        var items = toolBarPanel.GeneratedItemsCollection;
        var childrenIndex = 0;
        for (var i = 0; i < items.Count; i++)
        {
            var child = items[i];
            if (!ToolBar.GetIsOverflowItem(child) || child is Separator)
            {
                continue;
            }

            if (childrenIndex >= children.Count)
            {
                _ = children.Add(child);
            }
            else if (!ReferenceEquals(children[childrenIndex], child))
            {
                children.Insert(childrenIndex, child);
            }

            childrenIndex++;
        }
    }

    /// <summary>Arranges the items of one line.</summary>
    /// <param name="y">The top of the line.</param>
    /// <param name="lineHeight">The height of the line.</param>
    /// <param name="start">The index of the first item of the line.</param>
    /// <param name="end">The index after the last item of the line.</param>
    private void ArrangeLine(double y, double lineHeight, int start, int end)
    {
        var x = 0.0;
        var children = Children;
        for (var i = start; i < end; i++)
        {
            var child = children[i];
            child.Arrange(new(x, y, child.DesiredSize.Width, lineHeight));
            x += child.DesiredSize.Width;
        }
    }
}
