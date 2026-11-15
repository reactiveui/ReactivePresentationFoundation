// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonHelper.cs.
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using MS.Internal;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the navigation by pages of the galleries.</content>
internal static partial class RibbonHelper
{
    /// <summary>Highlights the item of a gallery that is next to an item in a direction, which a combo box does when its keys move through the gallery.</summary>
    /// <param name="focusedElement">The item to move from; null for none.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>True when an item was highlighted.</returns>
    internal static bool NavigateAndHighlightGalleryItem(RibbonGalleryItem focusedElement, FocusNavigationDirection direction)
    {
        if (focusedElement is null || PredictFocus(focusedElement, direction) is not RibbonGalleryItem predictedFocus)
        {
            return false;
        }

        predictedFocus.IsHighlighted = true;
        return true;
    }

    /// <summary>Highlights the item of a gallery that is a page away from an item.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="galleryItem">The item the page starts at; null to start at the first item of the gallery.</param>
    /// <param name="direction">The direction, up or down.</param>
    /// <returns>True when an item was highlighted.</returns>
    internal static bool NavigatePageAndHighlightRibbonGalleryItem(RibbonGallery gallery, RibbonGalleryItem galleryItem, FocusNavigationDirection direction) =>
        NavigatePageAndHighlightRibbonGalleryItem(gallery, galleryItem, direction, out _);

    /// <summary>
    /// Highlights the item of a gallery that is a page away from an item, which is approximated from the largest column width and the largest
    /// row height the items panels measured.
    /// </summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="galleryItem">The item the page starts at; null to start at the first item of the gallery.</param>
    /// <param name="direction">The direction, up or down.</param>
    /// <param name="highlightedGalleryItem">The item that was highlighted.</param>
    /// <returns>True when an item was highlighted.</returns>
    internal static bool NavigatePageAndHighlightRibbonGalleryItem(
        RibbonGallery gallery,
        RibbonGalleryItem galleryItem,
        FocusNavigationDirection direction,
        out RibbonGalleryItem highlightedGalleryItem)
    {
        highlightedGalleryItem = null;
        if (gallery.ItemsHostSite is not RibbonGalleryCategoriesPanel categoriesPanel)
        {
            return false;
        }

        var navigation = new PageNavigation(gallery, direction, categoriesPanel.ViewportWidth, categoriesPanel.ViewportHeight);
        if (!navigation.Run(galleryItem))
        {
            return false;
        }

        highlightedGalleryItem = navigation.Highlighted;
        highlightedGalleryItem.IsHighlighted = true;
        return true;
    }

    /// <summary>Walks the items of a gallery from an item in a direction, counting the height of the rows, until a page of the viewport is passed.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="direction">The direction, up or down.</param>
    /// <param name="viewportWidth">The width of the viewport.</param>
    /// <param name="viewportHeight">The height of the viewport.</param>
    private sealed class PageNavigation(RibbonGallery gallery, FocusNavigationDirection direction, double viewportWidth, double viewportHeight)
    {
        /// <summary>The step through the categories and the items: back when going up, forward when going down.</summary>
        private readonly int _step = direction == FocusNavigationDirection.Up ? -1 : 1;

        /// <summary>The height of the viewport that is left to pass.</summary>
        private double _remainingHeight = viewportHeight;

        /// <summary>The category that was passed last.</summary>
        private RibbonGalleryCategory _previousCategory;

        /// <summary>The item the walk starts at; null once the first category is passed, and for a walk from the edge of a category.</summary>
        private RibbonGalleryItem _anchor;

        /// <summary>Gets the item that ended the walk.</summary>
        public RibbonGalleryItem Highlighted { get; private set; }

        /// <summary>Walks the gallery from an item.</summary>
        /// <param name="start">The item the walk starts at; null for the first item of the gallery.</param>
        /// <returns>True when the walk ended at an item.</returns>
        public bool Run(RibbonGalleryItem start)
        {
            _anchor = start;
            var category = start?.RibbonGalleryCategory;
            if (start is null)
            {
                category = gallery.Items.IsEmpty ? null : gallery.ItemContainerGenerator.ContainerFromIndex(0) as RibbonGalleryCategory;
                _anchor = category?.Items.IsEmpty == false ? category.ItemContainerGenerator.ContainerFromIndex(0) as RibbonGalleryItem : null;
            }

            if (category is null)
            {
                return false;
            }

            var endCategoryIndex = direction == FocusNavigationDirection.Up ? -1 : gallery.Items.Count;
            for (var categoryIndex = gallery.ItemContainerGenerator.IndexFromContainer(category); categoryIndex != endCategoryIndex && Highlighted is null; categoryIndex += _step)
            {
                WalkCategory(categoryIndex, endCategoryIndex);
            }

            return Highlighted is not null;
        }

