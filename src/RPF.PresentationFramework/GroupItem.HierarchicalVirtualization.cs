// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Reports header and item sizes to a virtualizing panel that lays out a hierarchy.</summary>
public partial class GroupItem : IHierarchicalVirtualizationAndScrollInfo
{
    /// <summary>The name of the element of a group item template that shows the header.</summary>
    private const string HeaderPartName = "PART_Header";

    /// <summary>Stores the constraints the parent panel supplied for this level.</summary>
    private HierarchicalVirtualizationConstraints _virtualizationConstraints;

    /// <summary>Stores the item sizes the items host reported for this level.</summary>
    private HierarchicalVirtualizationItemDesiredSizes _virtualizationItemDesiredSizes;

    /// <summary>Stores whether the parent panel supplied constraints for this level.</summary>
    private bool _hasVirtualizationConstraints;

    /// <summary>Gets the index of the first leaf item of the group among the items of the items control.</summary>
    internal int FirstLeaf { get; private set; }

    /// <summary>Gets the number of leaf items of the group, counting those of its subgroups.</summary>
    internal int LeafCount { get; private set; }

    /// <summary>Gets whether the panel of the group realizes the containers of the leaf items of the group itself, on demand.</summary>
    internal bool IsLeafHost { get; private set; }

    /// <summary>Gets whether the parent panel supplied constraints for this level since the group was prepared.</summary>
    internal bool HasVirtualizationConstraints => _hasVirtualizationConstraints;

    /// <summary>Gets the element that shows the header: the header part of the template when the group item has one, otherwise the composed header.</summary>
    private FrameworkElement HeaderElement => Template is not null && GetTemplateChild(HeaderPartName) is FrameworkElement part ? part : _header;

    /// <summary>Gets the length of the header along the stack.</summary>
    /// <param name="vertical">Whether the stack is vertical.</param>
    /// <returns>The length of the header, which the items of the group follow.</returns>
    internal double HeaderLength(bool vertical) => vertical ? HeaderElement.DesiredSize.Height : HeaderElement.DesiredSize.Width;

    /// <summary>Finds where a leaf item of the group starts and how long its container is, along the stack, relative to the start of the group.</summary>
    /// <param name="index">The index of the leaf item among the items of the items control.</param>
    /// <param name="vertical">Whether the stack is vertical.</param>
    /// <param name="offset">The distance from the start of the group to the start of the container.</param>
    /// <param name="length">The length of the container.</param>
    /// <returns>Whether the item belongs to the group.</returns>
    internal bool TryGetLeafOffset(int index, bool vertical, out double offset, out double length)
    {
        offset = 0;
        length = 0;
        if (index < FirstLeaf || index >= FirstLeaf + LeafCount)
        {
            return false;
        }

        var header = HeaderElement.DesiredSize;
        offset = vertical ? header.Height : header.Width;
        if (IsLeafHost)
        {
            var found = _items.TryGetItemOffset(index - FirstLeaf, out var inner, out length);
            offset += inner;
            return found;
        }

        return TryGetSubgroupLeafOffset(index, vertical, ref offset, out length);
    }

    /// <summary>Tells the group which leaf items it presents and who realizes their containers.</summary>
    /// <param name="firstLeaf">The index of the first leaf item of the group.</param>
    /// <param name="leafCount">The number of leaf items of the group.</param>
    /// <param name="isLeafHost">Whether the panel of the group realizes the containers of the leaf items, which is the case for a group of leaf items that virtualizes.</param>
    internal void SetLeafRange(int firstLeaf, int leafCount, bool isLeafHost)
    {
        FirstLeaf = firstLeaf;
        LeafCount = leafCount;
        if (IsLeafHost == isLeafHost)
        {
            return;
        }

        IsLeafHost = isLeafHost;
        _items.InvalidateMeasure();
    }

    /// <inheritdoc/>
    HierarchicalVirtualizationConstraints IHierarchicalVirtualizationAndScrollInfo.Constraints
    {
        get => _virtualizationConstraints;
        set
        {
            _virtualizationConstraints = value;
            _hasVirtualizationConstraints = true;
        }
    }

    /// <inheritdoc/>
    HierarchicalVirtualizationHeaderDesiredSizes IHierarchicalVirtualizationAndScrollInfo.HeaderDesiredSizes
    {
        get
        {
            var pixelSize = IsVisible ? HeaderElement.DesiredSize : default;
            return new(new(pixelSize.Width > 0 ? 1 : 0, pixelSize.Height > 0 ? 1 : 0), pixelSize);
        }
    }

    /// <inheritdoc/>
    HierarchicalVirtualizationItemDesiredSizes IHierarchicalVirtualizationAndScrollInfo.ItemDesiredSizes
    {
        get => _virtualizationItemDesiredSizes;
        set => _virtualizationItemDesiredSizes = value;
    }

    /// <inheritdoc/>
    Panel IHierarchicalVirtualizationAndScrollInfo.ItemsHost => _items;

    /// <inheritdoc/>
    bool IHierarchicalVirtualizationAndScrollInfo.MustDisableVirtualization { get; set; }

    /// <inheritdoc/>
    bool IHierarchicalVirtualizationAndScrollInfo.InBackgroundLayout { get; set; }

    /// <summary>Finds a leaf item among the subgroups of the group.</summary>
    /// <param name="index">The index of the leaf item among the items of the items control.</param>
    /// <param name="vertical">Whether the stack is vertical.</param>
    /// <param name="offset">The distance from the start of the group to the start of its subgroups, which grows by the offset of the item.</param>
    /// <param name="length">The length of the container.</param>
    /// <returns>Whether a subgroup holds the item.</returns>
    private bool TryGetSubgroupLeafOffset(int index, bool vertical, ref double offset, out double length)
    {
        length = 0;
        var children = _items.InternalChildren;
        for (var position = 0; position < children.Count; position++)
        {
            if (children[position] is GroupItem subgroup && subgroup.TryGetLeafOffset(index, vertical, out var innerOffset, out length))
            {
                offset += innerOffset;
                return true;
            }

            offset += vertical ? children[position].DesiredSize.Height : children[position].DesiredSize.Width;
        }

        return false;
    }
}
