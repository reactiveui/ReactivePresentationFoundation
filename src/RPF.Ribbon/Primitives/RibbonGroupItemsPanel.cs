// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonGroupItemsPanel.cs.
using MS.Internal;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Lays out the controls of a ribbon group in columns and shares the width left over among the columns that hold star sized controls.</summary>
public class RibbonGroupItemsPanel : Panel, IProvideStarLayoutInfo, IContainsStarLayoutManager
{
    /// <summary>The share each column with star sized controls asks for, in the order of the columns.</summary>
    private readonly List<StarLayoutInfo> _starLayoutCombinations = [];

    /// <summary>The index in <see cref="_starLayoutCombinations"/> of the column each star sized child is in, by child index.</summary>
    private readonly Dictionary<int, int> _childIndexToStarLayoutIndexMap = [];

    /// <summary>Initializes a new instance of the <see cref="RibbonGroupItemsPanel"/> class.</summary>
    public RibbonGroupItemsPanel() => Unloaded += OnRibbonGroupItemsPanelUnloaded;

    /// <summary>Gets the share each column with star sized controls asks for, and the width it was given.</summary>
    public IEnumerable<StarLayoutInfo> StarLayoutCombinations => _starLayoutCombinations;

    /// <summary>
    /// Gets the control whose items the panel hosts, usually the ribbon group: the element a star layout manager measures with the width it allocated.
    /// WPF finds it through the templated parent of the items presenter; the host panel of RPF has none, so the owner of the items is used.
    /// </summary>
    public UIElement TargetElement => ItemsControl.GetItemsOwner(this);

    /// <summary>Gets or sets the star layout manager the panel is registered with.</summary>
    ISupportStarLayout IContainsStarLayoutManager.StarLayoutManager { get; set; }

    /// <summary>Asks the star layout manager to measure again once the widths of the star sized columns are allocated.</summary>
    public void OnStarSizeAllocationCompleted() => TreeHelper.InvalidateMeasureForVisualAncestorPath(this, RibbonHelper.IsISupportStarLayout);

    /// <summary>Asks the star layout manager to start a layout pass when it is not in one.</summary>
    public void OnInitializeLayout()
    {
        var manager = ((IContainsStarLayoutManager)this).StarLayoutManager;
        if (manager is not { IsStarLayoutPass: false })
        {
            return;
        }

        TreeHelper.InvalidateMeasureForVisualAncestorPath(this, RibbonHelper.IsISupportStarLayout);
    }

