// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using static System.Windows.Controls.Ribbon.RibbonApplicationMenuParts;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the trees of the templates of the item.</content>
public partial class RibbonApplicationSplitMenuItem
{
    /// <summary>The number of columns the header button and the left highlight span on the first and the second level.</summary>
    private const int HeaderColumns = 2;

    /// <summary>The number of columns the header button and the left highlight span on the third level.</summary>
    private const int SubHeaderColumns = 4;

    /// <summary>The index of the column of the arrow button on the first and the second level.</summary>
    private const int ArrowColumn = 2;

    /// <summary>The index of the column of the arrow button on the third level.</summary>
    private const int SubArrowColumn = 4;

    /// <summary>The margin of the image of an item of the second level.</summary>
    private static readonly Thickness MiddleImageMargin = new(4, 3, 6, 1);

    /// <summary>Builds the tree of a template: the highlights of the two parts, the image, the check mark, the buttons and the popup.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="level">The level.</param>
    /// <param name="isCheckable">True when the header button is a toggle button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner, RibbonApplicationMenuItemLevel level, bool isCheckable)
    {
        var isSub = level == RibbonApplicationMenuItemLevel.Sub;
        var headerColumns = isSub ? SubHeaderColumns : HeaderColumns;
        var arrowColumn = isSub ? SubArrowColumn : ArrowColumn;
        var mainGrid = new Grid { SnapsToDevicePixels = true, Margin = new(1) };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);
        AddLevelColumns(mainGrid, level);
        _ = mainGrid.Children.Add(CreateLeftHighlight(owner, names, headerColumns));
        _ = mainGrid.Children.Add(CreateLeftOverlay(names, headerColumns));
        _ = mainGrid.Children.Add(CreateImagePart(owner, names, level));
        _ = mainGrid.Children.Add(CreateCheckMarkBorder(owner, names, !isSub));
        var header = CreateHeaderPart(owner, names, isCheckable, headerColumns);
        ((Control)header).HorizontalContentAlignment = HorizontalAlignment.Left;
        _ = mainGrid.Children.Add(header);
        _ = mainGrid.Children.Add(CreateRightHighlight(owner, names, arrowColumn));
        _ = mainGrid.Children.Add(CreateRightOverlay(names, arrowColumn));

        // The first level has the two borders of the application menu around its popup, the others one border.
        var options = level == RibbonApplicationMenuItemLevel.Top ? new PopupOptions(true, false, false, true, true) : new PopupOptions(false, true, true, false, false);
        _ = mainGrid.Children.Add(CreatePopup(owner, names, mainGrid, options));
        return mainGrid;
    }

    /// <summary>Builds the image of a level.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="level">The level.</param>
    /// <returns>The image.</returns>
    private static Image CreateImagePart(Control owner, NameScope names, RibbonApplicationMenuItemLevel level)
    {
        var image = CreateImage(owner, names, level != RibbonApplicationMenuItemLevel.Sub);
        if (level == RibbonApplicationMenuItemLevel.Middle)
        {
            image.Margin = MiddleImageMargin;
        }

        return image;
    }
}
