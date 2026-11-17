// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Reports header and item sizes to a virtualizing panel that lays out a hierarchy.</summary>
public partial class TreeViewItem : IHierarchicalVirtualizationAndScrollInfo
{
    /// <summary>Stores the constraints the parent panel supplied for this level.</summary>
    private HierarchicalVirtualizationConstraints _virtualizationConstraints;

    /// <summary>Stores the item sizes the items host reported for this level.</summary>
    private HierarchicalVirtualizationItemDesiredSizes _virtualizationItemDesiredSizes;

    /// <summary>Stores whether the parent panel supplied constraints for this level.</summary>
    private bool _hasVirtualizationConstraints;

    /// <summary>Gets whether the parent panel supplied constraints for this level.</summary>
    internal bool HasVirtualizationConstraints => _hasVirtualizationConstraints;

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
            var pixelSize = IsVisible ? HeaderPresentation.DesiredSize : default;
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
    Panel IHierarchicalVirtualizationAndScrollInfo.ItemsHost => ItemsHostPanel;

    /// <inheritdoc/>
    bool IHierarchicalVirtualizationAndScrollInfo.MustDisableVirtualization { get; set; }

    /// <inheritdoc/>
    bool IHierarchicalVirtualizationAndScrollInfo.InBackgroundLayout { get; set; }
}
