// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Gives the application split menu item the parts of the template it has in common with this item.</content>
public partial class RibbonSplitMenuItem
{
    /// <summary>Adds the styles of the header button, the header toggle button and the arrow button to the resources of the default style of a derived item.</summary>
    /// <param name="resources">The resources.</param>
    internal static void AddPartStyles(ResourceDictionary resources)
    {
        resources.Add(HeaderButtonStyleKey, CreateHeaderStyle<RibbonButton>());
        resources.Add(HeaderToggleButtonStyleKey, CreateHeaderStyle<RibbonToggleButton>());
        resources.Add(ArrowButtonStyleKey, CreateArrowButtonStyle());
    }

    /// <summary>Builds the border behind the header button that shows the highlight of the left part.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="columnSpan">The number of columns the border spans.</param>
    /// <returns>The border.</returns>
    internal static Border CreateLeftHighlight(Control owner, NameScope names, int columnSpan) =>
        CreateHighlightBorder(owner, names, HighlightLeftBorderName, new(Corner, 0, 0, Corner), 0, columnSpan);

    /// <summary>Builds the transparent border over the left part, which lightens it while the mouse is not over it.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="columnSpan">The number of columns the border spans.</param>
    /// <returns>The border.</returns>
    internal static Border CreateLeftOverlay(NameScope names, int columnSpan) =>
        CreateOverlayBorder(names, HighlightLeftBorderOverlayName, new(Corner, 0, 0, Corner), 0, columnSpan);

    /// <summary>Builds the button of the header: a toggle button for a checkable item.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="isCheckable">True when the header button is a toggle button.</param>
    /// <param name="columnSpan">The number of columns the button spans.</param>
    /// <returns>The button.</returns>
    internal static FrameworkElement CreateHeaderPart(Control owner, NameScope names, bool isCheckable, int columnSpan)
    {
        FrameworkElement header = isCheckable ? CreateHeaderToggleButton(owner, names) : CreateHeaderButton(owner, names);
        Grid.SetColumnSpan(header, columnSpan);
        return header;
    }

    /// <summary>Builds the border behind the arrow button, with the arrow button in it.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="arrowColumn">The column of the border.</param>
    /// <returns>The border.</returns>
    internal static Border CreateRightHighlight(Control owner, NameScope names, int arrowColumn)
    {
        var rightBorder = CreateHighlightBorder(owner, names, HighlightRightBorderName, new(0, Corner, Corner, 0), arrowColumn, 1);
        rightBorder.Child = CreateArrowButton(owner, names);
        return rightBorder;
    }

    /// <summary>Builds the transparent border over the right part, which lightens it while the mouse is not over it.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="arrowColumn">The column of the border.</param>
    /// <returns>The border.</returns>
    internal static Border CreateRightOverlay(NameScope names, int arrowColumn) =>
        CreateOverlayBorder(names, HighlightRightBorderOverlayName, new(0, Corner, Corner, 0), arrowColumn, 1);
}
