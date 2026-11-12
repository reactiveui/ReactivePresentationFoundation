// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Represents the ribbon group items panel.</summary>
public class RibbonGroupItemsPanel : Panel, IProvideStarLayoutInfo
{
    /// <summary>Gets the star layout combinations.</summary>
    public IEnumerable<StarLayoutInfo> StarLayoutCombinations { get; }

    /// <summary>Gets the target element.</summary>
    public UIElement TargetElement { get; } = new();

    /// <summary>Responds to the initialize layout notification.</summary>
    public void OnInitializeLayout() => throw new NotSupportedException("RibbonGroupItemsPanel.OnInitializeLayout is not implemented by RPF yet.");

    /// <summary>Responds to the star size allocation completed notification.</summary>
    public void OnStarSizeAllocationCompleted() => throw new NotSupportedException("RibbonGroupItemsPanel.OnStarSizeAllocationCompleted is not implemented by RPF yet.");
}