    /// <summary>Measures the controls column by column, or, in the star layout pass of the manager, with the width allocated to their columns.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the panel needs.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        RibbonHelper.InitializeStarLayoutManager(this);
        var manager = ((IContainsStarLayoutManager)this).StarLayoutManager;
        return manager is { IsStarLayoutPass: true } ? StarMeasurePass(availableSize) : NonStarPassMeasure(availableSize);
    }

    /// <summary>Arranges the controls from top to bottom in columns, a new column starting when the next control does not fit under the previous ones.</summary>
    /// <param name="finalSize">The space assigned to the panel.</param>
    /// <returns>The size the panel uses.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = InternalChildren;
        var remainingHeightInColumn = finalSize.Height;
        var columnWidth = 0.0;
        var currentX = 0.0;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            var childDesiredSize = child.DesiredSize;
            if (DoubleUtil.GreaterThan(childDesiredSize.Height, remainingHeightInColumn))
            {
                currentX += columnWidth;
                columnWidth = childDesiredSize.Width;
                if (IsStarChild(child) && TryGetStarLayoutInfo(i, out var starLayoutInfo))
                {
                    columnWidth = starLayoutInfo.AllocatedStarWidth;
                }

                child.Arrange(new(currentX, 0.0, columnWidth, childDesiredSize.Height));
                remainingHeightInColumn = Math.Max(0.0, finalSize.Height - childDesiredSize.Height);
                continue;
            }

            var arrangeWidth = GetArrangeWidth(child, i);
            columnWidth = Math.Max(columnWidth, arrangeWidth);
            child.Arrange(new(currentX, finalSize.Height - remainingHeightInColumn, arrangeWidth, childDesiredSize.Height));
            remainingHeightInColumn -= childDesiredSize.Height;
        }

        return finalSize;
    }

    /// <summary>Determines whether a child can take the width allocated to its column: a control whose content is aligned left or right keeps its desired width.</summary>
    /// <param name="child">The child.</param>
    /// <returns>Whether the child can stretch.</returns>
    private static bool CanChildStretch(UIElement child)
    {
        if (child is not RibbonControl { ContentChild: { } contentChild })
        {
            return true;
        }

        var alignment = (HorizontalAlignment)contentChild.GetValue(HorizontalAlignmentProperty);
        return alignment is not (HorizontalAlignment.Left or HorizontalAlignment.Right);
    }

    /// <summary>Determines whether a child asks for a share of the width left over.</summary>
    /// <param name="child">The child.</param>
    /// <returns>Whether the width of the size definition of the child is a star.</returns>
    private static bool IsStarChild(UIElement child) => IsStarChild(child, out _);

    /// <summary>Determines whether a child asks for a share of the width left over, and how large the share is.</summary>
    /// <param name="child">The child.</param>
    /// <param name="weight">The share, zero for a child without a star width.</param>
    /// <returns>Whether the width of the size definition of the child is a star.</returns>
    private static bool IsStarChild(UIElement child, out double weight)
    {
        weight = 0.0;
        var controlDef = RibbonControlService.GetControlSizeDefinition(child);
        if (controlDef is null)
        {
            return false;
        }

        weight = controlDef.Width.Value;
        return controlDef.Width.IsStar;
    }

    /// <summary>Gets the smallest width of a star sized child and raises the largest width its column may take.</summary>
    /// <param name="child">The child.</param>
    /// <param name="column">The column, whose largest width is raised for this child.</param>
    /// <returns>The smallest width of the child.</returns>
    private static double GetStarChildMinWidth(FrameworkElement child, ColumnMeasure column)
    {
        if (child is null)
        {
            return 0.0;
        }

        // A child that cannot stretch takes no more than the width it needs.
        column.MaxStarWidth = Math.Max(column.MaxStarWidth, CanChildStretch(child) ? child.MaxWidth : Math.Min(child.MaxWidth, child.DesiredSize.Width));
        return child.MinWidth;
    }

    /// <summary>Adds an item to a list, creating the list first when there is none.</summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="item">The item.</param>
    /// <param name="list">The list, or null.</param>
    private static void AddItemToList<T>(T item, ref List<T> list) => (list ??= []).Add(item);

    /// <summary>Starts a column with a child that did not fit under the previous ones.</summary>
    /// <param name="child">The child.</param>
    /// <param name="index">The index of the child.</param>
    /// <param name="column">The column state.</param>
    /// <param name="starChildIndices">The star sized children of the column.</param>
    private static void StartColumn(UIElement child, int index, ColumnMeasure column, List<int> starChildIndices)
    {
        column.StarWeight = 0.0;
        column.Height = child.DesiredSize.Height;
        if (IsStarChild(child, out var currentWeight))
        {
            starChildIndices.Add(index);
            column.StarWeight += currentWeight;
            column.MaxStarWidth = 0.0;
            column.Width = GetStarChildMinWidth(child as FrameworkElement, column);
            return;
        }

        column.Width = child.DesiredSize.Width;
        column.MaxStarWidth = column.Width;
    }

    /// <summary>Adds a child to the current column.</summary>
    /// <param name="child">The child.</param>
    /// <param name="index">The index of the child.</param>
    /// <param name="column">The column state.</param>
    /// <param name="starChildIndices">The star sized children of the column.</param>
    private static void AddToColumn(UIElement child, int index, ColumnMeasure column, List<int> starChildIndices)
    {
        column.Height += child.DesiredSize.Height;
        if (IsStarChild(child, out var currentWeight))
        {
            column.StarWeight += currentWeight;
            starChildIndices.Add(index);
            column.Width = Math.Max(column.Width, GetStarChildMinWidth(child as FrameworkElement, column));
            return;
        }

        column.Width = Math.Max(column.Width, child.DesiredSize.Width);
        column.MaxStarWidth = Math.Max(column.MaxStarWidth, column.Width);
    }

    /// <summary>Withdraws the panel from its star layout manager when it leaves the tree.</summary>
    /// <param name="sender">The panel.</param>
    /// <param name="e">The event data.</param>
    private void OnRibbonGroupItemsPanelUnloaded(object sender, RoutedEventArgs e)
    {
        var container = (IContainsStarLayoutManager)this;
        container.StarLayoutManager?.UnregisterStarLayoutProvider(this);
        container.StarLayoutManager = null;
    }

    /// <summary>Finds the share of the column of a star sized child.</summary>
    /// <param name="childIndex">The index of the child.</param>
    /// <param name="starLayoutInfo">The share of its column.</param>
    /// <returns>Whether the child is in a column that has one.</returns>
    private bool TryGetStarLayoutInfo(int childIndex, out StarLayoutInfo starLayoutInfo)
    {
        if (_childIndexToStarLayoutIndexMap.TryGetValue(childIndex, out var starLayoutIndex) && starLayoutIndex < _starLayoutCombinations.Count)
        {
            starLayoutInfo = _starLayoutCombinations[starLayoutIndex];
            return true;
        }

        starLayoutInfo = null;
        return false;
    }

    /// <summary>Gets the width a child is arranged with in the column it is in.</summary>
    /// <param name="child">The child.</param>
    /// <param name="childIndex">The index of the child.</param>
    /// <returns>The width allocated to the column for a star sized child that can stretch, else the desired width.</returns>
    private double GetArrangeWidth(UIElement child, int childIndex) =>
        IsStarChild(child) && TryGetStarLayoutInfo(childIndex, out var starLayoutInfo) && CanChildStretch(child)
            ? starLayoutInfo.AllocatedStarWidth
            : child.DesiredSize.Width;

    /// <summary>Records the share a finished column of star sized children asks for and measures those children with its smallest width.</summary>
    /// <param name="constraint">The space available to the panel.</param>
    /// <param name="column">The finished column.</param>
    /// <param name="starChildIndices">The indices of the star sized children of the column, emptied afterwards.</param>
    private void CreateStarLayoutCombination(Size constraint, ColumnMeasure column, List<int> starChildIndices)
    {
        if (starChildIndices.Count == 0)
        {
            return;
        }

        var starLayoutInfo = new StarLayoutInfo
        {
            RequestedStarMinWidth = column.Width,
            RequestedStarMaxWidth = column.MaxStarWidth,
            RequestedStarWeight = column.StarWeight,
        };
        _starLayoutCombinations.Add(starLayoutInfo);

        var children = InternalChildren;
        var starLayoutIndex = _starLayoutCombinations.Count - 1;
        foreach (var starChildIndex in starChildIndices)
        {
            _childIndexToStarLayoutIndexMap[starChildIndex] = starLayoutIndex;
            children[starChildIndex].Measure(new(starLayoutInfo.RequestedStarMinWidth, constraint.Height));
        }

        starChildIndices.Clear();
    }

    /// <summary>Measures the children column by column and records the share of each column that holds star sized children.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the columns need.</returns>
    private Size NonStarPassMeasure(Size availableSize)
    {
        var children = InternalChildren;
        var desiredWidth = 0.0;
        var desiredHeight = 0.0;
        var column = new ColumnMeasure();
        List<int> starChildIndices = [];

        _starLayoutCombinations.Clear();
        _childIndexToStarLayoutIndexMap.Clear();

        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            child.Measure(availableSize);
            if (!DoubleUtil.GreaterThan(column.Height + child.DesiredSize.Height, availableSize.Height))
            {
                AddToColumn(child, i, column, starChildIndices);
                continue;
            }

            // Switching to the next column creates the share of the previous one.
            CreateStarLayoutCombination(availableSize, column, starChildIndices);
            desiredHeight = Math.Min(Math.Max(desiredHeight, column.Height), availableSize.Height);
            desiredWidth += column.Width;
            StartColumn(child, i, column, starChildIndices);
        }

        desiredWidth += column.Width;
        desiredHeight = Math.Min(Math.Max(desiredHeight, column.Height), availableSize.Height);
        CreateStarLayoutCombination(availableSize, column, starChildIndices);
        return new(desiredWidth, desiredHeight);
    }

    /// <summary>Measures the star sized children with the width allocated to their columns and widens the desired size by what the columns got.</summary>
    /// <param name="availableSize">The space available to the panel.</param>
    /// <returns>The size the panel needs.</returns>
    private Size StarMeasurePass(Size availableSize)
    {
        var originalDesiredSize = DesiredSize;
        var children = InternalChildren;
        for (var i = 0; i < children.Count; i++)
        {
            if (IsStarChild(children[i]) && TryGetStarLayoutInfo(i, out var starLayoutInfo))
            {
                children[i].Measure(new(starLayoutInfo.AllocatedStarWidth, availableSize.Height));
            }
        }

        var desiredWidth = originalDesiredSize.Width;
        AdjustDesiredWidthForStars(children, ref desiredWidth);
        return new(desiredWidth, originalDesiredSize.Height);
    }

    /// <summary>Adjusts the desired width for the star sized children by the width their columns were allocated.</summary>
    /// <param name="children">The children.</param>
    /// <param name="desiredWidth">The desired width, adjusted.</param>
    private void AdjustDesiredWidthForStars(UIElementCollection children, ref double desiredWidth)
    {
        var oldStarLayoutIndex = -1;
        List<int> columnStarChildren = null;
        for (var i = 0; i < children.Count; i++)
        {
            if (!IsStarChild(children[i]) || !_childIndexToStarLayoutIndexMap.TryGetValue(i, out var starLayoutIndex))
            {
                continue;
            }

            // The star children of a column share one index.
            if (starLayoutIndex == oldStarLayoutIndex)
            {
                AddItemToList(i, ref columnStarChildren);
                continue;
            }

            AdjustDesiredWidthForStarColumn(children, columnStarChildren, oldStarLayoutIndex, ref desiredWidth);
            if (oldStarLayoutIndex == -1)
            {
                AddItemToList(i, ref columnStarChildren);
            }

            oldStarLayoutIndex = starLayoutIndex;
        }

        AdjustDesiredWidthForStarColumn(children, columnStarChildren, oldStarLayoutIndex, ref desiredWidth);
    }

    /// <summary>Adjusts the desired width for the star sized children of one column.</summary>
    /// <param name="children">The children.</param>
    /// <param name="columnStarChildren">The indices of the star sized children of the column, emptied afterwards.</param>
    /// <param name="starLayoutIndex">The index of the share of the column.</param>
    /// <param name="desiredWidth">The desired width, adjusted.</param>
    private void AdjustDesiredWidthForStarColumn(UIElementCollection children, List<int> columnStarChildren, int starLayoutIndex, ref double desiredWidth)
    {
        if (columnStarChildren is null || columnStarChildren.Count == 0 || starLayoutIndex < 0)
        {
            return;
        }

        var foundStretchableStar = false;
        var columnDesiredWidth = 0.0;
        foreach (var columnChildIndex in columnStarChildren)
        {
            var child = children[columnChildIndex];
            if (CanChildStretch(child))
            {
                foundStretchableStar = true;
                break;
            }

            columnDesiredWidth = Math.Max(columnDesiredWidth, child.DesiredSize.Width);
        }

        var starLayoutInfo = _starLayoutCombinations[starLayoutIndex];

        // A control that stretches takes the allocated width; otherwise the column is as wide as its widest control.
        desiredWidth += foundStretchableStar
            ? starLayoutInfo.AllocatedStarWidth - starLayoutInfo.RequestedStarMinWidth
            : Math.Max(columnDesiredWidth - starLayoutInfo.RequestedStarMinWidth, 0.0);
        columnStarChildren.Clear();
    }

    /// <summary>Holds the state of the column the measure pass is filling.</summary>
    private sealed class ColumnMeasure
    {
        /// <summary>Gets or sets the width of the column.</summary>
        public double Width { get; set; }

        /// <summary>Gets or sets the height used so far in the column.</summary>
        public double Height { get; set; }

        /// <summary>Gets or sets the sum of the shares of the star sized children.</summary>
        public double StarWeight { get; set; }

        /// <summary>Gets or sets the largest width the star sized children of the column may take.</summary>
        public double MaxStarWidth { get; set; }
    }
}
