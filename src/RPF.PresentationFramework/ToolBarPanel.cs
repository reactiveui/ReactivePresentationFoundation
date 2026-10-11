// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/ToolBarPanel.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Arranges the items of a tool bar in a stack along the tool bar orientation and moves the items that do not fit to the overflow.</summary>
public class ToolBarPanel : StackPanel
{
    /// <summary>The containers of the items of the tool bar in the order of the items, wherever they are placed.</summary>
    private readonly List<UIElement> _generatedItems = [];

    /// <summary>Gets the shortest length of the panel along its orientation, which it has when every item that can overflow does.</summary>
    internal double MinLength { get; private set; }

    /// <summary>Gets the longest length of the panel along its orientation, which it has when no item overflows.</summary>
    internal double MaxLength { get; private set; }

    /// <summary>Gets the containers of the items in the order of the items, as of the last measure.</summary>
    internal List<UIElement> GeneratedItemsCollection => _generatedItems;

    /// <summary>Gets the tool bar that the panel is part of the template of, or null.</summary>
    private ToolBar? ToolBar => TemplatedParent as ToolBar;

    /// <summary>Gets the overflow panel of the tool bar, or null.</summary>
    private ToolBarOverflowPanel? ToolBarOverflowPanel => ToolBar?.ToolBarOverflowPanel;

    /// <summary>Takes the items back from the overflow panel before the generated children change.</summary>
    internal override void OnGeneratedItemsChanging()
    {
        if (ToolBarOverflowPanel is not { } overflowPanel)
        {
            return;
        }

        var children = InternalChildren;
        var overflowChildren = overflowPanel.Children;
        while (overflowChildren.Count > 0)
        {
            var child = overflowChildren[^1];
            overflowChildren.RemoveAt(overflowChildren.Count - 1);
            ToolBar.SetIsOverflowItem(child, false);
            _ = children.AddInternal(child);
        }

        overflowPanel.InvalidateMeasure();
    }

    /// <summary>Measures the items that stay in the main bar and moves the other items to the overflow.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (!IsItemsHost)
        {
            return base.MeasureOverride(availableSize);
        }

        var horizontal = Orientation == Orientation.Horizontal;
        var pass = new MeasurePass(horizontal, horizontal ? availableSize.Width : availableSize.Height)
        {
            Constraint = horizontal ? new(double.PositiveInfinity, availableSize.Height) : new(availableSize.Width, double.PositiveInfinity),
        };
        CollectGeneratedItems();
        var desiredSize = default(Size);

        // The first pass measures the items that are always or never in the overflow, so the desired size is the shortest size of the tool bar.
        var hasAlwaysOverflowItems = MeasureGeneratedItems(false, ref pass, ref desiredSize);
        MinLength = horizontal ? desiredSize.Width : desiredSize.Height;

        // The second pass measures the items that overflow as needed, and places them where they fit.
        var hasAsNeededOverflowItems = MeasureGeneratedItems(true, ref pass, ref desiredSize);

