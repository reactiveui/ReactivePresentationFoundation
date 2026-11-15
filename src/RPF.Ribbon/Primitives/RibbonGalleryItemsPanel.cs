// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonGalleryItemsPanel.cs.
using System.Diagnostics.CodeAnalysis;
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Arranges the items of a gallery category in rows of columns of one width, as many columns as fit.</summary>
[SuppressMessage("Design", "SST1436", Justification = "WPF declares this type without public members.")]
public class RibbonGalleryItemsPanel : Panel
{
    /// <summary>The category this panel was the host of the items of when it became the host, which the panel withdraws from when it stops being the host.</summary>
    private RibbonGalleryCategory _owner;

    /// <summary>The width of the widest item of the category, which is the width of every column unless the gallery shares one.</summary>
    private double _maxColumnWidth;

    /// <summary>The width the columns of the category are arranged with when they stretch to fill the width.</summary>
    private double _arrangeWidth;

    /// <summary>The height of the highest row, which a page is counted in.</summary>
    private double _maxRowHeight;

    /// <summary>Whether the width the columns are arranged with is still the one calculated for the widest item.</summary>
    private bool _isArrangeWidthValid;

    /// <summary>Gets the width of the widest item of the category.</summary>
    internal double MaxColumnWidth
    {
        get => _maxColumnWidth;
        private set
        {
            var isUnchanged = DoubleUtil.AreClose(_maxColumnWidth, value);
            _maxColumnWidth = value;
            _isArrangeWidthValid &= isUnchanged;
        }
    }

    /// <summary>Gets the height of the highest row.</summary>
    internal double MaxRowHeight => _maxRowHeight;

    /// <summary>Gets the category this panel hosts the items of.</summary>
    private RibbonGalleryCategory Category => ItemsControl.GetItemsOwner(this) as RibbonGalleryCategory;

    /// <summary>Gets the gallery the category is in.</summary>
    private RibbonGallery Gallery => Category?.RibbonGallery;

    /// <summary>Gets a value indicating whether the columns are shared by the whole gallery; they are unless the category is a scope of its own.</summary>
    private bool SharedColumnSizeScopeAtGalleryLevel => Category is not { IsSharedColumnSizeScope: true };

