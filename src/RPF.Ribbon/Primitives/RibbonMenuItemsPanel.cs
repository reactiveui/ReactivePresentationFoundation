// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Represents the ribbon menu items panel.</summary>
public class RibbonMenuItemsPanel : VirtualizingStackPanel, ISupportStarLayout
{
    /// <summary>Gets a value indicating whether is star layout pass applies.</summary>
    public bool IsStarLayoutPass { get; }

    /// <summary>Performs the register star layout provider operation.</summary>
    /// <param name="starLayoutInfoProvider">The star layout info provider.</param>
    public void RegisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider) =>
        throw new NotSupportedException("RibbonMenuItemsPanel.RegisterStarLayoutProvider is not implemented by RPF yet.");

    /// <summary>Performs the unregister star layout provider operation.</summary>
    /// <param name="starLayoutInfoProvider">The star layout info provider.</param>
    public void UnregisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider) =>
        throw new NotSupportedException("RibbonMenuItemsPanel.UnregisterStarLayoutProvider is not implemented by RPF yet.");
}