        /// <summary>Walks the items of a category, if the category is shown.</summary>
        /// <param name="categoryIndex">The index of the category.</param>
        /// <param name="endCategoryIndex">The index the walk through the categories ends at.</param>
        private void WalkCategory(int categoryIndex, int endCategoryIndex)
        {
            // Categories the filter hides are passed over.
            if (gallery.ItemContainerGenerator.ContainerFromIndex(categoryIndex) is not RibbonGalleryCategory { Visibility: Visibility.Visible } category
                || category.ItemsHostSite is not RibbonGalleryItemsPanel itemsPanel)
            {
                return;
            }

            var columnCount = (int)(viewportWidth / itemsPanel.MaxColumnWidth);
            var startItemIndex = GetStartItemIndex(category);
            var endItemIndex = direction == FocusNavigationDirection.Up ? -1 : category.Items.Count;
            if (_previousCategory is not null)
            {
                // The header of the category that is entered takes room too.
                _remainingHeight -= (direction == FocusNavigationDirection.Up ? _previousCategory : category).HeaderPresenter.ActualHeight;
                if (DoubleUtil.LessThanOrClose(_remainingHeight, 0))
                {
                    Highlighted = category.ItemContainerGenerator.ContainerFromIndex(startItemIndex) as RibbonGalleryItem;
                    return;
                }
            }

            var (startColumnIndex, endColumnIndex) = GetFirstRowColumns(category, startItemIndex, columnCount);
            _anchor = null;
            WalkItems(category, itemsPanel, (startItemIndex, endItemIndex), (startColumnIndex, endColumnIndex), columnCount, categoryIndex == endCategoryIndex - _step);
            _previousCategory = category;
        }

        /// <summary>Gets the index of the item a category is walked from.</summary>
        /// <param name="category">The category.</param>
        /// <returns>The index of the anchor item when it is in the category, else the edge of the category the walk enters at.</returns>
        private int GetStartItemIndex(RibbonGalleryCategory category)
        {
            if (_anchor is not null)
            {
                return category.ItemContainerGenerator.IndexFromContainer(_anchor);
            }

            return direction == FocusNavigationDirection.Up ? category.Items.Count - 1 : 0;
        }

        /// <summary>Gets the first and the last column of the row the walk of a category starts in.</summary>
        /// <param name="category">The category.</param>
        /// <param name="startItemIndex">The index of the first item.</param>
        /// <param name="columnCount">The number of columns.</param>
        /// <returns>The column the walk starts at and the column that ends the row.</returns>
        private (int Start, int End) GetFirstRowColumns(RibbonGalleryCategory category, int startItemIndex, int columnCount)
        {
            if (columnCount == 1)
            {
                return (0, 0);
            }

            if (direction == FocusNavigationDirection.Up)
            {
                return ((_anchor is not null ? startItemIndex : category.Items.Count - 1) % columnCount, 0);
            }

            var remainingItems = category.Items.Count;
            return (_anchor is not null ? startItemIndex % columnCount : 0, remainingItems <= columnCount ? remainingItems - 1 : columnCount - 1);
        }

        /// <summary>Walks the items of a category, subtracting the height of each row that is passed.</summary>
        /// <param name="category">The category.</param>
        /// <param name="itemsPanel">The items panel of the category.</param>
        /// <param name="itemRange">The index of the item the walk starts at and the index it ends at.</param>
        /// <param name="columnRange">The column of the first item and the column that ends a row.</param>
        /// <param name="columnCount">The number of columns.</param>
        /// <param name="isLastCategory">Whether the category is the last one of the walk.</param>
        private void WalkItems(
            RibbonGalleryCategory category,
            RibbonGalleryItemsPanel itemsPanel,
            (int Start, int End) itemRange,
            (int Start, int End) columnRange,
            int columnCount,
            bool isLastCategory)
        {
            var (startColumnIndex, endColumnIndex) = columnRange;
            var columnIndex = startColumnIndex;
            for (var itemIndex = itemRange.Start; itemIndex != itemRange.End; itemIndex += _step)
            {
                if (columnIndex != endColumnIndex)
                {
                    columnIndex += _step;
                    continue;
                }

                // The end of a row.
                _remainingHeight -= itemsPanel.MaxRowHeight;
                if (DoubleUtil.LessThanOrClose(_remainingHeight, 0) || (itemIndex == itemRange.End - _step && isLastCategory))
                {
                    // A page was passed, or the edge of the gallery was reached.
                    Highlighted = category.ItemContainerGenerator.ContainerFromIndex(itemIndex) as RibbonGalleryItem;
                    return;
                }

                if (columnCount > 1)
                {
                    (startColumnIndex, endColumnIndex) = GetNextRowColumns(category, itemIndex, columnCount);
                }

                columnIndex = startColumnIndex;
            }
        }

        /// <summary>Gets the first and the last column of the row after a row.</summary>
        /// <param name="category">The category.</param>
        /// <param name="itemIndex">The index of the item that ended the row.</param>
        /// <param name="columnCount">The number of columns.</param>
        /// <returns>The column the row is entered at and the column that ends it.</returns>
        private (int Start, int End) GetNextRowColumns(RibbonGalleryCategory category, int itemIndex, int columnCount)
        {
            if (direction == FocusNavigationDirection.Up)
            {
                return (columnCount - 1, 0);
            }

            var remainingItems = category.Items.Count - itemIndex;
            return (0, remainingItems <= columnCount ? remainingItems - 1 : columnCount - 1);
        }
    }
}