    /// <summary>Tells the category that owns the items which panel hosts them.</summary>
    /// <param name="oldIsItemsHost">Whether the panel was the host.</param>
    /// <param name="newIsItemsHost">Whether the panel is the host.</param>
    protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
        base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);
        if (newIsItemsHost)
        {
            _owner = ItemsControl.GetItemsOwner(this) as RibbonGalleryCategory;
            _owner?.ItemsHostSite = this;
            return;
        }

        if (_owner is not null && ReferenceEquals(_owner.ItemsHostSite, this))
        {
            _owner.ItemsHostSite = null;
        }

        _owner = null;
    }

    /// <summary>Measures the items without limit, then counts the columns that fit.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size of the columns of the items.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        // Every item is measured without limit, which gives the width of a column. The columns that fit the width then
        // decide the rows, and the rows the height.
        var children = InternalChildren;
        var panelSize = default(Size);
        var parentGallery = Gallery;
        var maxColumnWidth = parentGallery is { IsMaxColumnWidthValid: true } ? GetMaxColumnWidth() : 0.0;
        var (columnWidth, maxItemHeight, sumItemHeight) = MeasureChildren(children, maxColumnWidth);

        // Without a child that has a width the panel needs no space.
        if (columnWidth == 0.0)
        {
            return panelSize;
        }

        SetMaxColumnWidth(columnWidth);
        columnWidth = GetMaxColumnWidth();
        AddScrollDeltaInfo(sumItemHeight, children.Count);
        int columnCount;
        if (IsAutoLayoutPass())
        {
            columnCount = GetMinColumnCount();
            panelSize.Height = maxItemHeight;
        }
        else
        {
            columnCount = CountColumns(availableSize.Width, columnWidth, children.Count);
            panelSize.Height = MeasureRows(children, columnCount);
        }

        panelSize.Width = columnCount * columnWidth;
        return panelSize;
    }

    /// <summary>Arranges the items in rows of columns of one width.</summary>
    /// <param name="finalSize">The space assigned to the panel.</param>
    /// <returns>The size the panel uses.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        // The columns have the width measuring found, or the width that stretches them over the panel when the gallery or category asks for it.
        var arrangeWidth = GetColumnWidthForArrange();
        if (arrangeWidth == 0.0)
        {
            return finalSize;
        }

        var finalColumnCount = Math.Max(GetMinColumnCount(), Math.Min((int)(finalSize.Width / arrangeWidth), GetMaxColumnCount()));
        if (finalColumnCount == 0)
        {
            return finalSize;
        }

        var children = InternalChildren;
        var rowStartHeight = 0.0;
        var rowStartIndex = 0;
        var maxRowHeight = 0.0;
        for (var index = 0; index < children.Count; index++)
        {
            maxRowHeight = Math.Max(maxRowHeight, children[index].DesiredSize.Height);
            if ((index + 1) % finalColumnCount != 0 && index != children.Count - 1)
            {
                continue;
            }

            ArrangeRow(children, rowStartIndex, index, rowStartHeight, arrangeWidth, maxRowHeight);
            rowStartHeight += maxRowHeight;
            maxRowHeight = 0;
            rowStartIndex = index + 1;
        }

        return finalSize;
    }

    /// <summary>Arranges the items of a row, one column each.</summary>
    /// <param name="children">The items.</param>
    /// <param name="first">The index of the first item of the row.</param>
    /// <param name="last">The index of the last item of the row.</param>
    /// <param name="top">The top of the row.</param>
    /// <param name="columnWidth">The width of a column.</param>
    /// <param name="rowHeight">The height of the row.</param>
    private static void ArrangeRow(UIElementCollection children, int first, int last, double top, double columnWidth, double rowHeight)
    {
        var left = 0.0;
        for (var index = first; index <= last; index++)
        {
            children[index].Arrange(new(left, top, columnWidth, rowHeight));
            left += columnWidth;
        }
    }

    /// <summary>Keeps a number of columns between a smallest and a largest number.</summary>
    /// <param name="count">The number.</param>
    /// <param name="minColumnCount">The smallest number.</param>
    /// <param name="maxColumnCount">The largest number.</param>
    /// <returns>The number, or the limit it is beyond.</returns>
    private static int ClampColumnCount(int count, int minColumnCount, int maxColumnCount) => Math.Min(Math.Max(minColumnCount, count), maxColumnCount);

    /// <summary>Measures the items without limit.</summary>
    /// <param name="children">The items.</param>
    /// <param name="initialColumnWidth">The width of a column the gallery already has.</param>
    /// <returns>The width of the widest item, the height of the highest and the sum of the heights.</returns>
    private static (double MaxWidth, double MaxHeight, double SumHeight) MeasureChildren(UIElementCollection children, double initialColumnWidth)
    {
        var childConstraint = new Size(double.PositiveInfinity, double.PositiveInfinity);
        var maxWidth = initialColumnWidth;
        var maxHeight = 0.0;
        var sumHeight = 0.0;
        for (var index = 0; index < children.Count; index++)
        {
            var child = children[index];
            child.Measure(childConstraint);
            var childSize = child.DesiredSize;
            maxWidth = Math.Max(maxWidth, childSize.Width);
            maxHeight = Math.Max(maxHeight, childSize.Height);
            sumHeight += childSize.Height;
        }

        return (maxWidth, maxHeight, sumHeight);
    }

    /// <summary>Tells whether a star layout manager above is measuring the items without the space left over, to learn what they need.</summary>
    /// <returns>True when a manager is above and is not in its star layout pass.</returns>
    private bool IsAutoLayoutPass() =>
        Gallery?.ItemsHostSite is RibbonGalleryCategoriesPanel categoriesPanel
        && ((IContainsStarLayoutManager)categoriesPanel).StarLayoutManager is { } manager
        && !manager.IsStarLayoutPass;

    /// <summary>Gives the category the number and the height of the items, from which the panel above calculates the delta of a line of scrolling.</summary>
    /// <param name="sumOfHeight">The sum of the heights of the items.</param>
    /// <param name="childrenCount">The number of items.</param>
    private void AddScrollDeltaInfo(double sumOfHeight, int childrenCount)
    {
        if (Category is not { } category)
        {
            return;
        }

        category.AverageItemHeightInfo.Count = childrenCount;
        category.AverageItemHeightInfo.CumulativeHeight = sumOfHeight;
    }

    /// <summary>Gets the smallest number of columns.</summary>
    /// <returns>The number the category asks for; one without category.</returns>
    private int GetMinColumnCount() => Category?.MinColumnCount ?? 1;

    /// <summary>Gets the largest number of columns.</summary>
    /// <returns>The number the category asks for; no limit without category.</returns>
    private int GetMaxColumnCount() => Category?.MaxColumnCount ?? int.MaxValue;

    /// <summary>Gets the width of a column: the one the gallery shares, or the one of the category when it is a scope of its own.</summary>
    /// <returns>The width.</returns>
    private double GetMaxColumnWidth() => Gallery is { } gallery && SharedColumnSizeScopeAtGalleryLevel ? gallery.MaxColumnWidth : _maxColumnWidth;

    /// <summary>Keeps the width of the widest item, in the gallery too when it shares the width of the columns.</summary>
    /// <param name="value">The width.</param>
    private void SetMaxColumnWidth(double value)
    {
        MaxColumnWidth = value;
        if (Gallery is not { } gallery || !SharedColumnSizeScopeAtGalleryLevel)
        {
            return;
        }

        if (gallery.MaxColumnWidth >= value && gallery.IsMaxColumnWidthValid)
        {
            return;
        }

        gallery.MaxColumnWidth = value;
        gallery.IsMaxColumnWidthValid = true;
    }

    /// <summary>Gets the width the columns are stretched to: the one of the gallery or of the category.</summary>
    /// <returns>The width.</returns>
    private double GetArrangeWidth() => Gallery is { } gallery && SharedColumnSizeScopeAtGalleryLevel ? gallery.ArrangeWidth : _arrangeWidth;

    /// <summary>Keeps the width the columns are stretched to, in the gallery when it shares the width of the columns.</summary>
    /// <param name="value">The width.</param>
    private void SetArrangeWidth(double value)
    {
        _arrangeWidth = value;
        if (Gallery is not { } gallery || !SharedColumnSizeScopeAtGalleryLevel)
        {
            return;
        }

        gallery.ArrangeWidth = value;
        gallery.IsArrangeWidthValid = true;
    }

    /// <summary>Counts the columns that fit a width, between the smallest and the largest number of the category.</summary>
    /// <param name="availableWidth">The width.</param>
    /// <param name="maxColumnWidth">The width of a column.</param>
    /// <param name="childrenCount">The number of items.</param>
    /// <returns>The number of columns.</returns>
    private int CountColumns(double availableWidth, double maxColumnWidth, int childrenCount)
    {
        var minColumnCount = GetMinColumnCount();
        var maxColumnCount = GetMaxColumnCount();
        if (double.IsInfinity(availableWidth))
        {
            return Math.Max(minColumnCount, Math.Min(childrenCount, maxColumnCount));
        }

        var columnCount = ClampColumnCount(Math.Min((int)(availableWidth / maxColumnWidth), childrenCount), minColumnCount, maxColumnCount);
        var category = Category;
        var gallery = Gallery;
        if (gallery is null || category is null)
        {
            return columnCount;
        }

        if (SharedColumnSizeScopeAtGalleryLevel)
        {
            return gallery.ColumnsStretchToFill ? CountStretchedColumns(availableWidth, maxColumnWidth, childrenCount, columnCount, gallery.IsArrangeWidthValid) : columnCount;
        }

        return category.ColumnsStretchToFill ? CountStretchedColumns(availableWidth, maxColumnWidth, childrenCount, columnCount, _isArrangeWidthValid) : columnCount;
    }

    /// <summary>Counts the columns of a gallery or category whose columns stretch, and calculates the width they are stretched to if that is not known yet.</summary>
    /// <param name="availableWidth">The width.</param>
    /// <param name="maxColumnWidth">The width of the widest item.</param>
    /// <param name="childrenCount">The number of items.</param>
    /// <param name="fittingColumnCount">The number of columns of the width of the widest item.</param>
    /// <param name="isArrangeWidthValid">Whether the width the columns are stretched to is known.</param>
    /// <returns>The number of columns.</returns>
    private int CountStretchedColumns(double availableWidth, double maxColumnWidth, int childrenCount, int fittingColumnCount, bool isArrangeWidthValid)
    {
        var minColumnCount = GetMinColumnCount();
        var maxColumnCount = GetMaxColumnCount();
        if (isArrangeWidthValid)
        {
            // Once the width is known it decides the number of columns.
            return ClampColumnCount(Math.Min((int)(availableWidth / GetArrangeWidth()), childrenCount), minColumnCount, maxColumnCount);
        }

        // The width is such that the columns that fit take all of the width.
        SetArrangeWidth(Math.Max(availableWidth / fittingColumnCount, maxColumnWidth));
        _isArrangeWidthValid = !SharedColumnSizeScopeAtGalleryLevel || _isArrangeWidthValid;
        return fittingColumnCount;
    }

    /// <summary>Measures the height of the rows and keeps the height of the highest one.</summary>
    /// <param name="children">The items.</param>
    /// <param name="columnCount">The number of columns.</param>
    /// <returns>The sum of the heights of the rows.</returns>
    private double MeasureRows(UIElementCollection children, int columnCount)
    {
        var height = 0.0;
        var maxRowHeight = 0.0;
        for (var index = 0; index < children.Count; index++)
        {
            maxRowHeight = Math.Max(maxRowHeight, children[index].DesiredSize.Height);
            if ((index + 1) % columnCount != 0 && index != children.Count - 1)
            {
                continue;
            }

            height += maxRowHeight;

            // The height of a row is what a page down moves by.
            _maxRowHeight = maxRowHeight;
            maxRowHeight = 0;
        }

        return height;
    }

    /// <summary>Gets the width the items are arranged with.</summary>
    /// <returns>The width of a column of the gallery or the category when they stretch, else the width of the widest item; zero without a category.</returns>
    private double GetColumnWidthForArrange()
    {
        var gallery = Gallery;
        var category = Category;
        if (gallery is null || category is null)
        {
            return 0.0;
        }

        if (SharedColumnSizeScopeAtGalleryLevel && gallery.ColumnsStretchToFill)
        {
            return GetArrangeWidth();
        }

        return category.IsSharedColumnSizeScope && category.ColumnsStretchToFill ? _arrangeWidth : GetMaxColumnWidth();
    }
}
