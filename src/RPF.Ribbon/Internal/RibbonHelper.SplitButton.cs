// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonHelper.cs.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Places the key tips of the two parts of a split button.</content>
internal static partial class RibbonHelper
{
    /// <summary>Places the key tip of the header part of a split button: at the top of a large button, beside the image of a small one.</summary>
    /// <param name="splitButton">The split button.</param>
    /// <param name="e">The placement of the key tip.</param>
    /// <param name="mediumPlacementTarget">The element the key tip is placed at when the button shows its label beside its image.</param>
    internal static void SetKeyTipPlacementForSplitButtonHeader(RibbonSplitButton splitButton, ActivatingKeyTipEventArgs e, UIElement mediumPlacementTarget)
    {
        if (splitButton.IsInQuickAccessToolBar)
        {
            SetDefaultQatKeyTipPlacement(e);
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipHorizontalOffset = 0;
        e.KeyTipVerticalOffset = 0;
        if (splitButton.ControlSizeDefinition is not { } size)
        {
            e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetTop;
            return;
        }

        if (!size.IsLabelVisible)
        {
            // A small button without a label shares its width with the drop down part, so the key tip moves aside when that has a key tip.
            if (size.ImageSize == RibbonImageSize.Small && string.IsNullOrEmpty(splitButton.KeyTip))
            {
                e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter;
            }

            return;
        }

        if (size.ImageSize == RibbonImageSize.Large)
        {
            e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetTop;
            return;
        }

        if (size.ImageSize != RibbonImageSize.Small)
        {
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter;
        e.PlacementTarget = mediumPlacementTarget;
    }

    /// <summary>Places the key tip of the drop down part of a split button: below a large button, at the middle of a small one.</summary>
    /// <param name="splitButton">The split button.</param>
    /// <param name="e">The placement of the key tip.</param>
    /// <param name="mediumPlacementTarget">The element the key tip is placed at when the header part has a key tip of its own.</param>
    internal static void SetKeyTipPlacementForSplitButtonDropDown(RibbonSplitButton splitButton, ActivatingKeyTipEventArgs e, UIElement mediumPlacementTarget)
    {
        var headerKeyTipSet = !string.IsNullOrEmpty(splitButton.HeaderKeyTip);
        if (splitButton.IsInQuickAccessToolBar)
        {
            SetDefaultQatKeyTipPlacement(e);
            if (headerKeyTipSet)
            {
                e.PlacementTarget = mediumPlacementTarget;
            }

            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipHorizontalOffset = 0;
        e.KeyTipVerticalOffset = 0;
        if (splitButton.ControlSizeDefinition is not { } size)
        {
            e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom;
            return;
        }

        if (size.IsLabelVisible && size.ImageSize == RibbonImageSize.Large)
        {
            e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom;
            return;
        }

        // When the header part has a key tip of its own, a button with its label beside the image,
        // or a small one without a label, places this key tip at the given element.
        if (!headerKeyTipSet || (!size.IsLabelVisible && size.ImageSize != RibbonImageSize.Small))
        {
            return;
        }

        e.PlacementTarget = mediumPlacementTarget;
    }
}