        // The desired size and the extent of the overflowing items make up the longest size of the tool bar.
        MaxLength = (horizontal ? desiredSize.Width : desiredSize.Height) + pass.OverflowExtent;
        ToolBar?.SetValue(ToolBar.HasOverflowItemsPropertyKey, hasAlwaysOverflowItems || hasAsNeededOverflowItems);
        return desiredSize;
    }

    /// <summary>Arranges the items of the main bar one after the other.</summary>
    /// <param name="finalSize">The size to arrange in.</param>
    /// <returns>The size that was used.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = InternalChildren;
        var horizontal = Orientation == Orientation.Horizontal;
        var childRect = new Rect(finalSize);
        var previousChildSize = 0.0;
        for (int i = 0, count = children.Count; i < count; ++i)
        {
            var child = children[i];
            if (horizontal)
            {
                childRect.X += previousChildSize;
                previousChildSize = child.DesiredSize.Width;
                childRect.Width = previousChildSize;
                childRect.Height = Math.Max(finalSize.Height, child.DesiredSize.Height);
            }
            else
            {
                childRect.Y += previousChildSize;
                previousChildSize = child.DesiredSize.Height;
                childRect.Height = previousChildSize;
                childRect.Width = Math.Max(finalSize.Width, child.DesiredSize.Width);
            }

            child.Arrange(childRect);
        }

        return finalSize;
    }

    /// <summary>Fills the list of the containers of the items from the generator of the tool bar.</summary>
    private void CollectGeneratedItems()
    {
        _generatedItems.Clear();
        if (ItemsControl.GetItemsOwner(this) is not { } owner)
        {
            return;
        }

        var generator = owner.ItemContainerGenerator;
        for (int i = 0, count = owner.Items.Count; i < count; i++)
        {
            if (generator.ContainerFromIndex(i) is UIElement container)
            {
                _generatedItems.Add(container);
            }
        }
    }

    /// <summary>Measures the items of one pass, and places them in the main bar or the overflow.</summary>
    /// <param name="asNeededPass">True for the pass of the items that overflow as needed, false for the pass of the other items.</param>
    /// <param name="pass">The state of the measure, which the pass updates.</param>
    /// <param name="panelDesiredSize">The desired size of the main bar, which the pass grows.</param>
    /// <returns>True when an item of the pass is in the overflow.</returns>
    private bool MeasureGeneratedItems(bool asNeededPass, ref MeasurePass pass, ref Size panelDesiredSize)
    {
        var children = InternalChildren;
        pass.BeginPass(children.Count);
        for (var i = 0; i < _generatedItems.Count; i++)
        {
            var child = _generatedItems[i];
            var overflowMode = ToolBar.GetOverflowMode(child);
            if ((overflowMode == OverflowMode.AsNeeded) == asNeededPass)
            {
                MeasureChild(child, overflowMode, ref pass, ref panelDesiredSize);
            }
            else if (pass.ChildrenIndex < pass.ChildrenCount && ReferenceEquals(children[pass.ChildrenIndex], child))
            {
                // The child is not measured in this pass, so only the position in the children moves on.
                pass.ChildrenIndex++;
            }
        }

        // An item that went to the overflow is added to the overflow panel when that panel is measured.
        if (pass.OverflowNeedsInvalidation)
        {
            ToolBarOverflowPanel?.InvalidateMeasure();
        }

        return pass.HasOverflowItems;
    }

    /// <summary>Measures an item for the main bar and decides where it goes.</summary>
    /// <param name="child">The container of the item.</param>
    /// <param name="overflowMode">The overflow mode of the item.</param>
    /// <param name="pass">The state of the measure.</param>
    /// <param name="panelDesiredSize">The desired size of the main bar.</param>
    private void MeasureChild(UIElement child, OverflowMode overflowMode, ref MeasurePass pass, ref Size panelDesiredSize)
    {
        var visualParent = child.ParentVisual;
        if (overflowMode != OverflowMode.Always && !pass.SendToOverflow)
        {
            PlaceInMainBar(child, overflowMode == OverflowMode.AsNeeded, visualParent, ref pass, ref panelDesiredSize);
        }

        if (overflowMode != OverflowMode.Always && !pass.SendToOverflow)
        {
            return;
        }

        PlaceInOverflow(child, visualParent, ref pass, ref panelDesiredSize);
    }

    /// <summary>Measures an item with the size of the main bar and keeps it in the main bar when it fits.</summary>
    /// <param name="child">The container of the item.</param>
    /// <param name="asNeeded">True when the item may overflow, and does when it does not fit.</param>
    /// <param name="visualParent">The visual parent of the item.</param>
    /// <param name="pass">The state of the measure.</param>
    /// <param name="panelDesiredSize">The desired size of the main bar.</param>
    private void PlaceInMainBar(UIElement child, bool asNeeded, Visual? visualParent, ref MeasurePass pass, ref Size panelDesiredSize)
    {
        // An item can change its size while it is in the overflow, so it is measured as an item of the main bar.
        ToolBar.SetIsOverflowItem(child, false);
        child.Measure(pass.Constraint);
        var childDesiredSize = child.DesiredSize;
        if (asNeeded)
        {
            // The first item that does not fit sends itself and every later item that overflows as needed to the overflow.
            var newExtent = pass.Horizontal ? childDesiredSize.Width + panelDesiredSize.Width : childDesiredSize.Height + panelDesiredSize.Height;
            pass.SendToOverflow = ScrollDoubleUtil.GreaterThan(newExtent, pass.MaxExtent);
        }

        if (pass.SendToOverflow)
        {
            return;
        }

        panelDesiredSize = pass.Horizontal
            ? new(panelDesiredSize.Width + childDesiredSize.Width, Math.Max(panelDesiredSize.Height, childDesiredSize.Height))
            : new(Math.Max(panelDesiredSize.Width, childDesiredSize.Width), panelDesiredSize.Height + childDesiredSize.Height);
        if (!ReferenceEquals(visualParent, this))
        {
            MoveToMainBar(child, visualParent, ref pass);
        }

        pass.ChildrenIndex++;
    }

    /// <summary>Puts an item into the children of the main bar at the position of its turn.</summary>
    /// <param name="child">The container of the item.</param>
    /// <param name="visualParent">The visual parent of the item.</param>
    /// <param name="pass">The state of the measure.</param>
    private void MoveToMainBar(UIElement child, Visual? visualParent, ref MeasurePass pass)
    {
        var children = InternalChildren;
        if (visualParent is not null && ReferenceEquals(visualParent, ToolBarOverflowPanel))
        {
            ToolBarOverflowPanel!.Children.Remove(child);
        }

        if (pass.ChildrenIndex < pass.ChildrenCount)
        {
            children.InsertInternal(pass.ChildrenIndex, child);
        }
        else
        {
            _ = children.AddInternal(child);
        }

        pass.ChildrenCount++;
    }

    /// <summary>Takes an item out of the main bar for the overflow, and counts the space it needs.</summary>
    /// <param name="child">The container of the item.</param>
    /// <param name="visualParent">The visual parent of the item.</param>
    /// <param name="pass">The state of the measure.</param>
    /// <param name="panelDesiredSize">The desired size of the main bar.</param>
    private void PlaceInOverflow(UIElement child, Visual? visualParent, ref MeasurePass pass, ref Size panelDesiredSize)
    {
        pass.HasOverflowItems = true;

        // An item in the overflow is not measured again, except when it is out of date. Its size still counts: the main bar keeps the
        // thickness of the largest item, and the length that the overflow saves is part of the longest length of the tool bar.
        if (!child.IsMeasureValid)
        {
            ToolBar.SetIsOverflowItem(child, false);
            child.Measure(pass.Constraint);
        }

        var childDesiredSize = child.DesiredSize;
        if (pass.Horizontal)
        {
            pass.OverflowExtent += childDesiredSize.Width;
            panelDesiredSize = new(panelDesiredSize.Width, Math.Max(panelDesiredSize.Height, childDesiredSize.Height));
        }
        else
        {
            pass.OverflowExtent += childDesiredSize.Height;
            panelDesiredSize = new(Math.Max(panelDesiredSize.Width, childDesiredSize.Width), panelDesiredSize.Height);
        }

        ToolBar.SetIsOverflowItem(child, true);
        if (ReferenceEquals(visualParent, this))
        {
            InternalChildren.RemoveInternal(child);
            pass.ChildrenCount--;
            pass.OverflowNeedsInvalidation = true;
        }
        else if (visualParent is null)
        {
            pass.OverflowNeedsInvalidation = true;
        }
    }

    /// <summary>The state of one measure of the panel, shared by its two passes.</summary>
    private struct MeasurePass
    {
        /// <summary>Initializes a new instance of the <see cref="MeasurePass"/> struct.</summary>
        /// <param name="horizontal">Whether the panel lays out its items horizontally.</param>
        /// <param name="maxExtent">The length that is available along the orientation.</param>
        internal MeasurePass(bool horizontal, double maxExtent)
        {
            Horizontal = horizontal;
            MaxExtent = maxExtent;
        }

        /// <summary>Gets a value that indicates whether the items are laid out horizontally.</summary>
        internal readonly bool Horizontal { get; }

        /// <summary>Gets the length that is available along the orientation.</summary>
        internal readonly double MaxExtent { get; }

        /// <summary>Gets or sets the size that an item is measured with.</summary>
        internal Size Constraint { get; set; }

        /// <summary>Gets or sets a value that is true once an item that overflows as needed did not fit.</summary>
        internal bool SendToOverflow { get; set; }

        /// <summary>Gets or sets a value that indicates whether an item of the pass is in the overflow.</summary>
        internal bool HasOverflowItems { get; set; }

        /// <summary>Gets or sets a value that indicates whether the overflow panel has to pick up an item.</summary>
        internal bool OverflowNeedsInvalidation { get; set; }

        /// <summary>Gets or sets the length of the items in the overflow.</summary>
        internal double OverflowExtent { get; set; }

        /// <summary>Gets or sets the position of the next item among the children of the main bar.</summary>
        internal int ChildrenIndex { get; set; }

        /// <summary>Gets or sets the number of children of the main bar.</summary>
        internal int ChildrenCount { get; set; }

        /// <summary>Starts a pass: the first item goes first among the children, and the overflow of the pass is empty.</summary>
        /// <param name="childrenCount">The number of children of the main bar.</param>
        internal void BeginPass(int childrenCount)
        {
            SendToOverflow = false;
            HasOverflowItems = false;
            OverflowNeedsInvalidation = false;
            OverflowExtent = 0.0;
            ChildrenIndex = 0;
            ChildrenCount = childrenCount;
        }
    }
}
